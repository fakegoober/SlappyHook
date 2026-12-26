using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface;
using Dalamud.Utility;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>how big the main window and its parts are, and dragging it bigger</summary>
public sealed partial class MainWindow
{
    private static readonly SlappyAction[] AllActions = TogetherActions.Concat(FunActions).ToArray();
    private static readonly SlappyAction[] TogetherNoLeash = TogetherActions.Where(a => a != SlappyAction.Leash).ToArray();
    private static readonly SlappyAction[] AllNoLeash = TogetherNoLeash.Concat(FunActions).ToArray();
    /// <summary>off hides the dps and the leash everywhere</summary>
    public static bool AdultOn { get; set; } = true;
    private static SlappyAction[] TogetherShown => AdultOn ? TogetherActions : TogetherNoLeash;
    private static SlappyAction[] ShownActions => AdultOn ? AllActions : AllNoLeash;

    /// <summary>the small window of an action or row</summary>
    public Func<DebugTarget, SmallWindow?> WindowFor { get; set; } = _ => null;

    /// <summary>without starting anything</summary>
    public Action<SmallWindow> ToggleWindow { get; set; } = _ => { };

    /// <summary>for the ones without sample data (kiss, hug, fight, phone)</summary>
    public Func<SlappyAction, SmallWindow?> ActionWindowFor { get; set; } = _ => null;

    public Func<bool> DpsOpen { get; set; } = () => false;
    /// <summary>the dps settings show these buttons now, so they can be hidden here</summary>
    public Func<bool> DpsButtonsElsewhere { get; set; } = () => false;
    public Action ToggleDps { get; set; } = () => { };
    public Action? Closed { get; set; }

    private float LayoutW => config.ActionsGrouped
        ? Between(MathF.Max(500 * S - ImGui.GetStyle().WindowPadding.X * 2, OriginalNeed(false)),
            MathF.Max(420 * S - ImGui.GetStyle().WindowPadding.X * 2, OriginalNeed(true)), shapeT)
        : 420 * S - ImGui.GetStyle().WindowPadding.X * 2;

    /// <summary>0 is big, 1 is small</summary>
    private float shapeT;

    /// <summary>at least 36</summary>
    private static float SmallBox => 36 * S * TogetherShown.Concat(FunActions).Max(ScaleOf);

    /// <summary>every box as wide as the longest name needs, so each group fits one row</summary>
    private static float OriginalBoxOf(bool small) => small ? SmallBox : OriginalBox;
    private static float OriginalBox
    {
        get
        {
            // as wide as the tallest box is high
            var all = TogetherShown.Concat(FunActions).ToArray();
            var wide = all.Max(a => BoxTileLeast(Words.Label(a)));
            var two = all.Any(a => BoxLines(Words.Label(a), wide).Length > 1);
            return MathF.Max(wide, BoxRowH * all.Max(ScaleOf) + (two ? ImGui.GetTextLineHeight() : 0));
        }
    }
    private static float OriginalNeed(bool small)
    {
        var n = TogetherShown.Length + FunActions.Length;
        var inner = n * OriginalBoxOf(small) + (n - 2) * TileGap;
        return inner + CardPad * 4 + CardGap;
    }
    /// <summary>nobody in the world, so the tutorial's rows can't end anything</summary>
    private static readonly nint DemoActor = -1;
    private static readonly NowRow[] DemoRows =
    {
        new() { Kind = NowKind.Carry, Who = new Person(DemoActor, Words.DemoName1) },
        new() { Kind = NowKind.Hold, Who = new Person(DemoActor, Words.DemoName2), Side = 0 },
        new() { Kind = NowKind.Hug, Who = new Person(DemoActor, Words.DemoName3) },
    };

    /// <summary>marks its parts as they're drawn</summary>
    public Tutorial? Tutorial { get; set; }

    /// <summary>for the self test</summary>
    public Tutorial? DpsTutorial { get; set; }

    /// <summary>for the self test</summary>
    public ActionTutorial? ActionTutorial { get; set; }

    /// <summary>for the self test</summary>
    public Tutorial? AdultAsk { get; set; }

    /// <summary>from a card's top left to where the cursor is now</summary>
    private void MarkPart(string part, Vector2 from, float w) =>
        Ui.Tutorial.Mark(part, from - new Vector2(CardPad, 0), new Vector2(from.X - CardPad + w + CardPad * 2, ImGui.GetCursorScreenPos().Y - CardGap));

    /// <summary>for the self test</summary>
    public bool OriginalDps { get; private set; }
    /// <summary>each tab has its own width</summary>
    private float ContentW => tab == 1 ? settingsW : LayoutW + extraW;

    /// <summary>without a saved size</summary>
    private float SettingsLeastW => 420 * S - ImGui.GetStyle().WindowPadding.X * 2;
    private static float SettingsLeastH => 440 * S;
    private Glide settingsWGlide, settingsHGlide, easeW, easeH;
    /// <summary>gliding while you switch tabs</summary>
    private float settingsW, settingsH;
    private bool easing;
    private Vector2 lastContent;
    private float slappyContentH;

