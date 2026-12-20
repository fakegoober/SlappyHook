using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

public sealed partial class LeashWindow : SmallWindow
{
    // leashes between characters in gpose

    private nint poseHolder, poseLeashed;
    private int poseSide = 1;
    private LeashLook? poseLook;
    /// <summary>the leash clicked in the list, by who and whom: a new look moves it in slappy's list</summary>
    private (nint Holder, nint Leashed)? posePicked;

    /// <summary>made up characters</summary>
    public bool TestGposeLeash { get; set; }

    private IReadOnlyList<Person> PoseCharacters() => Testing
        ? new[] { new Person(1, "Alexandrine Delacroix"), new Person(2, "Kiri Tsukishiro") }
        : slappy.PoseCharacters();

    private static string NameIn(IReadOnlyList<Person> people, nint actor) => people.FirstOrDefault(p => p.Actor == actor)?.FullName ?? "";

    private void Gpose()
    {
        var people = PoseCharacters();
        if (people.Count < 2)
        {
            Dim(Words.PoseTwoNeeded, W);
            return;
        }
        var leashes = Testing ? new[] { new PoseLeash(0, 1, 2, 1, 0.8f, new LeashLook("chain", "steel", null), true) } : slappy.PoseLeashes();
        // a lone one is picked by itself (4.8)
        var picked = leashes.FirstOrDefault(l => (l.Holder, l.Leashed) == posePicked) ?? (leashes.Count == 1 ? leashes[0] : null);
        // one look box: the picked leash's, or the new one's while nothing is picked
        GroupHeading(Words.NewPoseLeash, toolsWidth: H + Gap);
        ImGui.SameLine(left + W - H);
        poseLook ??= Testing ? new LeashLook("chain", "steel", null) : slappy.NextLook;
        if (picked != null)
        {
            LookCog(Words.PoseLeashLookOf(NameIn(people, picked.Holder), NameIn(people, picked.Leashed)));
            var p = picked;
            Subject = new LookSubject(p.Look, l => { if (!Testing) slappy.SetPoseLeashLook(p, l); });
        }
        else
        {
            LookCog(Words.NewPoseLeash + ".");
            Subject = new LookSubject(poseLook, l => poseLook = l);
        }
        PosePick("##holder", Words.Holder, Words.HolderTip, people, ref poseHolder);
        PosePick("##leashed", Words.Leashed, Words.LeashedTip, people, ref poseLeashed);
        Label(Words.InHand);
        Fit.CheckWidth(Words.InHand + ": " + Words.SideShort[0] + " | " + Words.SideShort[1], SegmentedWidth(Words.SideShort[0], Words.SideShort[1]), ControlWidth);
        Segmented("##inhand", Words.SideShort[0], Words.SideShort[1], ref poseSide);
        var known = people.Any(p => p.Actor == poseHolder) && people.Any(p => p.Actor == poseLeashed);
        var why = !known ? Words.PosePickBoth : poseHolder == poseLeashed ? Words.PoseNotSelf : null;
        ImGui.SetCursorPosX(left + Col);
        var addW = ButtonWidth(FontAwesomeIcon.Plus, Words.AddLeash);
        if (Button("##addleash", FontAwesomeIcon.Plus, Words.AddLeash, new Vector2(addW, H), enabled: why == null) && !Testing)
        {
            slappy.AddPoseLeash(poseHolder, poseLeashed, poseSide, poseLook);
            posePicked = (poseHolder, poseLeashed);
        }
        Tip(why ?? Words.AddLeashTip);

        Line();
        GroupHeading(Words.PoseLeashesHeading);
        if (leashes.Count == 0) Dim(Words.NoPoseLeashes, W);
        foreach (var l in leashes)
        {
            using var id = ImRaii.PushId(l.Index);
            ImGui.SetCursorPosX(left);
            if (Icon("##x", FontAwesomeIcon.Times, Words.TakeOffPoseLeash) && !Testing) slappy.RemovePoseLeash(l);
            ImGui.SameLine(0, Gap);
            var sideW = ButtonWidth(null, Words.SideShort[1]);
            if (Button("##side", null, Words.SideShort[l.Side == 0 ? 0 : 1], new Vector2(sideW, H)) && !Testing) slappy.SetPoseLeashSide(l, 1 - l.Side);
            Tip(Words.PoseSideTip);
            ImGui.SameLine(0, Gap);
            var clipW = l.Moved ? H + Gap : 0;
            var room = W - H - sideW - Gap * 2 - clipW;
            // click to pick: the length and the look are for this one
            var line = Words.PoseLeashLine(NameIn(people, l.Holder), NameIn(people, l.Leashed), room);
            using (ImRaii.PushStyle(ImGuiStyleVar.SelectableTextAlign, new Vector2(0, 0.5f)))
                if (ImGui.Selectable(line + "##row", l == picked, ImGuiSelectableFlags.None, new Vector2(room, H)))
                {
                    picked = l == picked && leashes.Count > 1 ? null : l;
                    posePicked = picked == null ? null : (picked.Holder, picked.Leashed);
                }
            if (leashes.Count > 1) Tip(l == picked ? Words.SceneRowUnpickTip : Words.PoseLeashPickTip);
            if (!l.Moved) continue;
            ImGui.SameLine(left + W - H);
            if (Icon("##clip", FontAwesomeIcon.Link, Words.ClipBackTip, size: H) && !Testing) slappy.ClipBackPoseLeash(l);
        }
        {
            Label(Words.ChainLength, Words.PoseLengthTip);
            var v = picked != null ? picked.Length * 100 : 100;
            if (SliderAt("##poselength", ref v, 10, 100, "%.0f %%", ControlWidth, picked != null ? Words.PoseLengthTip : leashes.Count > 0 ? Words.ScenePickRow : Words.NoPoseLeashes,
                    enabled: picked != null, reset: LengthDefault) && !Testing && picked != null)
                slappy.SetPoseLeashLength(picked, v / 100);
            Label(Words.ChainScale, Words.SizeTip);
            var size = Math.Clamp(GetF("LeashChainScale", 1), 0.5f, 2f) * 100;
            if (SliderAt("##posescale", ref size, 50, 200, "%.0f %%", ControlWidth, Words.KeptAfterGpose,
                    reset: DefaultOf("LeashChainScale", 100, "%.0f %%"))) SetS("LeashChainScale", size / 100);
            Label(Words.KeepsOffBody, Words.GapFromBodyTip);
            var off = GetF("LeashClearance", 0.19f) * 100;
            if (SliderAt("##posekeepsoff", ref off, 0, 50, "%.0f cm", ControlWidth, Words.KeptAfterGpose,
                    reset: DefaultOf("LeashClearance", 100, "%.0f cm"))) SetS("LeashClearance", off / 100);
        }
        if (leashes.Count > 0)
        {
            ImGui.SetCursorPosX(left);
            // imgui rounds the width of a line up, so leave a pixel
            ImGui.PushTextWrapPos(left + W - 1 * S);
            Gui.TxtDim(Words.PoseClipHint);
            ImGui.PopTextWrapPos();
        }
    }

