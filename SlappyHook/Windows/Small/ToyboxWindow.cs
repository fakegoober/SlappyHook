using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>slappy's toys to hold. slappy draws the toys and their handles itself</summary>
public sealed class ToyboxWindow : SmallWindow
{
    public ToyboxWindow(ISlappy slappy) : base(slappy, Words.ToyboxTitle, "SlappyHookToybox", 300) { }

    protected override Accent Accent => Theme.Current.Fun;

    public bool TestOut { get; set; }

    public override bool Testing => TestOut;

    private bool Live => !Testing && !Debugging;

    private int picked;
    private bool dirty;
    private readonly ColourSlab colours = new("toybox");

    public Func<Vector2, Vector2, bool>? Covered { get; set; }

    protected override IEnumerable<string> Labels => Words.HeldToys.Select(t => t.Name);

    protected override (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (new KeyBlock.KeyLine[] { new(24, Words.ToyKey) }, "", null);

    protected override float WordsNeed() => new[]
    {
        Words.HeldToys.Max(t => Fit.Width(t.Name)) + PillsNeed(0, Words.ToyLeft, Words.ToyRight) + Gap * 2,
        ChoiceNeed(Words.ToyKeyModes), PillsNeed(0, Words.ToyMotionStart), BarNeed(Words.ToyTremble, "%.0f %%", 0, 300),
        BarNeed(Words.ToyShallow, "%.0f %%", 0, 100), BarNeed(Words.ToyStrokeSpeed, "%.0f / min", 5, 150),
        ColourSlab.RowNeed(Words.ToyColourMain, Words.LongestColour),
    }.Max();

    protected override void Body()
    {
        // 18+ only, like the dps
        if (!MainWindow.AdultOn && !Debugging)
        {
            IsOpen = false;
            return;
        }
        if (Live && !slappy.ToyboxHere) { Note(Words.MissingFeature); return; }
        if (Live && slappy.SelfSmall) { Note(Words.ToyboxSmall); return; }
        if (Live && slappy.GetSetting("DpsOn", true) is false) { Note(Words.ToyboxDpsOff); return; }
        if (Fit.Measuring) MeasureTips();

        foreach (var (name, kind) in Words.HeldToys) Toy(name, kind);
        Line();
        var wand = picked == Words.WandKind;
        ColourRow(Words.ToyColourMain, false);
        ColourRow(Words.ToyColourSecond[picked], true);
        if (wand)
        {
            Scale(Words.ToySizeName, false, true);
            SettingBar("ToyVibe", Words.ToyBuzz, 0, 200, 100, "%.0f %%", null, null);
            var shake = IsOn("RemoteToyShake") ? Number("RemoteToyShakeStrength", 1) * 100 : 0;
            if (BarRow("##toytremble", Words.ToyTremble, ref shake, 0, 300, "%.0f %%", Words.ToyTrembleTip) && Live)
            {
                slappy.SetSetting("RemoteToyShake", shake >= 0.5f, main: true);
                if (shake >= 0.5f) slappy.SetSetting("RemoteToyShakeStrength", shake / 100, main: true);
            }
        }
        else
        {
            Scale(Words.ToyLengthName, false, false);
            Scale(Words.ToyWidthName, true, false);
        }

        Line();
        var held = !Live || slappy.ToyIn(0) >= 0 || slappy.ToyIn(1) >= 0;
        var moving = Live && slappy.ToyMotion;
        PillRow(0, ("##toymotion", moving ? Words.ToyMotionStop : Words.ToyMotionStart, held ? Words.ToyMotionTip : Words.ToyHoldFirst, held,
            () => { if (Live) slappy.ToggleToyMotion(); }, null));
        var mode = IsOn("ToyMotionToggle") ? 0 : 1;
        ImGui.SetCursorPosX(left);
        if (Gui.Choice("##toymode", Words.ToyKeyModes, ref mode, W, new[] { Words.ToyKeyModeTip, Words.ToyKeyModeTip }) && Live)
            slappy.SetSetting("ToyMotionToggle", mode == 0, main: true);
        if (!wand)
        {
            var pattern = Math.Clamp((int)Number("ToyPattern", 0), 0, Words.ToyPatterns.Length - 1);
            Over(Words.ToyPattern);
            ImGui.SetCursorPosX(left);
            ImGui.SetNextItemWidth(W);
            using (var combo = Gui.Combo("##toypattern", Words.ToyPatterns[pattern]))
                if (combo)
                    for (var i = 0; i < Words.ToyPatterns.Length; i++)
                        if (ImGui.Selectable(Words.ToyPatterns[i], i == pattern) && Live) slappy.SetSetting("ToyPattern", i, main: true);
            // gone in slappy 0.1.1885, where the toy bends by itself
            if (!Live || slappy.HasSetting("ToyArch")) SettingBar("ToyArch", Words.ToyArch, 0, 100, 100, "%.0f %%", Words.ToyArchTip, null);
            SettingBar("ToySpeed", Words.ToyStrokeSpeed, 5, 150, 1, "%.0f / min", null, null);
            SettingBar("ToyDepthMin", Words.ToyShallow, 0, 100, 100, "%.0f %%", null, null);
            SettingBar("ToyDepth", Words.ToyDeep, 5, 100, 100, "%.0f %%", null, null);
        }
        Parts(new[] { KeysPart() });
    }

    /// <summary>click the name to set it up, L and R put it in a hand</summary>
    private void Toy(string name, int kind)
    {
        var pill = Fit.Width(Words.ToyRight) + 16 * S;
        var nameW = W - pill * 2 - Gap * 2;
        ImGui.SetCursorPosX(left);
        if (Button("##toy" + kind, null, name, new Vector2(nameW, H), lit: picked == kind, accent: Accent)) picked = kind;
        for (var side = 0; side < 2; side++)
        {
            ImGui.SameLine(left + nameW + Gap + side * (pill + Gap));
            var label = side == 0 ? Words.ToyLeft : Words.ToyRight;
            var on = Live && slappy.ToyIn(side) == kind;
            if (Button($"##toy{kind}side{side}", null, label, new Vector2(pill, H), lit: on, accent: Accent) && Live)
            {
                picked = kind;
                slappy.HoldToy(kind, side);
            }
        }
    }

    private void Scale(string label, bool width, bool both)
    {
        var v = (Live ? slappy.ToySize(picked, width) : 1) * 100;
        if (BarRow("##toy" + label, label, ref v, 50, 400, "%.0f %%", null, reset: new ResetTo(100, "%.0f %%")) && Live)
        {
            slappy.SetToySize(picked, v / 100, width);
            if (both) slappy.SetToySize(picked, v / 100, true);
            dirty = true;
        }
        // saved once you let go
        if (dirty && !ImGui.IsMouseDown(ImGuiMouseButton.Left)) { dirty = false; slappy.SaveToys(); }
    }

    private void ColourRow(string label, bool accent)
    {
        var now = Live ? slappy.ToyColour(picked, accent) : new Vector3(1, 0.3f, 0.62f);
        ImGui.SetCursorPosX(left);
        colours.Row(new ColourSlab.Menu(label, Array.Empty<(string, Vector3?, bool, Action)>(), now, c =>
        {
            if (!Live || LeashLookPanel.Same(c, now)) return;
            slappy.SetToyColour(picked, c, accent);
            dirty = true;
        }), label, Words.OwnColour, now, W, Words.ToyColourTip, null);
    }

    private bool IsOn(string field) => slappy.GetSetting(field, true) is true;

    private float Number(string field, float fallback) => slappy.GetSetting(field, true) is { } v ? Convert.ToSingle(v) : fallback;

    private void SettingBar(string field, string label, float min, float max, float scale, string format, string? tip, string? why)
    {
        why = slappy.HasSetting(field) ? why : Words.MissingSetting;
        var v = Math.Clamp(Number(field, min / scale) * scale, min, max);
        if (BarRow("##" + field, label, ref v, min, max, format, why ?? tip, why == null, DefaultOf(field, scale, format)) && Live)
            slappy.SetSetting(field, v / scale, main: true);
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (DrawnFrame == ImGui.GetFrameCount()) colours.Draw(LastPos, LastSize, Self, Focused, Covered);
    }

    private static void MeasureTips()
    {
        foreach (var t in new[] { Words.ToyColourTip, Words.ToyTrembleTip, Words.ToyMotionTip, Words.ToyHoldFirst, Words.ToyKeyModeTip, Words.ToyArchTip })
            Fit.CheckWrapped(t, 320 * S, 2);
    }
}
