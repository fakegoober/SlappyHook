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

/// <summary>Grab & Kiss in gpose. not 18+, so with 18+ off it's the only section</summary>
public sealed class DpsGposeGrab
{
    private readonly ISlappy slappy;

    /// <summary>made up people</summary>
    public bool Testing { get; set; }
    /// <summary>sample window, nothing is sent</summary>
    public bool DryRun { get; set; }
    private bool NoWrites => Testing || DryRun;

    private static readonly Person TestPerson = new(1, "Alexandria Moonwhisper");

    public DpsGposeGrab(ISlappy slappy) => this.slappy = slappy;

    private static nint Posing =>
        Plugin.Targets.GPoseTarget is Dalamud.Game.ClientState.Objects.Types.ICharacter { ObjectIndex: >= 200 } t ? t.Address : 0;

    public void Draw(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        var locked = slappy.HandLock;
        if (Check(Words.HandLockWord, ref locked) && !NoWrites) slappy.SetHandLock(locked);
        var key = slappy.GetSetting("HandLockKey", true) is int k && k != 0 ? slappy.KeyLabel(k) : null;
        Tip(key != null ? Words.HandLockKeyTip(key) : Words.HandLockTip);
        // under each other if they don't fit
        if (TwoChecksFit(width)) ImGui.SameLine(x0 + width / 2);
        else ImGui.SetCursorPosX(x0);
        var crouch = slappy.PoseCrouch;
        if (Check(Words.PoseCrouchLabel, ref crouch) && !NoWrites) slappy.SetPoseCrouch(crouch);
        Tip(Words.PoseCrouchTip);

        // greyed while nothing is held
        ImGui.SetCursorPosX(x0);
        Gui.TxtDim(Words.LetGoWord);
        var l = slappy.PoseHandHolds(0);
        var r = slappy.PoseHandHolds(1);
        var kiss = slappy.PoseKissing;
        Pills(x0, width,
            ("##letl", Words.LeftHandWord, l, () => slappy.PoseLetGo(0)),
            ("##letr", Words.RightHandWord, r, () => slappy.PoseLetGo(1)),
            ("##letk", Words.Kiss, kiss, () => slappy.PoseLetGo(2)),
            ("##leta", Words.AllWord, l || r || kiss, () => slappy.PoseLetGo(3)));

        // yours, then whoever's grabs are kept
        ImGui.Dummy(new Vector2(1, Gap));
        ImGui.SetCursorPosX(x0);
        Gui.TxtDim(Words.PoseFiles);
        var me = Testing ? TestPerson.Actor : Posing;
        // under each other if they don't fit
        var both = ButtonsFit(width);
        var half = both ? (width - Gap) / 2 : width;
        ImGui.SetCursorPosX(x0);
        if (Button("##export", null, Words.ExportPose, new Vector2(half, H), enabled: me != 0) && !NoWrites) slappy.ExportPose(me);
        Tip(me != 0 ? Words.ExportPoseTip : Words.ExportNeedsSomeone);
        if (both) ImGui.SameLine(0, Gap);
        else ImGui.SetCursorPosX(x0);
        var folder = slappy.PosesFolder;
        if (Button("##folder", null, Words.OpenPosesFolder, new Vector2(half, H), enabled: folder != null) && folder != null && !NoWrites) OpenFolder(folder);
        var said = Testing ? "Saved pose_20261218_214500.pose" : slappy.PoseExportSaid;
        if (said.Length > 0)
        {
            ImGui.SetCursorPosX(x0);
            ImGui.PushTextWrapPos(x0 + width);
            Gui.TxtDim(said);
            ImGui.PopTextWrapPos();
        }
        var others = Testing ? new[] { TestPerson } : slappy.PoseHolders();
        if (others.Count == 0) return;
        ImGui.Dummy(new Vector2(1, Gap));
        ImGui.SetCursorPosX(x0);
        Gui.TxtDim(Words.OthersHolding);
        var tools = H * 2 + Gap;
        foreach (var who in others)
        {
            using var id = ImRaii.PushId("other" + who.Actor);
            ImGui.SetCursorPosX(x0);
            var name = Fit.Phrase("", who.FullName, "", width - tools - Gap * 2, out var cut);
            RowText(name);
            if (cut) Tip(who.FullName);
            ImGui.SameLine(x0 + width - tools);
            if (Icon("##export", FontAwesomeIcon.FileExport, Words.ExportPoseOf(who.FullName)) && !NoWrites) slappy.ExportPose(who.Actor);
            ImGui.SameLine(0, Gap);
            if (Icon("##letgo", FontAwesomeIcon.HandPaper, Words.LetGoOf(who.FullName)) && !NoWrites) slappy.PoseLetGoOf(who.Actor);
        }
    }

    private static bool TwoChecksFit(float width) =>
        SettingsDrawer.BoxWidth + Fit.Width(Words.HandLockWord) + Gap * 2 <= width / 2 && SettingsDrawer.BoxWidth + Fit.Width(Words.PoseCrouchLabel) <= width / 2;

    /// <summary>four in a row, or two rows</summary>
    private static int PillsPerRow(float width) =>
        new[] { Words.LeftHandWord, Words.RightHandWord, Words.Kiss, Words.AllWord }.Max(Fit.Width) + 12 * S <= (width - 3 * Gap) / 4 ? 4 : 2;

    private void Pills(float x0, float width, params (string Id, string Label, bool Enabled, Action Do)[] pills)
    {
        var per = PillsPerRow(width);
        var each = (width - (per - 1) * Gap) / per;
        for (var i = 0; i < pills.Length; i++)
        {
            if (i % per > 0) ImGui.SameLine(x0 + i % per * (each + Gap));
            else ImGui.SetCursorPosX(x0);
            var p = pills[i];
            if (Button(p.Id, null, p.Label, new Vector2(each, H), enabled: p.Enabled) && !NoWrites) p.Do();
            Tip(p.Enabled ? i == 3 ? Words.LetGoAllTip : null : Words.NothingHeld);
            Fit.Check(p.Label, each - 12 * S);
        }
    }

    private static bool ButtonsFit(float width) => Fit.Width(Words.OpenPosesFolder) + 12 * S <= (width - Gap) / 2 &&
                                                   Fit.Width(Words.ExportPose) + 12 * S <= (width - Gap) / 2;

    private static void OpenFolder(string folder)
    {
        try
        {
            System.IO.Directory.CreateDirectory(folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = folder, UseShellExecute = true });
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Opening the poses folder failed");
        }
    }

    public void Measure(float width)
    {
        var checks = TwoChecksFit(width) ? width / 2 : width;
        Fit.Check(Words.HandLockWord, checks - SettingsDrawer.BoxWidth - Gap);
        Fit.Check(Words.PoseCrouchLabel, checks - SettingsDrawer.BoxWidth);
        var per = PillsPerRow(width);
        var each = (width - (per - 1) * Gap) / per;
        foreach (var t in new[] { Words.LeftHandWord, Words.RightHandWord, Words.Kiss, Words.AllWord }) Fit.Check(t, each - 12 * S);
        var half = ButtonsFit(width) ? (width - Gap) / 2 : width;
        Fit.Check(Words.ExportPose, half - 12 * S);
        Fit.Check(Words.OpenPosesFolder, half - 12 * S);
        Fit.CheckWrapped("Saved pose_20261218_214500.pose", width, 1);
    }
}
