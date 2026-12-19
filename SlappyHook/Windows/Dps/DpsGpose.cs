using System;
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

/// <summary>dps in gpose: who is with whom, and how deep. also the bar that picks whose settings you're editing</summary>
public sealed class DpsGpose
{
    private readonly ISlappy slappy;
    private readonly SettingsDrawer drawer;
    private nint giver, receiver;
    private int place;

    /// <summary>made up characters</summary>
    public bool Testing { get; set; }

    /// <summary>sample window, nothing is sent</summary>
    public bool DryRun { get; set; }

    private bool NoWrites => Testing || DryRun;

    public DpsGpose(ISlappy slappy, SettingsDrawer drawer)
    {
        this.slappy = slappy;
        this.drawer = drawer;
    }

    private IReadOnlyList<Person> Characters() => Testing
        ? new[] { new Person(1, "Alexandria Moonwhisper"), new Person(2, "Kiri Tsukishiro") }
        : slappy.PoseCharacters();

    private static string NameIn(IReadOnlyList<Person> people, nint actor) =>
        people.FirstOrDefault(p => p.Actor == actor)?.FullName ?? "";

    private float NameWidth(float width) => MathF.Min(150 * S, MathF.Min(
        width - Fit.Width(Words.PosesWith) - Gap * 2 - ButtonWidth(null, Words.Add),
        width - 2 * S - Fit.Width("'s") - Gap - SettingsDrawer.ComboWidth(Words.PosePlaces.Select(p => p.Name))));

    private bool Narrow(float width) => (NameWidth(width) < 130 * S || Words.PoseLineNeed > width - H - Gap * 2 - Fit.Width("00.0 cm") - Pad);

    private bool PersonCombo(string id, IReadOnlyList<Person> people, ref nint picked, float w)
    {
        var name = NameIn(people, picked);
        var shown = name.Length == 0 ? Words.PickSomeone : Fit.Phrase("", name, "", w - ImGui.GetFrameHeight() - FramePadX * 2, out _);
        var changed = false;
        ImGui.SetNextItemWidth(w);
        using (var combo = Gui.Combo(id, shown))
        {
            if (combo)
                foreach (var p in people)
                    if (ImGui.Selectable(p.FullName + "##" + p.Actor, p.Actor == picked)) { picked = p.Actor; changed = true; }
        }
        Tip(name.Length > 0 ? name : null);
        return changed;
    }

    public void Draw(float width)
    {
        if (!slappy.InGpose && !Testing)
        {
            Note(Words.PoseOutside, width);
            return;
        }
        var people = Characters();
        if (people.Count < 2)
        {
            Note(Words.PoseTwoNeeded, width);
            return;
        }
        Note(Words.PoseIntro, width);
        // too narrow, so each on its own line
        var narrow = Narrow(width);
        var nameW = narrow ? width : NameWidth(width);
        if (PersonCombo("##receiver", people, ref receiver, nameW) && !NoWrites) slappy.PoseTarget(receiver);
        Tip(Words.PoseReceiverTip);
        if (!narrow)
        {
            ImGui.SameLine(0, 2 * S);
            RowText("'s");
            ImGui.SameLine(0, Gap);
        }
        var placeW = narrow ? width : SettingsDrawer.ComboWidth(Words.PosePlaces.Select(p => p.Name));
        ImGui.SetNextItemWidth(placeW);
        using (var combo = Gui.Combo("##place", Words.PosePlaces.First(p => p.Index == place).Name))
        {
            if (combo)
                foreach (var (index, name) in Words.PosePlaces)
                    if (ImGui.Selectable(name, index == place)) place = index;
        }
        if (narrow) Gui.TxtDim(Words.PosesWith);
        else
        {
            RowText(Words.PosesWith);
            ImGui.SameLine(0, Gap);
        }
        if (PersonCombo("##giver", people, ref giver, nameW) && !NoWrites) slappy.PoseTarget(giver);
        Tip(Words.PoseGiverTip);
        if (!narrow) ImGui.SameLine(0, Gap);
        var hand = place is 3 or 4;
        var known = people.Any(p => p.Actor == giver) && people.Any(p => p.Actor == receiver);
        string? why = !known ? Words.PosePickBoth : giver == receiver && !hand ? Words.PoseSameOnlyHands : null;
        var addW = ButtonWidth(null, Words.Add);
        if (Button("##add", null, Words.Add, new Vector2(addW, H), enabled: why == null) && !NoWrites) slappy.AddPose(giver, receiver, place);
        Tip(why ?? Words.PoseAddTip);

        var poses = Testing ? new[] { new PosePair(0, 1, 2, 0, 0.123f), new PosePair(1, 2, 1, 3, null) } : slappy.Poses();
        ImGui.Dummy(new Vector2(1, Gap));
        if (poses.Count == 0)
        {
            Gui.TxtDim(Words.PoseNone);
            return;
        }
        var depthW = Fit.Width("00.0 cm") + Pad;
        foreach (var p in poses)
        {
            using var id = ImRaii.PushId(p.Index);
            if (Icon("##x", FontAwesomeIcon.Times, Words.PoseRemoveTip) && !NoWrites) slappy.RemovePose(p.Index);
            ImGui.SameLine(0, Gap);
            var room = width - H - Gap * 2 - depthW;
            if (narrow)
            {
                // whose and where, then who
                var x = ImGui.GetCursorPosX();
                RowText(Fit.Phrase("", NameIn(people, p.Receiver), "'s " + PlaceWord(p.Place), width - H - Gap, out var cut1));
                if (cut1) Tip(NameIn(people, p.Receiver));
                ImGui.SetCursorPosX(x);
                RowText(Fit.Phrase("with ", NameIn(people, p.Giver), "", room, out var cut2), dim: true);
                if (cut2) Tip(NameIn(people, p.Giver));
            }
            else RowText(Words.PoseLine(NameIn(people, p.Receiver), PlaceWord(p.Place), NameIn(people, p.Giver), room));
            if (p.Inside is { } inside && p.Place is not (3 or 4))
            {
                ImGui.SameLine(width - depthW + Gap);
                RowText($"{inside * 100f:0.0} cm", dim: true);
                Tip(Words.PoseDepthTip);
            }
        }
        ImGui.Dummy(new Vector2(1, Gap));
        var clearW = ButtonWidth(null, Words.PoseClearAll);
        if (Button("##clear", null, Words.PoseClearAll, new Vector2(clearW, H)) && !NoWrites) slappy.ClearPoses();
    }

