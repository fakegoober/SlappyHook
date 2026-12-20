using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace SlappyHook.Ui;

/// <summary>
/// drawing helpers. colours and shapes come from <see cref="Theme.Current"/>. a lit button also gets a
/// ring, so "on" never shows by colour alone
/// </summary>
public static partial class Gui
{
    public static float S => ImGuiHelpers.GlobalScale;

    /// <summary>height of a control, or the font's if that's bigger</summary>
    public static float H => MathF.Max(24 * S, ImGui.GetFrameHeight());

    public static float Gap => 4 * S;

    /// <summary>left and right inside a text button</summary>
    public static float Pad => 10 * S;

    public static float IconGap => 6 * S;

    /// <summary>left and right inside a frame. texts are measured with this</summary>
    public static float FramePadX => TextIn ?? MathF.Max(ImGui.GetStyle().FramePadding.X, T.FramePadUnits * S);

    /// <summary>set by the small windows, so dropdowns and switch rows start their words where the bars do</summary>
    public static float? TextIn { get; set; }

    /// <summary>side of a checkbox's box</summary>
    public static float BoxSide => T.Cards ? MathF.Round(MathF.Max(18 * S, ImGui.GetFontSize())) : ImGui.GetFrameHeight();

    /// <summary>the box plus the room before the label</summary>
    public static float BoxWidth => BoxSide + ImGui.GetStyle().ItemInnerSpacing.X;

    public enum Kind { Card, Check, Slider, Combo, Segmented, Search, Icon, Button, Heart, Letter, Tile }

    public static readonly int[] Drawn = new int[Enum.GetValues<Kind>().Length];

    private static void Count(Kind k) => Drawn[(int)k]++;

    public static void CountLetter() => Count(Kind.Letter);
    public static void CountHeart() => Count(Kind.Heart);
    public static void CountIcon() => Count(Kind.Icon);

    private static Theme T => Theme.Current;

    public static void Txt(string text)
    {
        ImGui.TextUnformatted(text);
        Fit.Drawn(text);
    }

