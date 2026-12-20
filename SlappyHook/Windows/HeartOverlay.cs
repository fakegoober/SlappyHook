using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// the climax heart, flat: slappy's heart and its little buttons as discs like our other buttons. slappy still does
/// everything, this only draws and passes clicks on (ClimaxHeart.cs)
/// </summary>
public sealed class HeartOverlay
{
    private readonly ISlappy slappy;
    private readonly Action openDps;

    private float open, grow, allOpen, aimOpen;
    private bool armed, dragged, allOver, aimOver, milkOver;
    private double allKeep, aimKeep;
    private int keysFor = 19;

    /// <summary>for the self test: one of <see cref="Samples"/>, everything out, clicks do nothing</summary>
    public int? Sample { get; set; }

    /// <summary>for the self test</summary>
    public int Drawn { get; private set; }

    public HeartOverlay(ISlappy slappy, Action openDps)
    {
        this.slappy = slappy;
        this.openDps = openDps;
    }

    private static Theme T => Theme.Current;

    public static readonly string[] Samples = { "Idle", "In a DPS", "Building", "Waiting", "Squirt and milk", "Actor control" };

    private static HeartView SampleView(int i) => new(
        InDps: i is 1 or 3, Idle: i == 0, Dim: i is 0 or 3, Controlled: i == 5, Beat: 1f,
        BuildRing: i == 2 ? 0.6f : null, WaitRing: i == 3 ? 0.4f : null, TitsRing: null, Speed: 1.35f,
        Cum: i == 4 ? 2 : 1, Dirty: i != 0, Filled: i is 1 or 4, AnyFluid: true, Milk: i == 4, ClimaxOn: false,
        Scale: 1.2f, Opacity: 1f, At: new Vector2(-1));

