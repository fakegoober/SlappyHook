using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

// gpose: the same feature between two characters. carry, hold hands and balloon draw this instead of their places
public abstract partial class SmallWindow
{
    private nint sceneFrom, sceneTo;
    private (nint From, nint To)? scenePicked;

    /// <summary>made up characters in the gpose part</summary>
    public bool TestScene { get; set; }

    protected bool SceneShown => Testing ? TestScene : slappy.InGpose;

    protected static string PoseName(IReadOnlyList<Person> people, nint actor) => people.FirstOrDefault(p => p.Actor == actor)?.FullName ?? "";

    protected IReadOnlyList<Person> PoseCast() => Testing
        ? new[] { new Person(1, "Alexandrine Delacroix"), new Person(2, "Kiri Tsukishiro") }
        : slappy.PoseCharacters();

    /// <summary>a label and a dropdown of the characters in gpose</summary>
    protected void PosePick(string id, string label, string tip, IReadOnlyList<Person> people, ref nint picked)
    {
        Label(label, tip);
        var name = PoseName(people, picked);
        var room = ControlWidth - ImGui.GetFrameHeight() - FramePadX * 2;
        ImGui.SetNextItemWidth(ControlWidth);
        using (var combo = Combo(id, name.Length == 0 ? Words.PickSomeone : Fit.Phrase("", name, "", room, out _), placeholder: name.Length == 0))
        {
            if (combo)
                foreach (var p in people)
                    if (ImGui.Selectable(p.FullName + "##" + p.Actor, p.Actor == picked))
                    {
                        picked = p.Actor;
                        if (!Testing) slappy.PoseTarget(p.Actor);   // to see who's who
                    }
        }
        Tip(name.Length > 0 ? name + "\n" + tip : tip);
    }

    /// <summary>
    /// two pickers and Add, the list, then the picked one's style under it (styles empty: none). returns the
    /// picked one, the last added at first
    /// </summary>
    protected SceneLink? ScenePart(SceneKind kind, Words.SceneText t, IReadOnlyList<(int Style, string Name)> styles)
    {
        var people = PoseCast();
        var stop = !Testing && !slappy.CanScene(kind) ? Words.SceneMissing : people.Count < 2 ? Words.PoseTwoNeeded : null;
        if (stop != null)
        {
            ImGui.SetCursorPosX(left);
            // imgui rounds the width of a line up, so leave a pixel
            ImGui.PushTextWrapPos(left + W - 1 * S);
            TxtDim(stop);
            ImGui.PopTextWrapPos();
            return null;
        }
        GroupHeading(t.New);
        PosePick("##scenefrom", t.From, t.FromTip, people, ref sceneFrom);
        PosePick("##sceneto", t.To, t.ToTip, people, ref sceneTo);
        var known = people.Any(p => p.Actor == sceneFrom) && people.Any(p => p.Actor == sceneTo);
        var why = !known ? Words.PosePickBoth : sceneFrom == sceneTo ? Words.PoseNotSelf : null;
        ImGui.SetCursorPosX(left + Col);
        if (Button("##addscene", FontAwesomeIcon.Plus, t.Add, new Vector2(ButtonWidth(FontAwesomeIcon.Plus, t.Add), H), enabled: why == null) && !Testing)
        {
            slappy.AddScene(kind, sceneFrom, sceneTo);
            scenePicked = (sceneFrom, sceneTo);
        }
        Tip(why ?? t.AddTip);

        Line();
        var links = Testing ? new[] { new SceneLink(kind, 1, 2, styles.Count > 0 ? styles[0].Style : -1) } : slappy.SceneLinks(kind);
        GroupHeading(t.List);
        if (links.Count == 0) Dim(t.None, W);
        // a lone one is picked by itself, otherwise the one clicked (4.8: nothing picked greys what's below)
        var picked = links.FirstOrDefault(l => (l.From, l.To) == scenePicked) ?? (links.Count == 1 ? links[0] : null);
        var room = W - H - Gap;
        using (ImRaii.PushStyle(ImGuiStyleVar.SelectableTextAlign, new Vector2(0, 0.5f)))
            for (var i = 0; i < links.Count; i++)
            {
                var l = links[i];
                using var id = ImRaii.PushId(i);
                ImGui.SetCursorPosX(left);
                if (Icon("##x", FontAwesomeIcon.Times, t.Remove) && !Testing) slappy.RemoveScene(l);
                ImGui.SameLine(0, Gap);
                var text = Words.ScenePhrase(t, PoseName(people, l.From), PoseName(people, l.To), room);
                if (ImGui.Selectable(text + "##row", l == picked, ImGuiSelectableFlags.None, new Vector2(room, H)))
                    picked = l == picked && links.Count > 1 ? null : l;
                var full = Words.ScenePhrase(t, PoseName(people, l.From), PoseName(people, l.To), 9999);
                Tip(links.Count > 1 ? full + "\n" + (l == picked ? Words.SceneRowUnpickTip : Words.SceneRowTip) : full);
            }
        scenePicked = picked == null ? null : (picked.From, picked.To);
        if (styles.Count == 0) return picked;
        ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorPosX(left);
        if (picked == null)
        {
            EmptyCombo("##scenestyle", W, Words.Style + ". " + Words.ScenePickRow);
            return null;
        }
        Fit.CheckWidth("gpose style dropdown, longest option", Styles.ComboNeed(styles.Select(s => s.Name)), W);
        ImGui.SetNextItemWidth(W);
        var current = styles.FirstOrDefault(s => s.Style == picked.Style).Name ?? "";
        using (var combo = Combo("##scenestyle", current))
        {
            if (combo)
                foreach (var (style, name) in styles)
                    if (ImGui.Selectable(name, style == picked.Style) && style != picked.Style && !Testing) slappy.SetSceneStyle(picked, style);
        }
        Tip(Words.Style);
        return picked;
    }

    /// <summary>for the catalogue, at the fixed width</summary>
    protected void MeasureScene(Words.SceneText t)
    {
        foreach (var s in new[] { t.New, t.List }) Fit.Check(s, W);
        foreach (var s in new[] { t.None, Words.SceneMissing, Words.PoseTwoNeeded }) Fit.CheckWrapped(s, W, 2);
        foreach (var s in new[] { t.FromTip, t.ToTip, t.AddTip }) Fit.CheckWrapped(s, 320 * S, 3);
        Fit.CheckWidth(t.Add, ButtonWidth(FontAwesomeIcon.Plus, t.Add), ControlWidth);
        Fit.Check(Words.PickSomeone, ControlWidth - ImGui.GetFrameHeight() - FramePadX * 2);
        Words.ScenePhrase(t, "Alexandrine Delacroix", "Alexandrine Delacroix", W - H - Gap);
        foreach (var l in new[] { t.From, t.To }) Fit.Check(l, Col - Gap * 2);
    }
}