    protected override void MeasureCatalogue()
    {
        if (Balloons)
        {
            MeasureScene(Words.SceneBalloon);
            return;
        }
        Fit.CheckWrapped(Words.NewPoseLeash + ".\n" + Words.ShowLook, 320 * S, 3);
        Fit.CheckWrapped(Words.NewPoseLeash + ".\n" + Words.HideLook, 320 * S, 3);
        Fit.CheckWrapped(Words.PoseLeashLookOf("Alexandrine Delacroix", "Alexandrine Delacroix") + "\n" + Words.ShowLook, 320 * S, 3);
        foreach (var t in new[] { Words.PoseLeashPickTip, Words.SceneRowUnpickTip, Words.ScenePickRow }) Fit.CheckWrapped(t, 320 * S, 2);
        foreach (var t in new[] { Words.KeptAfterGpose, Words.PoseLengthTip })
            Fit.CheckWrapped(t + "\n" + Words.RightClickReset, 320 * S, 4);
        Fit.Check(Words.NewPoseLeash, W - H - Gap);
        Fit.Check(Words.PoseLeashesHeading, W);
        Fit.Check(Words.PickSomeone, ControlWidth - ImGui.GetFrameHeight() - FramePadX * 2);
        Fit.CheckWidth(Words.AddLeash, ButtonWidth(FontAwesomeIcon.Plus, Words.AddLeash), ControlWidth);
        var lineRoom = W - H - ButtonWidth(null, Words.SideShort[1]) - Gap * 2 - H - Gap;
        Words.PoseLeashLine("Alexandrine Delacroix", "Alexandrine Delacroix", lineRoom);
        Fit.Check(Words.SideShort[0], ButtonWidth(null, Words.SideShort[1]) - Pad * 2);
        Fit.CheckWrapped(Words.NoPoseLeashes, W, 2);
        Fit.CheckWrapped(Words.PoseClipHint, W, 3);
        Fit.CheckWrapped(Words.PoseTwoNeeded, W, 2);
        CheckSlider("chain length", Words.Mixed, 10, 100, ControlWidth);
        CheckSlider("chain scale", "%.0f %%", 50, 200, ControlWidth);
        CheckSlider("keeps off the body", "%.0f cm", 0, 50, ControlWidth);
        foreach (var l in Labels) Fit.Check(l, Col - Gap * 2);
    }
}