    /// <summary>after the windows, every frame</summary>
    public void Draw()
    {
        var view = Sample is { } s ? SampleView(s) : MainWindow.AdultOn ? slappy.HeartNow() : null;
        if (view == null) { armed = false; open = 0; return; }
        Drawn++;
        var testing = Sample != null;
        var s1 = S * view.Scale;
        var heart = 96f * s1;
        var small = 40f * s1;
        var reach = heart * 0.72f;
        var pad = reach + small;
        var screen = ImGui.GetMainViewport();
        var at = view.At.X < 0 || view.At.Y < 0 ? screen.Size * new Vector2(0.62f, 0.55f) : view.At;
        at = Vector2.Clamp(at, new Vector2(pad - heart / 2), Vector2.Max(new Vector2(pad - heart / 2), screen.Size - new Vector2(pad + heart / 2)));
        var windowSize = new Vector2(pad * 2 + heart * 0.2f);
        ImGui.SetNextWindowPos(screen.Pos + at + new Vector2(heart / 2) - windowSize / 2, ImGuiCond.Always);
        ImGui.SetNextWindowSize(windowSize, ImGuiCond.Always);
        var pushed = T.PushWindow("Climax heart");
        using var padding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero).Push(ImGuiStyleVar.WindowBorderSize, 0f);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        try
        {
            if (ImGui.Begin("##slappyhookheart", flags)) Body(view, at, heart, small, reach, pad, windowSize, s1, testing);
            ImGui.End();
        }
        finally { Theme.PopWindowStyle(pushed); }
    }

    private void Body(HeartView v, Vector2 at, float heart, float small, float reach, float pad, Vector2 windowSize, float s1, bool testing)
    {
        var centre = ImGui.GetWindowPos() + windowSize / 2;
        var draw = ImGui.GetWindowDrawList();
        var mouse = ImGui.GetMousePos();
        var dt = MathF.Min(ImGui.GetIO().DeltaTime, 0.1f);
        var now = ImGui.GetTime();
        var alpha = v.Opacity;
        Vector4 A(Vector4 c) => Theme.Faded(c, alpha);

        // the little buttons come out once the heart is hovered and stay while the mouse goes on to them
        var windowHovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var onHeart = windowHovered && Vector2.Distance(mouse, centre) < heart * 0.45f;
        var near = windowHovered && Vector2.Distance(mouse, centre) < pad + small * (aimOpen > 0.5f || allOpen > 0.5f ? 0.7f : 0.2f);
        armed = testing || onHeart || (armed && near);
        open += ((armed ? 1f : 0f) - open) * (1f - MathF.Exp(-dt * 12f));
        if (testing) open = 1;

        // the heart
        ImGui.SetCursorScreenPos(centre - new Vector2(heart / 2));
        ImGui.InvisibleButton("##heart", new Vector2(heart));
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) Keys(19);
        grow += ((hovered ? 1f : 0f) - grow) * (1f - MathF.Exp(-dt * 14f));
        if (held && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 4f) && !testing)
        {
            dragged = true;
            slappy.HeartMoved(at + ImGui.GetIO().MouseDelta, false);
        }
        if (ImGui.IsItemDeactivated() && !testing)
        {
            if (dragged) slappy.HeartMoved(at, true);
            else if (!v.Idle) slappy.HeartClick(v.InDps);
            dragged = false;
        }
        if (hovered && v.InDps && ImGui.GetIO().MouseWheel != 0 && !testing) slappy.HeartWheel(ImGui.GetIO().MouseWheel);
        TipClear(HeartTip(v), centre, s1, above: false);

        var disc = heart * (0.86f + 0.06f * grow) * v.Beat;
        var accent = v.Controlled ? T.Now : T.Heart;
        // lit while something can come, like the heart buttons (decision 185); dim while waiting or with nothing going
        var bg = v.Dim ? hovered ? T.TileHover : T.TileBg : held ? Theme.Held(accent.Lit) : hovered ? Theme.Hover(accent.Lit) : accent.Lit;
        var fg = v.Dim ? accent.Colour : T.OnFill;
        draw.AddCircleFilled(centre, disc / 2, Theme.U32(A(bg)), CircleSegments(disc / 2));
        Glyph(draw, centre, FontAwesomeIcon.Heart, A(fg), heart * 0.38f);

        var ringR = heart * 0.52f;
        var stroke = 3f * s1;
        void Ring(float? left, Vector4 colour)
        {
            if (left is not { } l || l <= 0) return;
            draw.PathArcTo(centre, ringR, -MathF.PI / 2, -MathF.PI / 2 + MathF.Tau * l, CircleSegments(ringR));
            draw.PathStroke(Theme.U32(A(colour)), ImDrawFlags.None, stroke);
        }
        Ring(v.TitsRing, accent.Colour);
        Ring(v.BuildRing, T.Text);
        Ring(v.WaitRing, accent.Colour);
        if (v.InDps && hovered)
        {
            var text = $"{MathF.Round(v.Speed * 100f)}%";
            var size = ImGui.CalcTextSize(text);
            draw.AddText(centre + new Vector2(-size.X / 2, heart * 0.5f + 2f * s1 + stroke), Theme.U32(A(T.Text)), text);
        }

        // the little ones, out of the heart to its corners
        var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) };
        for (var b = 0; b < 4; b++)
        {
            if (b == 0 && v.Cum == 0) continue;
            if (v.Idle && (b == 1 || (b == 3 && !v.Filled))) continue;
            var o = b == 2 && v.Dirty ? 1f : open;
            if (o < 0.02f) continue;
            var ease = o * o * (3 - 2 * o);
            var spot = centre + corners[b] * reach / MathF.Sqrt(2f) * ease * 1.25f;
            var usable = b switch { 2 => v.Dirty, 3 => v.Filled, _ => true };
            var (icon, tip) = b switch
            {
                0 => (v.Cum == 2 ? FontAwesomeIcon.Water : FontAwesomeIcon.Splotch, v.Cum == 2 ? Words.HeartSquirtTip : Words.HeartCumTip),
                1 => (FontAwesomeIcon.Cog, Words.HeartSettingsTip),
                2 => (FontAwesomeIcon.Broom, Words.HeartCleanTip),
                _ => (FontAwesomeIcon.ArrowCircleDown, Words.HeartPushTip),
            };
            var over = Little($"##little{b}", spot, centre, small, ease, icon, usable, s1, alpha, b == 0 ? tip + "\n" + Words.HeartKeysTip : tip);
            if (ImGui.IsItemClicked() && usable && ease > 0.8f && !testing)
            {
                if (b == 1) openDps();
                else slappy.HeartButton(b, v.InDps);
            }
            if (b == 0 && ImGui.IsItemClicked(ImGuiMouseButton.Right)) Keys(20);
            // clean up, hovered: clean all beside it
            if (b == 2 && !slappy.InGpose || b == 2 && testing)
            {
                if (over || allOver) allKeep = now + 0.45;
                allOpen += ((now < allKeep && ease > 0.8f || testing ? 1f : 0f) - allOpen) * (1f - MathF.Exp(-dt * 14f));
                if (testing) allOpen = 1;
                allOver = false;
                if (allOpen > 0.03f)
                {
                    var e = allOpen * allOpen * (3 - 2 * allOpen);
                    allOver = Little("##cleanall", spot + new Vector2(small * 1.02f, small * 0.62f) * e, centre, small * 0.82f, e, FontAwesomeIcon.Soap,
                        v.AnyFluid, s1, alpha, Words.HeartCleanAllTip);
                    if (ImGui.IsItemClicked() && e > 0.8f && v.AnyFluid && !testing) slappy.HeartCleanAll();
                }
            }
            // cum, hovered: aimed cum beside it, and shoot milk with milk on
            if (b == 0 && (v.Cum != 2 || v.Milk))
            {
                if (over || aimOver || milkOver) aimKeep = now + 0.45;
                aimOpen += ((now < aimKeep && ease > 0.8f || testing ? 1f : 0f) - aimOpen) * (1f - MathF.Exp(-dt * 14f));
                if (testing) aimOpen = 1;
                aimOver = milkOver = false;
                var e = aimOpen * aimOpen * (3 - 2 * aimOpen);
                if (aimOpen > 0.03f && v.Milk)
                {
                    var milkAt = spot + (v.Cum == 2 ? new Vector2(small * 1.02f, -small * 0.62f) : new Vector2(small * 0.15f, -small * 1.3f)) * e;
                    milkOver = Little("##milk", milkAt, centre, small * 0.82f, e, FontAwesomeIcon.Tint, true, s1, alpha, Words.HeartMilkTip);
                    if (ImGui.IsItemClicked() && e > 0.8f && !testing) slappy.HeartMilk();
                }
                if (aimOpen > 0.03f && v.Cum != 2)
                {
                    aimOver = Little("##aim", spot + new Vector2(small * 1.02f, -small * 0.62f) * e, centre, small * 0.82f, e, FontAwesomeIcon.Crosshairs,
                        !v.ClimaxOn, s1, alpha, Words.HeartAimTip + "\n" + Words.HeartKeysTip);
                    if (ImGui.IsItemClicked() && e > 0.8f && !v.ClimaxOn && !testing) slappy.HeartAim();
                    if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) Keys(21);
                }
            }
        }
        KeysPopup(testing);
    }

    /// <summary>a little button: a disc that grows out, its name and what it does in the tooltip. true while hovered</summary>
    private static bool Little(string id, Vector2 at, Vector2 centre, float size, float ease, FontAwesomeIcon icon, bool usable, float s1, float alpha, string tip)
    {
        ImGui.SetCursorScreenPos(at - new Vector2(size / 2));
        ImGui.InvisibleButton(id, new Vector2(size));
        var over = ImGui.IsItemHovered() && ease > 0.8f;
        if (over) TipClear(usable ? tip : tip + "\n" + Words.HeartNothingYet, centre, s1, at.Y < centre.Y);
        var draw = ImGui.GetWindowDrawList();
        var d = size * (over && usable ? 1.08f : 1f) * (0.4f + 0.6f * ease);
        var fade = alpha * ease * (usable ? 1f : 0.45f);
        var bg = over && usable ? ImGui.IsItemActive() ? Theme.Held(T.Heart.Lit) : T.Heart.Lit : T.TileBg;
        var fg = over && usable ? T.OnFill : T.Heart.Colour;
        draw.AddCircleFilled(at, d / 2, Theme.U32(Theme.Faded(bg, fade)), CircleSegments(d / 2));
        Glyph(draw, at, icon, Theme.Faded(fg, fade), size * 0.44f);
        return over;
    }

    /// <summary>a tooltip by the mouse would cover the buttons, so it sits past the whole cluster, above or below</summary>
    private static void TipClear(string text, Vector2 centre, float s1, bool above)
    {
        if (!ImGui.IsItemHovered()) return;
        var screen = ImGui.GetMainViewport();
        var tall = ImGui.CalcTextSize(text, false, 320 * S).Y + ImGui.GetStyle().WindowPadding.Y * 2;
        // how far the outermost buttons reach: milk above, clean all below
        var up = centre.Y - 134f * s1;
        var down = centre.Y + 110f * s1;
        if (above && up - tall < screen.Pos.Y) above = false;
        else if (!above && down + tall > screen.Pos.Y + screen.Size.Y) above = true;
        ImGui.SetNextWindowPos(new Vector2(centre.X, above ? up : down), ImGuiCond.Always, new Vector2(0.5f, above ? 1f : 0f));
        Tip(text);
    }

    /// <summary>an icon at the heart's own size, from a font of that size: scaling blurs</summary>
    private static void Glyph(ImDrawListPtr draw, Vector2 centre, FontAwesomeIcon icon, Vector4 colour, float px)
    {
        using var font = HeartFont.PushIcons((int)MathF.Round(px / 2) * 2);
        CentredIcon(draw, centre, icon, colour, keepFont: font != null);
    }

    private string HeartTip(HeartView v)
    {
        var lines = new System.Collections.Generic.List<string> { Words.HeartName };
        if (v.Controlled) lines.Add(Words.HeartActorControl);
        lines.Add(v.Idle ? Words.HeartIdleTip : v.WaitRing != null ? Words.HeartWaitTip : Words.HeartClimaxTip);
        if (v.InDps) lines.Add(Words.HeartWheelTip);
        lines.Add(Words.HeartMoveTip);
        lines.Add(Words.HeartKeysTip);
        return string.Join("\n", lines);
    }

    private void Keys(int which)
    {
        keysFor = which;
        ImGui.OpenPopup("##heartkeys");
    }

    private void KeysPopup(bool dry)
    {
        using var popup = ImRaii.Popup("##heartkeys");
        if (!popup) return;
        var (name, command) = KeysOf(keysFor);
        Heading(name, T.Heart);
        var width = MathF.Max(260 * S, KeyBlock.Need(new[] { new KeyBlock.KeyLine(keysFor, name) }, command) + 120 * S);
        KeyBlock.Draw(slappy, new[] { new KeyBlock.KeyLine(keysFor, name) }, command, ImGui.GetCursorPosX(), width, dry);
    }

    public static (string Name, string Command) KeysOf(int which) => which switch
    {
        20 => ("Cum", "/slappy cum"),
        21 => ("Aimed cum", "/slappy cum aim"),
        _ => ("Climax", "/slappy dps climax"),
    };

    /// <summary>every tooltip, without drawing</summary>
    public static void Measure()
    {
        foreach (var t in new[] { Words.HeartName, Words.HeartActorControl, Words.HeartIdleTip, Words.HeartWaitTip, Words.HeartClimaxTip,
                     Words.HeartWheelTip, Words.HeartMoveTip, Words.HeartKeysTip, Words.HeartSquirtTip, Words.HeartCumTip, Words.HeartSettingsTip,
                     Words.HeartCleanTip, Words.HeartPushTip, Words.HeartCleanAllTip, Words.HeartMilkTip, Words.HeartAimTip, Words.HeartNothingYet })
            foreach (var line in t.Split('\n')) Fit.CheckWrapped(line, 320 * S, 2);
    }
}