    private static string PlaceWord(int place) => Words.PosePlaces.FirstOrDefault(p => p.Index == place).Name?.ToLowerInvariant() ?? "";

    private static void Note(string text, float width)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        Gui.TxtDim(text);
        ImGui.PopTextWrapPos();
    }

    public void EditingBar(float width)
    {
        if (!(slappy.SceneMode) && !Testing) return;
        if (!NoWrites) slappy.FollowPoseTarget();
        var people = Characters();
        var editing = Testing ? 0 : slappy.PoseEditing;
        // in gpose it also picks who you pose as
        var label = slappy.InGpose || Testing ? Words.PosingAs : Words.SettingsFor;
        ImGui.AlignTextToFramePadding();
        Gui.Txt(label);
        Tip(slappy.InGpose ? Words.PosingAsTip : null);
        ImGui.SameLine(0, Gap);
        // an icon for "use my settings", so the name gets the room
        var comboW = width - Fit.Width(label) - Gap * 2 - H;
        var name = editing == 0 ? Words.You : NameIn(people, editing);
        ImGui.SetNextItemWidth(comboW);
        var shownName = KeepNumber(name, comboW - ImGui.GetFrameHeight() - FramePadX * 2, out var cutName);
        using (var combo = Gui.Combo("##editing", shownName))
        {
            if (combo)
            {
                if (ImGui.Selectable(Words.You, editing == 0) && !NoWrites) slappy.SetPoseEditing(0);
                foreach (var p in people)
                    if (ImGui.Selectable(p.FullName + "##" + p.Actor, p.Actor == editing) && !NoWrites)
                    {
                        // the settings follow the target
                        if (slappy.InGpose) slappy.PoseTarget(p.Actor);
                        slappy.SetPoseEditing(p.Actor);
                    }
            }
        }
        Tip((cutName ? name + "\n" : "") + (!slappy.InGpose ? Words.SettingsForActorTip : Words.SettingsForTip));
        ImGui.SameLine(0, Gap);
        if (Icon("##mine", FontAwesomeIcon.PeopleArrows, Words.UseMySettings + "\n" + (editing == 0 ? Words.UseMySettingsYou : Words.UseMySettingsTip),
                enabled: editing != 0) && !NoWrites)
            slappy.PoseUseMine(editing);
        ImGui.Dummy(new Vector2(1, Gap));
    }

    private static float WhoLeast => 96 * S;

    /// <summary>cut in the middle, so the "(3)" at the end stays</summary>
    private static string KeepNumber(string name, float room, out bool cut)
    {
        var at = name.LastIndexOf(" (", StringComparison.Ordinal);
        if (at <= 0 || !name.EndsWith(')') || Fit.Width(name) <= room) return Fit.Phrase("", name, "", room, out cut);
        var tail = name[at..];
        return Fit.Phrase("", name[..at], tail, room, out cut);
    }

    public void Measure(float width)
    {
        var narrow = Narrow(width);
        var nameW = narrow ? width : NameWidth(width);
        var lines = 5;
        Fit.CheckWrapped(Words.PoseIntro, width, lines);
        Fit.CheckWrapped(Words.PoseOutside, width, lines);
        Fit.CheckWrapped(Words.PoseTwoNeeded, width, lines);
        Fit.Check(Words.PickSomeone, nameW - ImGui.GetFrameHeight() - FramePadX * 2);
        var placeW = SettingsDrawer.ComboWidth(Words.PosePlaces.Select(p => p.Name));
        if (!narrow) Fit.CheckWidth("GPose: [name]'s [place]", nameW + 2 * S + Fit.Width("'s") + Gap + placeW, width);
        if (!narrow) Fit.CheckWidth("GPose: with [name] [Add]", Fit.Width(Words.PosesWith) + Gap + nameW + Gap + ButtonWidth(null, Words.Add), width);
        var depthW = Fit.Width("00.0 cm") + Pad;
        Fit.Phrase("", "Alexandria Moonwhisper", "", width - H - Gap * 2 - depthW, out _);
        if (narrow) Fit.Phrase("", "Alexandria Moonwhisper", "'s right hand", width - H - Gap, out _);
        else Words.PoseLine("Alexandria Moonwhisper", "right hand", "Alexandria Moonwhisper", width - H - Gap * 2 - depthW);
        Fit.Check(Words.PoseNone, width);
        Fit.Check(Words.PoseClearAll, width - Pad * 2);
        Fit.CheckWidth("Settings for: [You] [icon]", Fit.Width(Words.SettingsFor) + Gap * 2 + WhoLeast + H, width);
        Fit.CheckWidth("Posing as: [You] [icon]", Fit.Width(Words.PosingAs) + Gap * 2 + WhoLeast + H, width);
    }
}
