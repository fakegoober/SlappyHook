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
    /// <summary>in <see cref="Words.PoseActs"/></summary>
    private int act;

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

    /// <summary>the actor whose settings are edited, null for you</summary>
    public string? EditingName() =>
        Testing || !slappy.SceneMode || slappy.PoseEditing == 0 ? null : NameIn(Characters(), slappy.PoseEditing) is { Length: > 0 } n ? n : null;

    private static string NameIn(IReadOnlyList<Person> people, nint actor) =>
        people.FirstOrDefault(p => p.Actor == actor)?.FullName ?? "";

    private float NameWidth(float width) => MathF.Min(150 * S, MathF.Min(
        width - Fit.Width(Words.PosesWith) - Gap * 2 - ButtonWidth(null, Words.Add),
        width - 2 * S - Fit.Width("'s") - Gap - ActsWidth));

    private static float ActsWidth => SettingsDrawer.ComboWidth(Words.PoseActs.Select(a => a.Name));

    /// <summary>null if this slappy can pose it</summary>
    public static string? ActWhy(ISlappy s, int act) => Words.PoseActs[act].Kind != 0 && !s.CanPoseKinds ? Words.MissingFeature : null;

    /// <summary>the sentence is "receiver's [act] with giver": the place named first is always the receiver's</summary>
    public static void AddAct(ISlappy s, nint giver, nint receiver, int act)
    {
        var a = Words.PoseActs[act];
        if (a.Kind == 0) s.AddPose(giver, receiver, a.Place);
        else if (a.Place == 2) s.AddPoseRim(giver, receiver);
        else s.AddPoseHand(giver, receiver, a.Place - 3, a.Kind);
    }

    /// <summary>
    /// slappy lists a hand or mouth as (the one touched, whose hand or mouth). a stroke or a mouth on a penis names the hand or mouth's
    /// owner first, fingers and the tongue the one touched
    /// </summary>
    public static nint Whose(PosePair p) => p.Kind > 0 ? p.Giver : p.Receiver;
    public static nint Other(PosePair p) => p.Kind > 0 ? p.Receiver : p.Giver;

    public static int ActOf(PosePair p)
    {
        var i = Array.FindIndex(Words.PoseActs, a => a.Place == p.Place && a.Kind == p.Kind);
        return i >= 0 ? i : Math.Max(0, Array.FindIndex(Words.PoseActs, a => a.Place == p.Place));
    }

    /// <summary>the acts list, greyed where this slappy can't. true when one was picked</summary>
    public static bool ActItems(ISlappy s, ref int picked, string receiver, string giver, int? exceptCurrent = null)
    {
        var changed = false;
        string? group = null;
        for (var i = 0; i < Words.PoseActs.Length; i++)
        {
            // small dim headings: penis, strokes, fingers, tongue
            if (Words.PoseActs[i].Group != group)
            {
                if (group != null) ImGui.Separator();
                group = Words.PoseActs[i].Group;
                Gui.TxtDim(group);
            }
            var why = ActWhy(s, i);
            using (ImRaii.Disabled(why != null))
                if (ImGui.Selectable(Words.PoseActs[i].Name + "##act" + i, i == picked) && i != exceptCurrent) { picked = i; changed = true; }
            Tip(why ?? ActTip(i, receiver, giver));
        }
        return changed;
    }

    public static string ActTip(int act, string receiver, string giver) =>
        Words.PoseActTip(act, receiver.Length > 0 ? receiver : Words.TheReceiver, giver.Length > 0 ? giver : Words.TheGiver);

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
        Note(Words.GposeOthersNote, width);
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
        var placeW = narrow ? width : ActsWidth;
        ImGui.SetNextItemWidth(placeW);
        act = Math.Clamp(act, 0, Words.PoseActs.Length - 1);
        using (var combo = Gui.Combo("##place", Words.PoseActs[act].Name))
        {
            if (combo) ActItems(slappy, ref act, NameIn(people, receiver), NameIn(people, giver));
        }
        Tip(ActTip(act, NameIn(people, receiver), NameIn(people, giver)));
        if (narrow) Gui.TxtDim(Words.PosesWith);
        else
        {
            RowText(Words.PosesWith);
            ImGui.SameLine(0, Gap);
        }
        if (PersonCombo("##giver", people, ref giver, nameW) && !NoWrites) slappy.PoseTarget(giver);
        Tip(Words.PoseGiverTip);
        if (!narrow) ImGui.SameLine(0, Gap);
        var hand = Words.PoseActs[act].Place is 3 or 4;
        var known = people.Any(p => p.Actor == giver) && people.Any(p => p.Actor == receiver);
        string? why = !known ? Words.PosePickBoth : giver == receiver && !hand ? Words.PoseSameOnlyHands : ActWhy(slappy, act);
        var addW = ButtonWidth(null, Words.Add);
        if (Button("##add", null, Words.Add, new Vector2(addW, H), enabled: why == null) && !NoWrites) AddAct(slappy, giver, receiver, act);
        Tip(why ?? Words.PoseAddTip);

        var poses = Testing ? new[] { new PosePair(0, 1, 2, 0, 0.123f), new PosePair(1, 2, 1, 3, null, 1), new PosePair(2, 1, 2, 2, null, 2) } : slappy.Poses();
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
                RowText(Fit.Phrase("", NameIn(people, Whose(p)), "'s " + PlaceWord(p), width - H - Gap, out var cut1));
                if (cut1) Tip(NameIn(people, Whose(p)));
                ImGui.SetCursorPosX(x);
                RowText(Fit.Phrase("with ", NameIn(people, Other(p)), "", room, out var cut2), dim: true);
                if (cut2) Tip(NameIn(people, Other(p)));
            }
            else RowText(Words.PoseLine(NameIn(people, Whose(p)), PlaceWord(p), NameIn(people, Other(p)), room));
            MoveMenu(p, people);
            if (p.Inside is { } inside && p.Place is not (3 or 4) && !(p.Place == 2 && p.Kind == 2))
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

    private static string PlaceWord(PosePair p) => Words.PoseActs[ActOf(p)].Name.ToLowerInvariant();

    /// <summary>right-click a row: the same two, another spot. taken apart and posed again, as slappy has no move</summary>
    private void MoveMenu(PosePair p, IReadOnlyList<Person> people)
    {
        Tip(ActTip(ActOf(p), NameIn(people, Whose(p)), NameIn(people, Other(p))) + "\n" + Words.PoseMoveTip);
        if (ImGui.IsItemHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) ImGui.OpenPopup("##move");
        using var popup = ImRaii.Popup("##move");
        if (!popup) return;
        Gui.TxtDim(Words.PoseMoveHeading);
        var now = ActOf(p);
        var to = now;
        if (!ActItems(slappy, ref to, NameIn(people, Whose(p)), NameIn(people, Other(p)), now) || NoWrites) return;
        var hand = Words.PoseActs[to].Place is 3 or 4;
        if (p.Giver == p.Receiver && !hand) return;
        // through the same add as the Add button, so no old finger or tongue kind stays behind
        slappy.RemovePose(p.Index);
        AddAct(slappy, Other(p), Whose(p), to);
    }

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
        Fit.CheckWrapped(Words.GposeOthersNote, width, 2);
        Fit.CheckWrapped(Words.PoseOutside, width, lines);
        Fit.CheckWrapped(Words.PoseTwoNeeded, width, lines);
        Fit.Check(Words.PickSomeone, nameW - ImGui.GetFrameHeight() - FramePadX * 2);
        var placeW = ActsWidth;
        if (!narrow) Fit.CheckWidth("GPose: [name]'s [place]", nameW + 2 * S + Fit.Width("'s") + Gap + placeW, width);
        if (!narrow) Fit.CheckWidth("GPose: with [name] [Add]", Fit.Width(Words.PosesWith) + Gap + nameW + Gap + ButtonWidth(null, Words.Add), width);
        var depthW = Fit.Width("00.0 cm") + Pad;
        Fit.Phrase("", "Alexandria Moonwhisper", "", width - H - Gap * 2 - depthW, out _);
        if (narrow) Fit.Phrase("", "Alexandria Moonwhisper", "'s pussy, right hand", width - H - Gap, out _);
        else Words.PoseLine("Alexandria Moonwhisper", "pussy, right hand", "Alexandria Moonwhisper", width - H - Gap * 2 - depthW);
        for (var i = 0; i < Words.PoseActs.Length; i++)
        {
            Fit.CheckWrapped(ActTip(i, "Alexandria Moonwhisper", "Alexandria Moonwhisper") + "\n" + Words.PoseMoveTip, 320 * S, 4);
            Fit.CheckWrapped(ActTip(i, "", ""), 320 * S, 3);
        }
        Fit.Check(Words.PoseNone, width);
        Fit.Check(Words.PoseClearAll, width - Pad * 2);
        Fit.CheckWidth("Settings for: [You] [icon]", Fit.Width(Words.SettingsFor) + Gap * 2 + WhoLeast + H, width);
        Fit.CheckWidth("Posing as: [You] [icon]", Fit.Width(Words.PosingAs) + Gap * 2 + WhoLeast + H, width);
    }
}