    /// <summary>something is broken, wrapped to width</summary>
    public static void TxtBad(string text, float width)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        TxtColored(Theme.Current.Bad, text);
        ImGui.PopTextWrapPos();
    }

    public static void TxtDim(string text)
    {
        ImGui.TextDisabled(text);
        Fit.Drawn(text);
    }

    public static void TxtColored(Vector4 colour, string text)
    {
        ImGui.TextColored(colour, text);
        Fit.Drawn(text);
    }

    /// <summary>also shows on greyed items</summary>
    public static void Tip(string? text)
    {
        if (string.IsNullOrEmpty(text) || !ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) return;
        using var tip = ImRaii.Tooltip();
        ImGui.PushTextWrapPos(320 * S);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }

    public static Vector2 IconSize(FontAwesomeIcon icon)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        if (Glyph.Own(icon)) return Glyph.Size(icon, ImGui.GetFontSize());
        return ImGui.CalcTextSize(icon.ToIconString());
    }

    public static float ButtonWidth(FontAwesomeIcon? icon, string? label)
    {
        var w = Pad * 2;
        if (icon is { } i) w += IconSize(i).X;
        if (!string.IsNullOrEmpty(label)) w += ImGui.CalcTextSize(label).X + (icon != null ? IconGap : 0);
        return w;
    }

    /// <summary>what a resting control sits in, a step away from what's behind it</summary>
    public static Vector4 Quiet => cardOpen ? T.Well : T.CardBg;

    /// <summary>the part you can't change is grey, the key is bright</summary>
    public static void KeyWords(Vector2 p, Vector2 size, string pre, string key, string post, bool set, Vector4? keyColour = null)
    {
        var draw = ImGui.GetWindowDrawList();
        var w = ImGui.CalcTextSize(pre + key + post).X;
        var x = MathF.Round(p.X + (size.X - w) / 2);
        var y = MathF.Round(p.Y + (size.Y - ImGui.GetTextLineHeight()) / 2);
        draw.AddText(new Vector2(x, y), Theme.U32(T.TextDim), pre);
        x += ImGui.CalcTextSize(pre).X;
        draw.AddText(new Vector2(x, y), Theme.U32(keyColour ?? (set ? T.Text : T.TextDim)), key);
        x += ImGui.CalcTextSize(key).X;
        draw.AddText(new Vector2(x, y), Theme.U32(T.TextDim), post);
        Fit.Inside("key", pre + key + post, size.X - Pad * 2);
    }

    /// <summary>a ring while waiting for a key. not lit, lit means on</summary>
    public static void CaptureRing(Vector2 p, Vector2 size, Accent accent)
    {
        ImGui.GetWindowDrawList().AddRect(p, p + size, Theme.U32(accent.Colour), ImGui.GetStyle().FrameRounding, ImDrawFlags.None, 2 * S);
    }

    /// <summary>what a control sits on, for the knob's ring</summary>
    public static Vector4 Surface => cardOpen ? Theme.Opaque(T.CardBg) : Theme.Opaque(T.Ground);

    public static bool Greyed => ImGui.GetCurrentContext().CurrentItemFlags.HasFlag(ImGuiItemFlags.Disabled);

    /// <summary>the same when greyed, only the letter is dimmer</summary>
    public static Vector4 TileFill(bool enabled) => Colours(enabled, false, false, false, false, null, null, tile: true).Bg;

    /// <summary>shared by buttons, tiles and letters</summary>
    private static (Vector4 Bg, Vector4 Fg) Colours(bool enabled, bool hovered, bool held, bool lit, bool danger, Accent? accent, Vector4? fill,
        bool tile = false, bool bright = false)
    {
        Vector4 bg, fg;
        if (T.Cards && fill == null && !lit && !(danger && T.DangerFill != null))
        {
            // a light wash on hover, no outline. greyed keeps the fill and dims the words
            var q = Quiet;
            bg = !enabled ? q : held ? T.Washed(q, 0.08f) : hovered ? T.Washed(q, 0.05f) : q;
            fg = !enabled ? T.TextOff : danger ? T.Danger : bright ? T.Text : tile || hovered ? T.TileText : T.TextDim;
            return (bg, fg);
        }
        if (fill is { } f)
        {
            bg = held ? Theme.Held(f) : hovered ? Theme.Hover(f) : f;
            fg = T.OnFill;
        }
        else if (danger && T.DangerFill is { } red)
        {
            bg = held ? Theme.Held(red) : hovered ? Theme.Hover(red) : red;
            fg = T.OnFill;
        }
        else if (lit)
        {
            var l = T.LitFill(accent);
            bg = held ? Theme.Held(l) : hovered ? Theme.Hover(l) : l;
            fg = T.Round ? T.OnFill : T.Text;
        }
        else
        {
            bg = held ? T.ButtonHeld : hovered ? T.ButtonHover : T.ButtonBg;
            fg = danger ? T.Danger : T.Round ? T.TileText : T.Text;
        }
        if (!enabled)
        {
            bg = Theme.Faded(fill ?? (danger && T.DangerFill is { } r ? r : T.ButtonBg), 0.5f);
            // dimmer than a normal button that's just off
            fg = T.Round ? Theme.Faded(T.TextDim, 0.6f) : T.TextDim;
        }
        return (bg, fg);
    }

    /// <summary>background and ring for buttons that draw their own content. fg is the colour to draw it in</summary>
    public static bool Face(string id, Vector2 size, bool lit, bool enabled, Accent? accent, float rounding, out Vector2 at, out Vector4 fg)
    {
        var draw = ImGui.GetWindowDrawList();
        at = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered() && enabled;
        var held = ImGui.IsItemActive() && enabled;
        var (bg, text) = Colours(enabled, hovered, held, lit, false, accent, null);
        draw.AddRectFilled(at, at + size, Theme.U32(bg), rounding);
        if (lit) draw.AddRect(at, at + size, Theme.U32(T.LitRing), rounding, ImDrawFlags.None, 2 * S);
        fg = text;
        return clicked && enabled;
    }

    /// <summary>drawn by hand so it can be lit, red, or greyed with a tooltip</summary>
    public static bool Button(string id, FontAwesomeIcon? icon, string? label, Vector2 size, bool lit = false, bool enabled = true,
        bool danger = false, Vector4? iconColour = null, Accent? accent = null, Vector4? fill = null, bool rim = false, float corner = -1, bool bright = false)
    {
        Count(icon != null && string.IsNullOrEmpty(label) ? Kind.Icon : Kind.Button);
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered() && enabled;
        var held = ImGui.IsItemActive() && enabled;
        var (bg, text) = Colours(enabled, hovered, held, lit, danger, accent, fill, bright: bright);
        var rounding = corner >= 0 ? corner : T.Rounding(size);
        draw.AddRectFilled(p, p + size, Theme.U32(bg), rounding);
        if (lit) draw.AddRect(p, p + size, Theme.U32(T.LitRing), rounding, ImDrawFlags.None, 2 * S);
        if (danger) draw.AddRect(p, p + size, Theme.U32(T.Danger), rounding, ImDrawFlags.None, (T.DangerFill != null ? 1.5f : 1f) * S);

        var iconSize = icon is { } ic ? IconSize(ic) : Vector2.Zero;
        var labelSize = string.IsNullOrEmpty(label) ? Vector2.Zero : ImGui.CalcTextSize(label);
        var gap = icon != null && labelSize.X > 0 ? IconGap : 0;
        var x = p.X + (size.X - iconSize.X - gap - labelSize.X) / 2;
        if (icon is { } i)
        {
            var c = enabled && !lit && fill == null ? iconColour ?? (accent is { } a ? T.IconOn(a, false) : text) : text;
            // icons sit unevenly in their line, so centre what you see
            if (labelSize.X > 0) GlyphAt(draw, new Vector2(x + iconSize.X / 2, p.Y + size.Y / 2), i, c, inkX: false);
            else
            {
                // a wide one a size smaller, it nearly touched the edge. the person with a plus is heavier on its left
                using var small = iconSize.X > size.X * 0.62f && !Glyph.Own(i) ? ButtonScale.PushSmall() : null;
                var nudge = new Vector2(i == FontAwesomeIcon.UserPlus ? MathF.Round(1 * S) : 0, 0);
                if (small != null) CentredIcon(draw, p + size / 2 + nudge, i, c, keepFont: true);
                else GlyphAt(draw, p + size / 2, i, c);
            }
        }
        if (labelSize.X > 0)
            draw.AddText(new Vector2(x + iconSize.X + gap, p.Y + (InkMiddle(label!, size.Y))), Theme.U32(text), label!);
        Fit.Inside("button", label ?? "", size.X - iconSize.X - gap - 4 * S);
        Fit.Drawn("button " + (label ?? id));
        return clicked && enabled;
    }

    /// <summary>round in slappy's look. with colour only the icon lights up</summary>
    public static bool Icon(string id, FontAwesomeIcon icon, string? tip, bool enabled = true, bool lit = false, float? size = null, Accent? accent = null, Vector4? colour = null)
    {
        var s = size ?? H;
        var clicked = Button(id, icon, null, new Vector2(s, s), lit, enabled, accent: accent, iconColour: colour, rim: true);
        Tip(tip);
        return clicked;
    }

    /// <summary>for the self test: the icon's drawn size, and how far its middle is off the disc's</summary>
    public static string RoundIconInk { get; private set; } = "";

    /// <summary>a small icon on a disc. the disc goes around the icon's real middle, the icon has to sit on whole pixels</summary>
    public static unsafe void RoundIcon(ImDrawListPtr draw, Vector2 centre, float size, FontAwesomeIcon icon, Vector4 bg, Vector4 fg)
    {
        using var small = ButtonScale.PushSmall();
        using var normal = small == null ? ImRaii.PushFont(UiBuilder.IconFont) : null;
        var (at, ink) = Place(centre, icon, true);
        draw.AddCircleFilled(ink, size / 2, Theme.U32(bg), CircleSegments(size / 2));
        draw.AddText(at, Theme.U32(fg), icon.ToIconString());
#if SELFTEST
        var g = ImGui.GetFont().FindGlyph(icon.ToIconString()[0]);
        if (g != null) RoundIconInk = $"{g->X1 - g->X0:0.0} x {g->Y1 - g->Y0:0.0} px in a {size:0} px disc, disc moved {(ink - centre).X:0.00}, {(ink - centre).Y:0.00}";
#endif
    }

    /// <summary>only the icon, with a light wash on hover. small is for beside a heading</summary>
    public static bool Bare(string id, FontAwesomeIcon icon, string? tip, Vector4? colour = null, bool enabled = true, bool small = false)
    {
        Count(Kind.Icon);
        var draw = ImGui.GetWindowDrawList();
        var size = new Vector2(H, H);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered() && enabled;
        if (hovered) draw.AddRectFilled(p, p + size, Theme.U32(Theme.Faded(T.Text, ImGui.IsItemActive() ? 0.14f : 0.08f)), T.Rounding(size));
        var c = !enabled ? T.TextOff : colour ?? (hovered ? T.Text : T.TextDim);
        Tip(tip);
        using var font = small ? ButtonScale.PushSmall() : null;
        if (font != null) CentredIcon(draw, p + size / 2, icon, c, keepFont: true);
        else GlyphAt(draw, p + size / 2, icon, c);
        return clicked && enabled;
    }

    /// <summary>for the self test, what drew itself with <see cref="TileFace"/></summary>
    public static readonly System.Collections.Generic.HashSet<Kind> TileFaced = new();

    /// <summary>one look for the action tiles and the dps letters: usable, greyed or lit. true on a click</summary>
    public static bool TileFace(string id, Vector2 size, bool lit, bool enabled, Accent accent, out Vector2 at, out Vector4 fg, Kind kind)
    {
        TileFaced.Add(kind);
        var draw = ImGui.GetWindowDrawList();
        at = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered() && enabled;
        var held = ImGui.IsItemActive() && enabled;
        var (bg, text) = Colours(enabled, hovered, held, lit, false, accent, null, tile: true);
        var rounding = T.Round ? TileRounding : ImGui.GetStyle().FrameRounding;
        draw.AddRectFilled(at, at + size, Theme.U32(bg), rounding);
        if (lit) draw.AddRect(at, at + size, Theme.U32(T.LitRing), rounding, ImDrawFlags.None, 2 * S);
        fg = text;
        return clicked && enabled;
    }

    public static float TileRounding => 8 * S;

    /// <summary>never scaled, that blurs. keepFont uses the font that's already pushed</summary>
    public static void CentredIcon(ImDrawListPtr draw, Vector2 centre, FontAwesomeIcon icon, Vector4 colour, bool keepFont = false, float scale = 1)
    {
        using var font = keepFont ? null : ImRaii.PushFont(UiBuilder.IconFont);
        // a bigger font instead of scaling. our own icons draw at any size
        if (scale > 1.01f && Glyph.Own(icon))
        {
            Glyph.Draw(draw, centre, icon, Theme.U32(colour), MathF.Round(ImGui.GetFontSize() * scale));
            return;
        }
        using var big = keepFont ? null : ButtonScale.PushIcons(scale);
        Ink(draw, centre, icon, colour, true);
    }

    /// <summary>for the self test</summary>
    public static float WorstIconOffset { get; set; }

    /// <summary>for the self test</summary>
    public static float WorstIconScale { get; set; } = 1;

    /// <summary>centred on what you see of it</summary>
    public static void GlyphAt(ImDrawListPtr draw, Vector2 centre, FontAwesomeIcon icon, Vector4 colour, bool inkX = true)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        Ink(draw, centre, icon, colour, inkX);
    }

    /// <summary>
    /// icons have uneven room around them, so centre the drawn part on whole pixels. without inkX only the
    /// height
    /// </summary>
    private static void Ink(ImDrawListPtr draw, Vector2 centre, FontAwesomeIcon icon, Vector4 colour, bool inkX)
    {
        if (Glyph.Own(icon))
        {
            Glyph.Draw(draw, centre, icon, Theme.U32(colour), ImGui.GetFontSize());
            return;
        }
        var (at, _) = Place(centre, icon, inkX);
        draw.AddText(at, Theme.U32(colour), icon.ToIconString());
    }

    /// <summary>where to put the glyph, and where its middle really ends up</summary>
    private static unsafe (Vector2 At, Vector2 InkCentre) Place(Vector2 centre, FontAwesomeIcon icon, bool inkX)
    {
        if (Glyph.Own(icon)) return (centre, new Vector2(MathF.Round(centre.X), MathF.Round(centre.Y)));
        var text = icon.ToIconString();
        var size = ImGui.CalcTextSize(text);
        var at = centre - size / 2;
        var font = ImGui.GetFont();
        var glyph = font.FindGlyph(text[0]);
        if (glyph == null) return (at, centre);
        var scale = ImGui.GetFontSize() / font.FontSize;
        if (MathF.Abs(scale - 1) > MathF.Abs(WorstIconScale - 1)) WorstIconScale = scale;
        var ink = new Vector2((glyph->X0 + glyph->X1) / 2, (glyph->Y0 + glyph->Y1) / 2) * scale;
        at = new Vector2(MathF.Round(inkX ? centre.X - ink.X : at.X), MathF.Round(centre.Y - ink.Y));
        var off = at + ink - centre;
        var worst = MathF.Max(inkX ? MathF.Abs(off.X) : 0, MathF.Abs(off.Y));
        if (worst > WorstIconOffset) WorstIconOffset = worst;
        return (at, at + ink);
    }

    /// <summary>for drawing a round button around the icon's real middle</summary>
    public static Vector2 GlyphInkCentre(Vector2 centre, FontAwesomeIcon icon)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        return Place(centre, icon, true).InkCentre;
    }

    /// <summary>about one per 1.5 px, fewer showed flat sides</summary>
    public static int CircleSegments(float r) => Math.Clamp((int)MathF.Ceiling(MathF.Tau * r / 1.5f), 32, 256);

    /// <summary>centre on a whole pixel for an even t, half a pixel for an odd one</summary>
    public static void PowerSymbol(ImDrawListPtr draw, Vector2 centre, float r, float t, Vector4 colour)
    {
        Glyph.Power(draw, centre, r, t, Theme.U32(colour));
    }

    /// <summary>the symbol's outer box</summary>
    public static (Vector2 Min, Vector2 Max) PowerSymbolInk(Vector2 centre, float r, float t)
    {
        var e = r + t / 2;
        return (centre - new Vector2(e, e), centre + new Vector2(e, e));
    }

    /// <summary>on the current line, in the middle of a control row</summary>
    public static void IconText(FontAwesomeIcon icon, float width, bool dim = false, Vector4? colour = null)
    {
        var p = ImGui.GetCursorScreenPos();
        GlyphAt(ImGui.GetWindowDrawList(), p + new Vector2(width / 2, H / 2), icon, colour ?? (dim ? T.TextDim : T.Text));
        ImGui.Dummy(new Vector2(width, H));
    }

    /// <summary>in the middle of a control row</summary>
    public static void RowText(string text, bool dim = false, Vector4? colour = null)
    {
        var p = ImGui.GetCursorScreenPos();
        var size = ImGui.CalcTextSize(text);
        var c = colour ?? (dim ? T.TextDim : T.Text);
        ImGui.GetWindowDrawList().AddText(new Vector2(p.X, p.Y + (H - size.Y) / 2), Theme.U32(c), text);
        ImGui.Dummy(new Vector2(size.X, H));
        Fit.Drawn(text);
    }

    public static void Heading(string text, Accent? accent = null)
    {
        var colour = accent is { } a ? T.Heading(a) : T.ColouredHeadings ? T.Settings.Colour : T.Text;
        if (text != text.ToUpperInvariant()) { RowText(text, colour: colour); return; }
        // upper case, so centre the letters and not the line
        var p = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddText(new Vector2(p.X, p.Y + InkMiddle(text, H)), Theme.U32(colour), text);
        ImGui.Dummy(new Vector2(ImGui.CalcTextSize(text).X, H));
        Fit.Drawn(text);
    }

    /// <summary>
    /// offset that puts the letters in the middle. the line has room for g and y below, which made upper
    /// case look low
    /// </summary>
    public static unsafe float InkMiddle(string text, float height)
    {
        var font = ImGui.GetFont();
        float top = float.MaxValue, bottom = float.MinValue;
        var scale = ImGui.GetFontSize() / font.FontSize;
        foreach (var ch in text)
        {
            if (ch == ' ') continue;
            var g = font.FindGlyph(ch);
            if (g == null) continue;
            top = MathF.Min(top, g->Y0 * scale);
            bottom = MathF.Max(bottom, g->Y1 * scale);
        }
        if (top > bottom) return (height - ImGui.GetTextLineHeight()) / 2;
        return MathF.Round((height - (bottom - top)) / 2 - top);
    }

    public static float HeadingWidth(string text) => ImGui.CalcTextSize(text).X;

    public const float ListEdge = 0;

    /// <summary>from the row's left edge to its text</summary>
    public static float ListPad => T.Cards ? 8 * S : 0;

    /// <summary>width 0 is the whole row</summary>
    public static bool ListEntry(string name, bool picked, float width = 0)
    {
        var pushed = T.PushEntry();
        bool clicked;
        if (ListPad <= 0) clicked = ImGui.Selectable(name, picked, ImGuiSelectableFlags.None, new Vector2(width, 0));
        else
        {
            clicked = ImGui.Selectable("##" + name, picked, ImGuiSelectableFlags.None, new Vector2(width, ImGui.GetTextLineHeight()));
            var min = ImGui.GetItemRectMin();
            ImGui.GetWindowDrawList().AddText(new Vector2(min.X + ListPad, min.Y), Theme.U32(T.Text), name);
        }
        Theme.PopWindow(pushed);
        if (Fit.Measuring && T.Cards)
        {
            var wash = ImGui.GetItemRectMin().X - ImGui.GetStyle().ItemSpacing.X / 2;
            Fit.CheckWidth("list row text clear of the picked mark: " + name, ListEdge * S + 6 * S, ImGui.GetItemRectMin().X + ListPad - wash);
            Fit.CheckWidth("list row: " + name, ListPad + Fit.Width(name), ImGui.GetItemRectMax().X - ImGui.GetItemRectMin().X);
        }
        return clicked;
    }

    public static void Rule(float width)
    {
        var p = ImGui.GetCursorScreenPos();
        var y = p.Y + Gap;
        Gui.HairLine(ImGui.GetWindowDrawList(), new Vector2(p.X, y), new Vector2(p.X + width, y), Theme.U32(T.Separator));
        ImGui.Dummy(new Vector2(width, Gap * 2));
    }

    /// <summary>coral to amber in slappy's look, else the theme's colour</summary>
    public static void AccentLine(Vector2 from, Vector2 to)
    {
        var draw = ImGui.GetWindowDrawList();
        if (T.GradientLine)
            draw.AddRectFilledMultiColor(from, to, Theme.U32(T.LineFrom), Theme.U32(T.LineTo), Theme.U32(T.LineTo), Theme.U32(T.LineFrom));
        else draw.AddRectFilled(from, to, Theme.U32(T.LineFrom), 2 * S);
    }

    public static bool MainSwitch(string id, string label, ref bool on, float width, string? tip, Accent? accent = null)
    {
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, ImGui.GetFrameHeight() + 8 * S);
        // the box is its own control, so one click doesn't count twice
        var clicked = ImGui.InvisibleButton(id, new Vector2(width - Pad - BoxSide - 2 * S, size.Y));
        var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        var disabled = ImGui.GetStyle().Alpha < 1;
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(p, p + size, Theme.U32(T.Washed(T.Well, hovered && !disabled ? 0.12f : 0.07f)), ImGui.GetStyle().FrameRounding);
        var y = p.Y + (size.Y - ImGui.GetTextLineHeight()) / 2;
        draw.AddText(new Vector2(p.X + Pad, y), Theme.U32(T.Text), label);
        Fit.Inside("main switch", label, width - Pad * 3 - BoxSide);
        ImGui.SetCursorScreenPos(new Vector2(p.X + width - Pad - BoxSide, p.Y + (size.Y - BoxSide) / 2));
        var boxed = on;
        var box = Check(id + "box", ref boxed, accent);
        if (!string.IsNullOrEmpty(tip) && (hovered || ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)))
        {
            using var t = ImRaii.Tooltip();
            ImGui.PushTextWrapPos(320 * S);
            ImGui.TextUnformatted(tip);
            ImGui.PopTextWrapPos();
        }
        ImGui.SetCursorScreenPos(new Vector2(p.X, p.Y + size.Y));
        ImGui.Dummy(new Vector2(width, 0));
        if (clicked || box) { on = !on; return true; }
        return false;
    }

    public static bool Check(string label, ref bool on, Accent? accent = null)
    {
        Count(Kind.Check);
        if (!T.Cards)
        {
            var c = ImGui.Checkbox(label, ref on);
            Fit.Drawn("checkbox " + label);
            return c;
        }
        var hash = label.IndexOf("##", StringComparison.Ordinal);
        var text = hash >= 0 ? label[..hash] : label;
        var side = BoxSide;
        var ts = text.Length > 0 ? ImGui.CalcTextSize(text) : Vector2.Zero;
        var inner = ImGui.GetStyle().ItemInnerSpacing.X;
        var height = MathF.Max(ImGui.GetFrameHeight(), side);
        var greyed = Greyed;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(label, new Vector2(side + (ts.X > 0 ? inner + ts.X : 0), height));
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        if (clicked) on = !on;
        var draw = ImGui.GetWindowDrawList();
        var box = new Vector2(p.X, p.Y + MathF.Round((height - side) / 2));
        var end = box + new Vector2(side, side);
        var rounding = 4 * S;
        // these are final, don't fade them again
        uint C(Vector4 c) => greyed ? Theme.Exact(c) : Theme.U32(c);
        if (on)
        {
            var fill = greyed ? T.BoxOnOff : held ? Theme.Held(T.BoxOn) : hovered ? Bright(T.BoxOn) : T.BoxOn;
            draw.AddRectFilled(box, end, C(fill), rounding);
            var tick = C(T.Tick);
            var a1 = box + new Vector2(side * 0.24f, side * 0.52f);
            var a2 = box + new Vector2(side * 0.42f, side * 0.70f);
            var a3 = box + new Vector2(side * 0.77f, side * 0.31f);
            // one line with a corner, two would overlap where they meet
            draw.PathLineTo(a1);
            draw.PathLineTo(a2);
            draw.PathLineTo(a3);
            draw.PathStroke(tick, ImDrawFlags.None, Stroke(2 * S));
        }
        else
        {
            draw.AddRectFilled(box, end, C(greyed ? T.Well : held ? T.WellHeld : hovered ? T.WellHover : T.Well), rounding);
            draw.AddRect(box, end, C(greyed ? T.BoxEdgeOff : hovered ? T.BoxEdgeHover : T.BoxEdge), rounding, ImDrawFlags.None, 1 * S);
        }
        if (ts.X > 0) draw.AddText(new Vector2(box.X + side + inner, p.Y + (height - ts.Y) / 2), C(greyed ? T.TextOff : T.Text), text);
        Fit.Drawn("checkbox " + text);
        return clicked;
    }

    private static Vector4 Bright(Vector4 c) => new(MathF.Min(c.X * 1.05f, 1), MathF.Min(c.Y * 1.05f, 1), MathF.Min(c.Z * 1.05f, 1), c.W);

    public static float KnobSize => 12 * S;

    /// <summary>between the track and the value</summary>
    public static float ReadoutGap => 8 * S;

    /// <summary>with less the slider goes under its label</summary>
    public static float MinTravel => 72 * S;

    private static readonly System.Collections.Generic.Dictionary<uint, float> readouts = new();
    private static readonly System.Collections.Generic.HashSet<uint> typing = new();

    /// <summary>the widest end</summary>
    public static float ReadoutWidth(string format, float min, float max) =>
        MathF.Max(Fit.Width(SettingsDrawer.Show(format, min)), Fit.Width(SettingsDrawer.Show(format, max)));

    /// <summary>room for the track and the value at both ends</summary>
    public static float SliderNeed(string format, float min, float max) => T.Cards
        ? MinTravel + ReadoutGap + ReadoutWidth(format, min, max)
        : ReadoutWidth(format, min, max) + FramePadX * 2;

    public static void CheckSlider(string what, string format, float min, float max, float width) =>
        Fit.CheckWidth("slider " + what + ": travel + value " + SettingsDrawer.Show(format, max), SliderNeed(format, min, max), width);

    /// <summary>
    /// slappy's look: thin track, round knob, the value next to it. ctrl+click to type, right click and the
    /// wheel work on the whole row
    /// </summary>
    public static bool Slider(string id, ref float value, float min, float max, string format, float width, Accent? accent = null,
        ImGuiSliderFlags flags = ImGuiSliderFlags.None)
    {
        Count(Kind.Slider);
        if (!T.Cards)
        {
            Fit.Inside("slider value", SettingsDrawer.Show(format, value), width - FramePadX * 2);
            ImGui.SetNextItemWidth(width);
            return ImGui.SliderFloat(id, ref value, min, max, format, flags);
        }
        var s = ThinBegin(id, width, format, min, max, value);
        var changed = ImGui.SliderFloat(id, ref value, min, max, format, flags);
        ThinEnd(s, SettingsDrawer.Show(format, value), Fraction(value, min, max), min < 0 && max > 0 ? Fraction(0, min, max) : -1, 0);
        return changed;
    }

    private readonly record struct Thin(Vector2 P, float Width, float Travel, float H, bool Typing, uint Id, bool Greyed, (int, int) Push);

    private static Thin ThinBegin(string id, float width, string format, float min, float max, float value)
    {
        var uid = ImGui.GetID(id);
        // the widest value seen, so the track doesn't shrink while you drag
        var ro = MathF.Max(ReadoutWidth(format, min, max), Fit.Width(SettingsDrawer.Show(format, value)));
        if (readouts.TryGetValue(uid, out var kept)) ro = MathF.Max(ro, kept);
        readouts[uid] = ro;
        var travel = MathF.Max(width - ro - ReadoutGap, KnobSize + 4 * S);
        Fit.CheckWidth("slider travel beside its value " + SettingsDrawer.Show(format, max), MinTravel, width - ro - ReadoutGap);
        var greyed = Greyed;
        ImGui.BeginGroup();
        var p = ImGui.GetCursorScreenPos();
        var isTyping = typing.Contains(uid);
        var push = T.PushSliderInner(isTyping);
        ImGui.SetNextItemWidth(travel);
        return new Thin(p, width, travel, ImGui.GetFrameHeight(), isTyping, uid, greyed, push);
    }

    private static void ThinEnd(in Thin s, string text, float t, float zero, int steps)
    {
        Theme.PopPanel(s.Push);
        var active = ImGui.IsItemActive();
        var hovered = ImGui.IsItemHovered();
        if (active && ImGui.GetIO().WantTextInput) typing.Add(s.Id);
        else if (!active) typing.Remove(s.Id);
        var draw = ImGui.GetWindowDrawList();
        var greyed = s.Greyed;
        uint C(Vector4 c) => greyed ? Theme.Exact(c) : Theme.U32(c);
        var cy = s.P.Y + s.H / 2;
        // the same spot imgui puts its own grab
        var inner = s.Travel - 4 * S;
        var grab = MathF.Min(steps > 0 ? MathF.Max(inner / (steps + 1), KnobSize) : KnobSize, inner);
        var x0 = s.P.X;
        float X(float f) => x0 + 2 * S + grab / 2 + f * (inner - grab);
        var knobRight = 0f;
        if (!s.Typing)
        {
            draw.AddRectFilled(new Vector2(X(0), cy - 2 * S), new Vector2(X(1), cy + 2 * S), C(greyed ? T.TrackOff : T.Track), 2 * S);
            if (zero >= 0)
                draw.AddRectFilled(new Vector2(MathF.Round(X(zero)), cy - 5 * S), new Vector2(MathF.Round(X(zero)) + 1 * S, cy + 5 * S),
                    C(greyed ? T.TrackOff : T.ZeroMark));
            var c = new Vector2(X(t), cy);
            var r = (hovered || active ? 14 : 12) * S / 2;
            if (greyed) draw.AddCircleFilled(c, r, C(T.KnobOff), 20);
            else
            {
                if (active) draw.AddCircleFilled(c, 11 * S, C(T.Halo), 24);
                draw.AddCircleFilled(c, r + 1.5f * S, C(Surface), 20);
                draw.AddCircleFilled(c, r, C(T.Knob), 20);
            }
            knobRight = c.X + (active ? 11 * S : r + 1.5f * S) - x0;
        }
        var ts = ImGui.CalcTextSize(text);
        var tx = x0 + s.Width - ts.X;
        draw.AddText(new Vector2(tx, cy - ts.Y / 2), C(greyed ? T.TextOff : T.TileText), text);
        Fit.Inside("slider value", text, s.Width - s.Travel - ReadoutGap);
        if (!s.Typing) Fit.CheckWidth("slider knob clear of its value " + text, knobRight, tx - x0);
        ImGui.SameLine(0, 0);
        ImGui.Dummy(new Vector2(s.Width - s.Travel, s.H));
        ImGui.EndGroup();
    }

    private static float Fraction(float v, float min, float max) => max > min ? Math.Clamp((v - min) / (max - min), 0, 1) : 0;

    /// <summary>placeholder means nothing is picked, shown dimmer</summary>
    public static ImRaii.ComboDisposable Combo(string id, string preview, bool placeholder = false)
    {
        Count(Kind.Combo);
        Fit.Inside("dropdown", preview, ComboRoom(ImGui.CalcItemWidth()));
        if (!T.Cards)
        {
            var n0 = placeholder ? T.PushPlaceholder() : 0;
            var c0 = ImRaii.Combo(id, preview);
            Theme.PopWindow(n0);
            return c0;
        }
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.CalcItemWidth(), ImGui.GetFrameHeight());
        var greyed = Greyed;
        var hovered = !greyed && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(p, p + size);
        var field = T.PushField();
        var n = placeholder ? T.PushPlaceholder() : 0;
        var combo = ImRaii.Combo(id, preview, ImGuiComboFlags.NoArrowButton);
        Theme.PopWindow(n);
        Theme.PopPanel(field);
        if (hovered) draw.AddRect(p, p + size, Theme.U32(T.EdgeHover), size.Y / 2, ImDrawFlags.None, 1 * S);
        // where the arrow would be, so the text has the same room
        GlyphAt(draw, new Vector2(p.X + size.X - size.Y / 2 - FramePadX / 3, p.Y + size.Y / 2), FontAwesomeIcon.ChevronDown,
            greyed ? T.TextOff : T.TextDim);
        return combo;
    }

    /// <summary>for the preview text</summary>
    public static float ComboRoom(float width) => width - ImGui.GetFrameHeight() - FramePadX * 2;

    public static bool Input(string id, string hint, ref string text, int max, float width, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None)
    {
        ImGui.SetNextItemWidth(width);
        if (!T.Cards) return ImGui.InputTextWithHint(id, hint, ref text, max, flags);
        var field = T.PushField();
        ImGui.SetNextItemWidth(width);
        var result = ImGui.InputTextWithHint(id, hint, ref text, max, flags);
        Theme.PopPanel(field);
        FocusEdge();
        return result;
    }

    /// <summary>brighter edge while typing</summary>
    public static void FocusEdge()
    {
        if (!T.Cards || !ImGui.IsItemActive()) return;
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        ImGui.GetWindowDrawList().AddRect(min, max, Theme.U32(T.SearchFocus), (max.Y - min.Y) / 2, ImDrawFlags.None, 1 * S);
    }

    /// <summary>a two-way choice</summary>
    public static bool Segmented(string id, string first, string second, ref int pick, Accent? accent = null)
    {
        Count(Kind.Segmented);
        using var push = ImRaii.PushId(id);
        var changed = false;
        if (!T.Cards)
        {
            if (ImGui.RadioButton(first, ref pick, 0)) changed = true;
            ImGui.SameLine(0, Gap * 4);
            if (ImGui.RadioButton(second, ref pick, 1)) changed = true;
            return changed;
        }
        var greyed = Greyed;
        uint C(Vector4 c) => greyed ? Theme.Exact(c) : Theme.U32(c);
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var h = ImGui.GetFrameHeight();
        var widths = new[] { ImGui.CalcTextSize(first).X + SegPad * 2, ImGui.CalcTextSize(second).X + SegPad * 2 };
        var size = new Vector2(widths[0] + widths[1], h);
        draw.AddRectFilled(p, p + size, C(T.Well), h / 2);
        var x = p.X;
        for (var i = 0; i < 2; i++)
        {
            ImGui.SetCursorScreenPos(new Vector2(x, p.Y));
            if (ImGui.InvisibleButton($"##seg{i}", new Vector2(widths[i], h)) && pick != i) { pick = i; changed = true; }
            var hovered = ImGui.IsItemHovered();
            var from = new Vector2(x, p.Y);
            var to = from + new Vector2(widths[i], h);
            if (pick == i)
                draw.AddRectFilled(from + new Vector2(2 * S), to - new Vector2(2 * S), C(hovered ? T.Washed(T.Picked, 0.05f) : T.Picked), h / 2);
            else if (hovered)
                draw.AddRectFilled(from + new Vector2(2 * S), to - new Vector2(2 * S), C(T.WellHover), h / 2);
            var word = i == 0 ? first : second;
            var ws = ImGui.CalcTextSize(word);
            var colour = greyed ? T.TextOff : pick == i ? T.TileText : T.TextDim;
            draw.AddText(new Vector2(x + (widths[i] - ws.X) / 2, p.Y + (h - ws.Y) / 2), C(colour), word);
            x += widths[i];
        }
        draw.AddRect(p, p + size, C(T.Edge), h / 2, ImDrawFlags.None, 1 * S);
        ImGui.SetCursorScreenPos(p);
        ImGui.Dummy(size);
        Fit.Drawn("two-way choice " + first + " | " + second);
        return changed;
    }

    private static float SegPad => 12 * S;

    /// <summary>a choice of several, width split over them</summary>
    public static bool Choice(string id, string[] words, ref int pick, float width, string?[]? tips = null)
    {
        Count(Kind.Segmented);
        using var push = ImRaii.PushId(id);
        var changed = false;
        if (!T.Cards)
        {
            for (var i = 0; i < words.Length; i++)
            {
                if (i > 0) ImGui.SameLine(0, Gap * 2);
                if (ImGui.RadioButton(words[i], pick == i) && pick != i) { pick = i; changed = true; }
                Tip(tips?[i]);
            }
            return changed;
        }
        var greyed = Greyed;
        uint C(Vector4 c) => greyed ? Theme.Exact(c) : Theme.U32(c);
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var h = ImGui.GetFrameHeight();
        var texts = words.Select(w => ImGui.CalcTextSize(w).X).ToArray();
        var share = MathF.Max(ChoicePad * 2, (width - texts.Sum()) / words.Length);
        // whole pixels, the last one takes what's left
        var widths = texts.Select(t => MathF.Round(t + share)).ToArray();
        widths[^1] = MathF.Max(texts[^1] + ChoicePad * 2, width - widths[..^1].Sum());
        var size = new Vector2(widths.Sum(), h);
        draw.AddRectFilled(p, p + size, C(T.Well), h / 2);
        var x = p.X;
        for (var i = 0; i < words.Length; i++)
        {
            ImGui.SetCursorScreenPos(new Vector2(x, p.Y));
            if (ImGui.InvisibleButton($"##seg{i}", new Vector2(widths[i], h)) && pick != i) { pick = i; changed = true; }
            var hovered = ImGui.IsItemHovered();
            Tip(tips?[i]);
            var from = new Vector2(x, p.Y);
            var to = from + new Vector2(widths[i], h);
            if (pick == i)
                draw.AddRectFilled(from + new Vector2(2 * S), to - new Vector2(2 * S), C(hovered ? T.Washed(T.Picked, 0.05f) : T.Picked), h / 2);
            else if (hovered)
                draw.AddRectFilled(from + new Vector2(2 * S), to - new Vector2(2 * S), C(T.WellHover), h / 2);
            var colour = greyed ? T.TextOff : pick == i ? T.TileText : T.TextDim;
            draw.AddText(new Vector2(MathF.Round(x + (widths[i] - texts[i]) / 2), p.Y + (h - ImGui.GetTextLineHeight()) / 2), C(colour), words[i]);
            Fit.Inside("choice", words[i], widths[i] - ChoicePad * 2);
            x += widths[i];
        }
        draw.AddRect(p, p + size, C(T.Edge), h / 2, ImDrawFlags.None, 1 * S);
        ImGui.SetCursorScreenPos(p);
        ImGui.Dummy(size);
        Fit.Drawn("choice " + string.Join(" | ", words));
        return changed;
    }

    private static float ChoicePad => 6 * S;

    public static float ChoiceNeed(string[] words) => T.Cards
        ? words.Sum(Fit.Width) + words.Length * ChoicePad * 2
        : words.Sum(w => BoxWidth + Fit.Width(w)) + Gap * 2 * (words.Length - 1);

    public static float SegmentedWidth(string first, string second) => T.Cards
        ? Fit.Width(first) + Fit.Width(second) + SegPad * 4
        : BoxWidth * 2 + Fit.Width(first) + Fit.Width(second) + Gap * 4;

    public static bool Search(string id, string hint, ref string text, float width)
    {
        Count(Kind.Search);
        ImGui.SetNextItemWidth(width);
        if (!T.Cards) return ImGui.InputTextWithHint(id, hint, ref text, 64);
        var n = T.PushSearch(SearchPadLeft);
        ImGui.SetNextItemWidth(width);
        var changed = ImGui.InputTextWithHint(id, hint, ref text, 64);
        Theme.PopPanel(n);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var draw = ImGui.GetWindowDrawList();
        FocusEdge();
        var icon = IconSize(FontAwesomeIcon.Search);
        GlyphAt(draw, new Vector2(min.X + 12 * S + icon.X / 2, (min.Y + max.Y) / 2), FontAwesomeIcon.Search, T.TextDim);
        return changed;
    }

    private static float SearchPadLeft => 12 * S + IconSize(FontAwesomeIcon.Search).X + 6 * S;

    /// <summary>for the hint</summary>
    public static float SearchRoom(float width) => T.Cards ? width - SearchPadLeft - 12 * S : width - ImGui.GetStyle().FramePadding.X * 2;

    /// <summary>between a card's edge and its content. 0 in the dalamud theme</summary>
    public static float CardPad => (MathF.Min(T.CardPadUnits, 8)) * S;

    /// <summary>moves the content in, so cards can reach past it. indent(0) would still indent</summary>
    public static void PadIn()
    {
        if (CardPad > 0) ImGui.Indent(CardPad);
    }

    public static void PadOut()
    {
        if (CardPad > 0) ImGui.Unindent(CardPad);
    }

    public static float CardGap => 6 * S;

    private static Vector2 cardTop;
    private static float cardWidth;
    private static Accent cardAccent;
    private static bool cardOpen;
    private static (int, int) cardPush;

    public static float CardPadY => 8 * S;

    /// <summary>
    /// everything until <see cref="EndCard"/> sits on a panel that reaches past width on both sides, so the
    /// content keeps its room. does nothing in the dalamud theme
    /// </summary>
    public static void BeginCard(Accent accent, float width, bool padTop = true, float roundingUnits = 0)
    {
        cardWidth = width;
        cardRounding = (roundingUnits > 0 ? roundingUnits : T.CardRoundingUnits) * S;
        if (!T.Cards || cardOpen) return;
        var draw = ImGui.GetWindowDrawList();
        draw.ChannelsSplit(2);
        draw.ChannelsSetCurrent(1);
        cardOpen = true;
        cardAccent = accent;
        cardTop = ImGui.GetCursorScreenPos() - new Vector2(CardPad, 0);
        Count(Kind.Card);
        // popped in EndCard
        cardPush = T.PushCard(accent);
        if (padTop) ImGui.Dummy(new Vector2(1, MathF.Max(0, CardPadY - ImGui.GetStyle().ItemSpacing.Y)));
    }

    private static float cardRounding;

    public static bool InCard => cardOpen;

    /// <summary>a line instead in the dalamud theme. last leaves out the gap below</summary>
    public static void EndCard(bool rule = true, bool last = false)
    {
        if (!cardOpen)
        {
            if (!T.Cards && rule) Rule(cardWidth);
            return;
        }
        cardOpen = false;
        var draw = ImGui.GetWindowDrawList();
        var bottom = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y + CardPadY;
        Theme.PopCard(cardPush);
        cardPush = default;
        draw.ChannelsSetCurrent(0);
        var rounding = cardRounding;
        var right = cardTop.X + cardWidth + CardPad * 2;
        draw.AddRectFilled(cardTop, new Vector2(right, bottom), Theme.U32(T.CardBg), rounding);
        draw.AddRectFilled(cardTop, new Vector2(cardTop.X + 3 * S, bottom), Theme.U32(cardAccent.Colour), rounding, ImDrawFlags.RoundCornersLeft);
        draw.ChannelsMerge();
        var gap = last ? 0 : CardGap;
        ImGui.SetCursorScreenPos(new Vector2(cardTop.X + CardPad, bottom + gap));
        ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorScreenPos(new Vector2(cardTop.X + CardPad, bottom + gap));
    }
}