    private Vector2 SettingsExtraSaved
    {
        get
        {
#if SELFTEST
            return Vector2.Zero;
#else
            return new Vector2(config.SettingsWider, config.SettingsTaller);
#endif
        }
    }

    /// <summary>before the window begins</summary>
    private void StepSettingsSize(bool snap)
    {
        if (tab != 1) return;
        var opening = tabDrawn != 1;
#if SELFTEST
        snap = true;   // the test only measures finished sizes
#endif
        if (opening && !snap)
        {
            settingsWGlide.Step(lastContent.X, snap: true);
            settingsHGlide.Step(MathF.Max(1, lastContent.Y - bodyTopWas), snap: true);
        }
        settingsW = settingsWGlide.Step(SettingsLeastW + SettingsExtraSaved.X * S, snap);
        settingsH = settingsHGlide.Step(SettingsLeastH + SettingsExtraSaved.Y * S, snap);
    }

    /// <summary>glides back to the slappy tab's size after settings</summary>
    private Vector2 NextContentSize()
    {
#if !SELFTEST
        if (easing && tab == 0 && dragFrom == default)
        {
            var w = easeW.Step(ContentW);
            var h = easeH.Step(slappyContentH);
            if (easeW.Moving || easeH.Moving) return new Vector2(w, h);
        }
#endif
        easing = false;
        return new Vector2(ContentW, 0);
    }

    /// <summary>imgui's own measurement, the glide back starts from it</summary>
    private unsafe void RecordContent()
    {
        var win = ImGuiP.GetCurrentWindow().Handle;
        var h = win->DC.CursorMaxPos.Y - win->DC.CursorStartPos.Y;
        if (tab == 0 && tabDrawn == 1)
        {
            easing = true;
            easeW.Step(lastContent.X, snap: true);
            easeH.Step(lastContent.Y, snap: true);
        }
        if (tab == 0) slappyContentH = h;
        lastContent = new Vector2(easing && tab == 0 ? easeW.At : ContentW, easing && tab == 0 ? easeH.At : h);
    }

    private float bodyTopWas;

    private float InnerW => ContentW - CardPad * 2;

    private Glide wider, taller;
    private float extraW, extraH;
    private Vector2 dragFrom, dragExtra;
#if SELFTEST
    /// <summary>the test never touches your own size</summary>
    public Vector2 TestExtra { get; set; }
    private Vector2 SavedExtra => tab == 1 ? Vector2.Zero : TestExtra;
#else
    /// <summary>what you dragged on, per tab</summary>
    private Vector2 SavedExtra => tab == 1 ? new(config.SettingsWider, config.SettingsTaller) : new(config.MainWider, config.MainTaller);
#endif

    /// <summary>before the window begins, else the content is a frame behind</summary>
    public void StepExtra()
    {
        var snap = lastFrame < ImGui.GetFrameCount() - 1;
        var dragging = ImGui.IsMouseDown(ImGuiMouseButton.Left) && dragFrom != default;
        // stays the same while settings show
        var main = new Vector2(config.MainWider, config.MainTaller);
#if SELFTEST
        main = TestExtra;
#endif
        extraW = wider.Step(main.X * S, snap || dragging);
        extraH = taller.Step(main.Y * S, snap || dragging);
        StepSettingsSize(snap || dragging);
    }

    private void SaveExtra(Vector2 units)
    {
        SaveExtraLive(units);
#if !SELFTEST
        config.Save();
#endif
    }

