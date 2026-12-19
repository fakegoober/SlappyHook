using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// open while kissing mode is on, and closing it turns that off. slappy's "Kiss their lips (hold)" only
/// works with its own button, so ours does what /slappy kiss target does: click to start, click to stop
/// </summary>
public sealed class KissWindow : SmallWindow
{
    public KissWindow(ISlappy slappy) : base(slappy, Words.KissTitle, "SlappyHookKiss", 300) { }

    protected override IEnumerable<string> Labels => new[] { Words.KissSound };

    /// <summary>closed with the x while kissing mode is on</summary>
    public Action? ClosedByHand { get; set; }

    /// <summary>kissing mode ended, so it's not you closing it</summary>
    public bool ClosingForMode { get; set; }

    public void Open()
    {
        EndDebug();
        IsOpen = true;
    }

    public override void OnClose()
    {
        base.OnClose();
        if (!ClosingForMode) ClosedByHand?.Invoke();
        ClosingForMode = false;
    }

    protected override float WordsNeed() => new[]
    {
        PillsNeed(H + Gap, Words.KissTargetShort, new[] { Words.SetLipsShort, Words.PickingLipsShort }.MaxBy(Fit.Width)!),
        Fit.Width(Words.KissCrouch) + BarPad + H + Gap, Words.KissSounds.Max(Fit.Width) + ImGui.GetFrameHeight() + Gap * 2,
    }.Max();

    protected override void Body()
    {
        var lala = slappy.SelfLalafell;
        var sounds = Words.KissSounds;
        var at = Math.Clamp(slappy.GetSetting("KissSounds", true) as int? ?? 0, 0, sounds.Length - 1);
        ImGui.SetCursorPosX(left);
        ImGui.SetNextItemWidth(W);
        using (var combo = Gui.Combo("##kisssound", sounds[at]))
        {
            if (combo)
                for (var i = 0; i < sounds.Length; i++)
                    if (ImGui.Selectable(sounds[i], i == at) && i != at) slappy.SetSetting("KissSounds", i, main: true);
        }
        Tip(Words.KissSound);

        var crouch = slappy.GetSetting("KissCrouch", true) is true;
        if (ToggleRow("##crouch", Words.KissCrouch, ref crouch, Words.KissCrouchTip) && !Testing && !Debugging)
            slappy.SetSetting("KissCrouch", crouch, main: true);

        var lipsSet = slappy.GetSetting("LipsOffsetSet", true) is true;
        ImGui.Dummy(new Vector2(1, 0));
        PillRow(H + Gap,
            ("##kisstarget", Words.KissTargetShort, lala ? Words.KissLalafell : Words.KissTarget + ". " + Words.KissTargetTip, !lala,
                () => { if (!Testing && !Debugging) slappy.RunSlappy("kiss target"); }, null),
            ("##setlips", slappy.LipsPicking ? Words.PickingLipsShort : Words.SetLipsShort, lala ? Words.KissLalafell : Words.SetLips + ". " + Words.SetLipsTip,
                !lala, () => { if (!Testing && !Debugging) slappy.ToggleLipsPicking(); }, null));
        ImGui.SameLine(left + W - H);
        if (Icon("##resetlips", FontAwesomeIcon.Undo, lipsSet ? Words.ResetLips + "." : Words.LipsDefault, lipsSet) && !Testing && !Debugging)
        {
            slappy.SetSetting("LipsOffsetSet", false, main: true);
            slappy.SetSetting("LipsOffset", Vector3.Zero, main: true);
        }
        Parts(new[] { KeysPart() });
    }

    protected override (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (new KeyBlock.KeyLine[] { new(15, Words.KeyOnLips), new(8, Words.KeyAnywhere) }, "/slappy kiss target", null);
}
