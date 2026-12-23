using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface;

namespace SlappyHook.Ui;

public static partial class Gui
{
    /// <summary>where the words start in a bar, and above one</summary>
    public static float BarPad => T.Cards ? 8 * S : ImGui.GetStyle().FramePadding.X;

    /// <summary>room for its name and its widest value</summary>
    public static float BarNeed(string label, string format, float min, float max) => T.Cards
        ? BarPad * 2 + (label.Length > 0 ? Fit.Width(label) + Gap * 2 : 0) + ReadoutWidth(format, min, max)
        : ImGui.GetStyle().FramePadding.X * 2 + Fit.Width(label.Length > 0 ? label + "  " : "") + ReadoutWidth(format, min, max);

    /// <summary>a slider with its name and value inside. ctrl+click to type</summary>
    public static bool Bar(string id, string label, ref float value, float min, float max, string format, float width, bool log = false) =>
        Bar(id, label, ref value, min, max, format, width, 0, log);

    /// <summary>the same without an end. min and max are only for measuring</summary>
    public static bool DragBar(string id, string label, ref float value, float speed, float min, float max, string format, float width) =>
        Bar(id, label, ref value, min, max, format, width, speed);

    private static bool Bar(string id, string label, ref float value, float min, float max, string format, float width, float speed, bool log = false)
    {
        var flags = log ? ImGuiSliderFlags.AlwaysClamp | ImGuiSliderFlags.Logarithmic : ImGuiSliderFlags.AlwaysClamp;
        Count(Kind.Slider);
        Fit.CheckWidth("bar " + label + ": name + value " + SettingsDrawer.Show(format, max), BarNeed(label, format, min, max), width);
        if (!T.Cards)
        {
            ImGui.SetNextItemWidth(width);
            if (speed > 0) return ImGui.DragFloat(id, ref value, speed, 0, 0, label.Replace("%", "%%") + "  " + format);
            return ImGui.SliderFloat(id, ref value, min, max, label.Length > 0 ? label.Replace("%", "%%") + "  " + format : format,
                flags);
        }
        var uid = ImGui.GetID(id);
        var greyed = Greyed;
        var isTyping = typing.Contains(uid);
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, ImGui.GetFrameHeight());
        var draw = ImGui.GetWindowDrawList();
        var hovered = !greyed && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(p, p + size);
        uint C(Vector4 c) => greyed ? Theme.U32(c with { W = c.W * 0.6f }) : Theme.U32(c);
        if (!isTyping)
        {
            draw.AddRectFilled(p, p + size, C(hovered ? T.WellHover : T.Well), BarRounding);
            // a faint rim, at 0 % it was hard to see
            draw.AddRect(p, p + size, C(T.Washed(T.Well, 0.10f)), BarRounding, ImDrawFlags.None, MathF.Max(1, MathF.Round(S)));
            var f = speed > 0 ? 0 : log ? Fraction(MathF.Log(MathF.Max(value, min)), MathF.Log(min), MathF.Log(max)) : Fraction(value, min, max);
            if (f > 0)
            {
                // clipped, so a short fill keeps the round corners
                draw.PushClipRect(p, new Vector2(p.X + (f >= 1 ? size.X : 2 * S + f * (size.X - 4 * S)), p.Y + size.Y), true);
                draw.AddRectFilled(p, p + size, C(BarFill ?? T.Washed(T.Well, 0.22f)), BarRounding);
                draw.PopClipRect();
            }
        }
        var push = T.PushSliderInner(isTyping);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabMinSize, 1f);
        ImGui.SetNextItemWidth(width);
        var changed = speed > 0 ? ImGui.DragFloat(id, ref value, speed, 0, 0, format)
            : ImGui.SliderFloat(id, ref value, min, max, format, flags);
        ImGui.PopStyleVar();
        Theme.PopPanel(push);
        if (ImGui.IsItemActive() && ImGui.GetIO().WantTextInput) typing.Add(uid);
        else if (!ImGui.IsItemActive()) typing.Remove(uid);
        if (isTyping) return changed;
        var colour = greyed ? Theme.Exact(T.TextOff) : Theme.U32(BarFill != null ? T.Text : T.TileText);
        var y = p.Y + (size.Y - ImGui.GetTextLineHeight()) / 2;
        var shown = SettingsDrawer.Show(format, value);
        draw.AddText(new Vector2(p.X + BarPad, y), colour, label);
        draw.AddText(new Vector2(p.X + size.X - BarPad - Fit.Width(shown), y), colour, shown);
        return changed;
    }

    private static float BarRounding => 6 * S;

    /// <summary>null for the usual colour</summary>
    public static Vector4? BarFill { get; set; }

    /// <summary>opens a part of the window. flat on purpose, buttons that do something look like buttons</summary>
    public static bool Opener(string id, string label, Vector2 size, bool open)
    {
        Count(Kind.Button);
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (open || hovered)
            draw.AddRectFilled(p, p + size, Theme.U32(T.Cards ? T.Washed(T.CardBg, open ? 0.12f : 0.06f) : open ? T.ButtonHeld : T.ButtonHover),
                T.Cards ? 6 * S : ImGui.GetStyle().FrameRounding);
        var colour = open ? T.Text : hovered ? T.TileText : T.TextDim;
        var text = ImGui.CalcTextSize(label);
        var x = p.X + (size.X - text.X - IconGap - ArrowWidth) / 2;
        draw.AddText(new Vector2(MathF.Round(x), p.Y + (size.Y - text.Y) / 2), Theme.U32(colour), label);
        Arrow(draw, new Vector2(x + text.X + IconGap + ArrowWidth / 2, p.Y + size.Y / 2), open, colour);
        Fit.Inside("opener", label, size.X - IconGap - ArrowWidth - 4 * S);
        return clicked;
    }

    public static float OpenerNeed(string label) => Fit.Width(label) + IconGap + ArrowWidth + 4 * S;

    private static float ArrowWidth => 8 * S;

    public static void Arrow(ImDrawListPtr draw, Vector2 c, bool up, Vector4 colour)
    {
        // whole pixels, so it's sharp at any scale
        var thick = Stroke(1.5f * S);
        c = Snap(c, thick);
        var (w, h) = (MathF.Round(ArrowWidth / 2), MathF.Round((up ? -2f : 2f) * S));
        Smooth(draw);
        draw.PathLineTo(c + new Vector2(-w, -h));
        draw.PathLineTo(c + new Vector2(0, h));
        draw.PathLineTo(c + new Vector2(w, -h));
        draw.PathStroke(Theme.U32(colour), ImDrawFlags.None, thick);
    }

    /// <summary>one pixel, on the pixel grid</summary>
    public static void HairLine(ImDrawListPtr draw, Vector2 a, Vector2 b, uint colour)
    {
        var thick = Stroke(1 * S);
        draw.AddLine(Snap(a, thick), Snap(b, thick), colour, thick);
    }

    /// <summary>whole pixels, at least one</summary>
    public static float Stroke(float want) => MathF.Max(1, MathF.Round(want));

    /// <summary>odd widths sit on pixel centres, even ones on edges</summary>
    public static Vector2 Snap(Vector2 p, float thick)
    {
        var half = (int)thick % 2 == 1 ? 0.5f : 0f;
        return new Vector2(MathF.Floor(p.X) + half, MathF.Floor(p.Y) + half);
    }

    public static void Smooth(ImDrawListPtr draw) =>
        draw.Flags |= ImDrawListFlags.AntiAliasedLines | ImDrawListFlags.AntiAliasedLinesUseTex | ImDrawListFlags.AntiAliasedFill;

    /// <summary>icon next to the name, or only the icon when small</summary>
    public static bool FlatTile(string id, FontAwesomeIcon icon, string? label, Vector2 size, bool lit, bool enabled, Accent accent, float scale = 1,
        bool box = false)
    {
        Count(Kind.Tile);
        var draw = ImGui.GetWindowDrawList();
        var clicked = TileFace(id, size, lit, enabled, accent, out var p, out var text, Kind.Tile);
        var iconColour = enabled ? T.IconOn(accent, lit) : T.Cards ? T.TextOff : T.TextDim;
        if (label == null)
        {
            CentredIcon(draw, p + size / 2, icon, iconColour, scale: scale);
            return clicked;
        }
        var ts = ImGui.CalcTextSize(label);
        if (box)
        {
            // icon over the name. a long name takes two lines
            var lines = BoxLines(label, size.X);
            var iconH = BoxIcon * scale;
            var textH = lines.Length * ts.Y;
            var top = p.Y + (size.Y - iconH - BoxGap - textH) / 2;
            CentredIcon(draw, new Vector2(p.X + size.X / 2, top + iconH / 2), icon, iconColour, scale: scale * BoxIconScale);
            for (var i = 0; i < lines.Length; i++)
            {
                var lw = ImGui.CalcTextSize(lines[i]).X;
                draw.AddText(new Vector2(MathF.Round(p.X + (size.X - lw) / 2), MathF.Round(top + iconH + BoxGap + i * ts.Y)), Theme.U32(text), lines[i]);
                Fit.Inside("box tile", lines[i], size.X - 8 * S);
            }
            return clicked;
        }
        var iconW = FlatIcon * scale;
        var x = p.X + (size.X - ts.X - iconW - IconGap) / 2;
        CentredIcon(draw, new Vector2(x + iconW / 2, p.Y + size.Y / 2), icon, iconColour, scale: scale);
        draw.AddText(new Vector2(MathF.Round(x + iconW + IconGap), p.Y + (size.Y - ts.Y) / 2), Theme.U32(text), label);
        Fit.Inside("flat tile", label, size.X - iconW - IconGap - 4 * S);
        return clicked;
    }

    private static float FlatIcon => 18 * S;
    public const float BoxIconScale = 1.5f;
    private static float BoxIcon => 26 * S;
    private static float BoxGap => 4 * S;
    public static float BoxTileNeed(string label) => Fit.Width(label) + 12 * S;
    /// <summary>split at the space nearest the middle if it doesn't fit on one line</summary>
    public static string[] BoxLines(string label, float width)
    {
        if (BoxTileNeed(label) <= width + 0.5f || !label.Contains(' ')) return new[] { label };
        var spaces = Enumerable.Range(0, label.Length).Where(i => label[i] == ' ').ToArray();
        var at = spaces.MinBy(i => MathF.Abs(Fit.Width(label[..i]) - Fit.Width(label[(i + 1)..])));
        return new[] { label[..at], label[(at + 1)..] };
    }
    /// <summary>the narrowest box the name fits in, on two lines if it can</summary>
    public static float BoxTileLeast(string label) => label.Split(' ').Max(w => Fit.Width(w)) + 12 * S;
    public static float FlatTileNeed(string label, float scale = 1) => FlatIcon * scale + IconGap + Fit.Width(label) + 4 * S;

    /// <summary>a small dropdown inside a row of text</summary>
    public static bool Slim(string id, string text, float width)
    {
        Count(Kind.Combo);
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(width, H));
        var hovered = ImGui.IsItemHovered();
        var from = p + new Vector2(0, (H - 20 * S) / 2);
        draw.AddRectFilled(from, from + new Vector2(width, 20 * S), Theme.U32(hovered ? T.WellHover : T.Well), T.Round ? 10 * S : ImGui.GetStyle().FrameRounding);
        var colour = hovered ? T.TileText : T.TextDim;
        var shown = Fit.Phrase("", text, "", width - SlimNeed(""), out _);
        draw.AddText(new Vector2(p.X + SlimPad, p.Y + (H - ImGui.GetTextLineHeight()) / 2), Theme.U32(colour), shown);
        Arrow(draw, new Vector2(p.X + width - SlimPad - ArrowWidth / 2, p.Y + H / 2), false, colour);
        return clicked;
    }

    private static float SlimPad => 8 * S;
    public static float SlimNeed(string text) => SlimPad * 2 + Gap + ArrowWidth + Fit.Width(text);

    public static void Caption(string text, float width)
    {
        Fit.Check(text, width);
        TxtDim(text);
    }
}