    /// <summary>
    /// the window still sizes itself, this only adds to it. not measured as content, or it would keep
    /// growing
    /// </summary>
    private unsafe void SizeGrip()
    {
        var win = ImGuiP.GetCurrentWindow().Handle;
        var keep = win->DC.CursorMaxPos;
        var keepIdeal = win->DC.IdealMaxPos;
        var size = 14 * S;
        var corner = ImGui.GetWindowPos() + ImGui.GetWindowSize();
        var at = corner - new Vector2(size, size);
        ImGui.PushClipRect(ImGui.GetWindowPos(), corner, false);
        ImGui.SetCursorScreenPos(at);
        ImGui.InvisibleButton("##sizegrip", new Vector2(size, size));
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        if (ImGui.IsItemActivated()) { dragFrom = ImGui.GetMousePos(); dragExtra = SavedExtra; }
        if (held)
        {
            var d = (ImGui.GetMousePos() - dragFrom) / S;
            SaveExtraLive(new Vector2(Math.Clamp(dragExtra.X + d.X, 0, 400), Math.Clamp(dragExtra.Y + d.Y, 0, 600)));
        }
        if (ImGui.IsItemDeactivated()) { SaveExtra(SavedExtra); dragFrom = default; }
        if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) SaveExtra(Vector2.Zero);
        if (hovered || held) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNwse);
        if (hovered && !held) Tip(Words.DragSize);
        var colour = Theme.U32(T.Grip(hovered, held));
        var r = ImGui.GetStyle().WindowRounding;
        var inset = MathF.Max(2 * S, r * 0.3f);
        ImGui.GetWindowDrawList().AddTriangleFilled(corner - new Vector2(inset, size), corner - new Vector2(inset, inset), corner - new Vector2(size, inset), colour);
        ImGui.PopClipRect();
        win->DC.CursorMaxPos = keep;
        win->DC.IdealMaxPos = keepIdeal;
    }

    /// <summary>shows right away, saved when you let go</summary>
    private void SaveExtraLive(Vector2 units)
    {
#if SELFTEST
        if (tab == 0) TestExtra = units;
#else
        if (tab == 1) (config.SettingsWider, config.SettingsTaller) = (units.X, units.Y);
        else (config.MainWider, config.MainTaller) = (units.X, units.Y);
#endif
    }
    private static float TabH => 30 * S;

    private static float NameRowH => 26 * S;
    private static float IconRowH => 30 * S;
    private static float BoxRowH => 56 * S;
    private static bool BoxOn { get; set; }
    private float ActionsHeight(bool small, bool scaled = true)
    {
        var (rows, _, heights) = ActionLayout(small, InnerW, scaled);
        return heights.Sum() + (rows.Count - 1) * TileGap;
    }

    /// <summary>11 in a row when small, 3 when big, fewer if they'd get too narrow. shorter rows are centred</summary>
    private static (List<SlappyAction[]> Rows, float Each, float[] Heights) ActionLayout(bool small, float w, bool scaled = true)
    {
        float Scale(SlappyAction a) => scaled ? ScaleOf(a) : 1;
        var box = !small && BoxOn;
        var most = small ? Math.Min(12, ShownActions.Length) : box ? 5 : 3;
        for (var n = most; ; n--)
        {
            // even rows: 9, then 5 + 4, then 3 + 3 + 3
            var rows = Ui.Layout.Spread(ShownActions, n);
            var longest = rows.Max(r => r.Length);
            var each = (w - (longest - 1) * TileGap) / longest;
            var heights = rows.Select(r => (small ? IconRowH : box ? BoxRowH : NameRowH) * (r.Length == 0 ? 1 : r.Max(Scale))).ToArray();
            var fits = small ? heights.Max() <= each + 0.5f
                : box ? rows.All(r => r.All(a => BoxTileNeed(Words.Label(a)) <= each + 0.5f))
                : rows.All(r => r.All(a => FlatTileNeed(Words.Label(a), Scale(a)) <= each + 0.5f));
            if (!fits && n > 1) continue;
            if (small && longest < Math.Min(most, ShownActions.Length)) heights = heights.Select(_ => each).ToArray();
            return (rows, each, heights);
        }
    }

    /// <summary>a row takes its biggest</summary>
    private static float ScaleOf(SlappyAction a) => FunActions.Contains(a) ? ButtonScale.Fun : ButtonScale.Together;
    private static float RowScale(SlappyAction[] row) => row.Length == 0 ? 1 : row.Max(ScaleOf);

    /// <summary>for the self test</summary>
    public (float Actions, float Each, float TileH, float Letters, float LetterEach, float LetterH) ScaleLayout()
    {
        var small = config.CompactActions;
        var (_, each, heights) = ActionLayout(small, InnerW);
        var l = DpsRow.LetterLayout(InnerW, LetterWant(small ? 1 : 0), DpsSquare(), !config.DpsIcons);
        return (ActionsHeight(small), each, heights.Max(), l.Block, l.Each, l.TileH);
    }

    /// <summary>how high a letter wants to be, then all of them together</summary>
    private float LetterWant(float t, bool scaled = true) => config.DpsTwoRows
        ? (30 * S + originalDpsGrow / 2) * (scaled ? ButtonScale.Dps : 1)
        : Between(52, 38, t) * S * (scaled ? ButtonScale.Dps : 1);

    /// <summary>height you dragged on that the boxes can't use</summary>
    private float originalDpsGrow;
    private float LettersH(float t) => config.DpsTwoRows
        ? DpsRow.OriginalBlock(InnerW, LetterWant(t), !config.DpsIcons)
        : DpsRow.LetterLayout(InnerW, LetterWant(t), DpsSquare(), !config.DpsIcons).Block;

    /// <summary>as big as the action squares when small</summary>
    private float DpsSquare()
    {
        if (!config.CompactActions || ButtonScale.Dps < 1.01f) return 0;
        var (rows, each, _) = ActionLayout(true, InnerW);
        return rows.Count > 1 ? each : 0;
    }

    private static float Between(float big, float small, float t) => big + (small - big) * t;

    private Glide shape, nowHeight, dpsAway;

    /// <summary>the dps card without its letters, as last drawn</summary>
    private float dpsRest;
    private int lastFrame = -10;

    /// <summary>the tab without its actions and letters, as last drawn</summary>
    private float restH;
}
