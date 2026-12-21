using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>slappy's idle face: a face style worn outside a DPS (IdleFace.cs, 0.1.1660)</summary>
public sealed class IdleFaceWindow : SmallWindow
{
    protected override Accent Accent => Theme.Current.Fun;

    public IdleFaceWindow(ISlappy slappy) : base(slappy, Words.FaceTitle, "SlappyHookFace", 300) { }

    public void Open()
    {
        EndDebug();
        IsOpen = true;
    }

    protected override IEnumerable<string> Labels => new[] { Words.FaceStrength, Words.FaceTongueLift, Words.FaceTongueOut, Words.FaceDrool, Words.FaceStop };

    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (Array.Empty<Ui.KeyBlock.KeyLine>(), "/slappy face", Words.NoKeyMacro);

    protected override float WordsNeed() => new[]
    {
        BarNeed(Words.FaceStrength, "%.0f %%", 5, 500), BarNeed(Words.FaceTongueLift, "%+.0f°", -30, 30),
        Fit.Width(Words.FaceTongueOut) + BarPad + H + Gap, Fit.Width(Words.FaceDrool) + BarPad + H + Gap,
        PillsNeed(0, Words.DroolSet(false), Words.DroolSet(true), Words.FaceClickIt), PillsNeed(0, Words.FaceStop),
    }.Max();

    private float GetF(string field, float fallback) => slappy.GetSetting(field, true) is { } v ? Convert.ToSingle(v) : fallback;
    private void SetS(string field, object value) => slappy.SetSetting(field, value, main: true);

    protected override void Body()
    {
        var looks = slappy.IdleFaces();
        if (looks.Count == 0)
        {
            Note(Words.FaceMissing);
            return;
        }
        var lala = slappy.SelfLalafell;
        var picked = slappy.GetSetting("IdleFace", true) as int? ?? 0;
        var current = looks.FirstOrDefault(l => l.Id == picked);
        ImGui.SetCursorPosX(left);
        ImGui.SetNextItemWidth(W);
        using (var combo = Gui.Combo("##idleface", current?.Name ?? Words.FaceNone))
        {
            if (combo)
            {
                if (ImGui.Selectable(Words.FaceNone, picked == 0) && picked != 0) SetS("IdleFace", 0);
                foreach (var everyday in new[] { true, false })
                {
                    if (!everyday) ImGui.Separator();
                    foreach (var look in looks.Where(l => l.Everyday == everyday))
                    {
                        if (ImGui.Selectable(look.Name, look.Id == picked) && look.Id != picked) SetS("IdleFace", look.Id);
                        Tip(Words.FaceLips(look.Lips));
                    }
                }
            }
        }
        Tip(Words.FaceStyleTip);

        var on = current != null;
        var strength = Math.Clamp(GetF("IdleFaceStrength", 0.8f), 0.05f, 5f) * 100;
        if (BarRow("##facestrength", Words.FaceStrength, ref strength, 5, 500, "%.0f %%", Words.FaceStrengthTip, on,
                DefaultOf("IdleFaceStrength", 100, "%.0f %%"))) SetS("IdleFaceStrength", strength / 100);
        var lift = GetF("IdleFaceTongueLift", 0);
        if (BarRow("##facelift", Words.FaceTongueLift, ref lift, -30, 30, "%+.0f°", Words.FaceTongueLiftTip, on,
                DefaultOf("IdleFaceTongueLift", 1, "%+.0f°"))) SetS("IdleFaceTongueLift", lift);

        var tongue = slappy.GetSetting("IdleFaceTongue", true) is true;
        if (ToggleRow("##facetongue", Words.FaceTongueOut, ref tongue, Words.FaceTongueOutTip, on)) SetS("IdleFaceTongue", tongue);
        var drool = slappy.GetSetting("IdleFaceDrool", true) is true;
        if (ToggleRow("##facedrool", Words.FaceDrool, ref drool, lala ? Words.FaceDroolLala : Words.FaceDroolTip, on && !lala)) SetS("IdleFaceDrool", drool);

        if (on && drool && !lala && slappy.DroolHere)
        {
            var picking = slappy.DroolPicking;
            if (picking >= 0) slappy.DroolShown();
            ImGui.Dummy(new System.Numerics.Vector2(1, 0));
            PillRow(0,
                ("##idlelip", picking == 0 ? Words.FaceClickIt : Words.DroolSet(false), picking == 0 ? Words.DroolClick(false, null) : Words.DroolSetTip, true,
                    () => slappy.PickDrool(picking == 0 ? -1 : 0), null),
                ("##idletongue", picking == 1 ? Words.FaceClickIt : Words.DroolSet(true), picking == 1 ? Words.DroolClick(true, null) : Words.DroolSetTip, true,
                    () => slappy.PickDrool(picking == 1 ? -1 : 1), null));
        }
        ImGui.Dummy(new System.Numerics.Vector2(1, 0));
        PillRow(0, ("##facestop", Words.FaceStop, Words.FaceStopTip, on, () => { if (!Testing && !Debugging) slappy.StopIdleFace(); }, null));
        Parts(new[] { KeysPart() });
    }
}
