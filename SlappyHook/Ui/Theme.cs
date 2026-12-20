using Dalamud.Interface.Utility.Raii;
using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;

namespace SlappyHook.Ui;

/// <summary>saved in the config, so only add at the end</summary>
public enum ThemeChoice { Default, Dalamud, CatppuccinMocha }

/// <summary>Lit is the fill when it's on</summary>
public readonly record struct Accent(Vector4 Colour, Vector4 Lit);

/// <summary>
/// every colour the windows use. <see cref="SlappyTheme"/> has slappy's colours and shapes, taken from its
/// SettingsWindow.cs (GPL-3.0). <see cref="DalamudTheme"/> is the plain dalamud look. no other file names a
/// colour, scripts/check-colours.sh checks that
/// </summary>
public abstract class Theme
{
    public static readonly Theme SlappyLook = new SlappyTheme();
    public static readonly Theme DalamudLook = new DalamudTheme();
    public static readonly Theme MochaLook = new MochaTheme();

    /// <summary>set every frame</summary>
    public static ThemeChoice Choice { get; set; }

    public static Theme Current => Choice switch
    {
        ThemeChoice.Dalamud => DalamudLook,
        ThemeChoice.CatppuccinMocha => MochaLook,
        _ => SlappyLook,
    };

    public abstract string Name { get; }

    protected static Vector4 Style(ImGuiCol c) => ImGui.GetStyle().Colors[(int)c];

    public static uint U32(Vector4 c) => ImGui.GetColorU32(c);

    protected static Vector4 Hex(uint rgb) => new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

    /// <summary>
    /// one colour per body part for the list and the sliders. tools have none. white text stays readable on
    /// each fill (5:1 or more)
    /// </summary>
    public static (Vector4 Accent, Vector4 Fill)? SectionColours(string id) => Choice == ThemeChoice.CatppuccinMocha ? MochaTheme.Section(id) : id switch
    {
        "pussy" or "penis" or "knot" or "licking" => (Hex(0xE05A9C), Hex(0x8C2F5F)),
        "anus" => (Hex(0xA78BFA), Hex(0x5B3FA8)),
        "titjob" or "jiggle" => (Hex(0xA3D45A), Hex(0x4F7A1E)),
        "blowjob" or "faces" => (Hex(0x5BB5F0), Hex(0x1F6A99)),
        "hands" or "dangle" => (Hex(0xD8B98A), Hex(0x7A5A2E)),
        "climax" or "cum" or "liquids" => (Hex(0xE4DCC4), Hex(0x6B6658)),
        "bulge" => (Hex(0x9AA7B8), Hex(0x44566B)),
        _ => null,
    };

    /// <summary>exactly this colour, not faded again when greyed</summary>
    public static uint Exact(Vector4 c) => ImGui.ColorConvertFloat4ToU32(c);

    /// <summary>the tutorials' colour. nothing else uses it, so their box stands out in every theme</summary>
    public static Accent Guide => Current.GuideAccent;
    protected virtual Accent GuideAccent => new(Hex(0xC9D7F2), Hex(0x3F5A8A));

    /// <summary>a bit lighter than the windows around it</summary>
    public Vector4 GuideBg => Opaque(Over(new Vector4(0.79f, 0.84f, 0.95f, 0.08f), Opaque(Ground)));

    /// <summary>over slappy's windows during a tutorial, only for looks</summary>
    public static Vector4 GuideDim => new(0, 0, 0, 0.70f);

    /// <summary>pop with <see cref="PopGuideBox"/></summary>
    public void PushGuideBox()
    {
        ImGui.PushStyleColor(ImGuiCol.WindowBg, GuideBg);
        ImGui.PushStyleColor(ImGuiCol.Border, Faded(Guide.Colour, 0.55f));
    }

    public static void PopGuideBox() => ImGui.PopStyleColor(2);

    public static Vector4 GuideShadow => new(0, 0, 0, 1);

    public static Vector4 Hover(Vector4 c) => new(MathF.Min(c.X * 1.15f, 1), MathF.Min(c.Y * 1.15f, 1), MathF.Min(c.Z * 1.15f, 1), c.W);
    public static Vector4 Held(Vector4 c) => new(c.X * 0.85f, c.Y * 0.85f, c.Z * 0.85f, c.W);
    public static Vector4 Faded(Vector4 c, float alpha) => c with { W = c.W * alpha };

    public virtual Vector4 Text => Style(ImGuiCol.Text);
    public virtual Vector4 TextDim => Style(ImGuiCol.TextDisabled);
    /// <summary>on a tile or letter</summary>
    public virtual Vector4 TileText => Text;
    /// <summary>on a filled button</summary>
    public virtual Vector4 OnFill => Text;
    /// <summary>greyed words and icons</summary>
    public virtual Vector4 TextOff => TextDim;
    public virtual Vector4 Separator => Style(ImGuiCol.Separator);
    public Vector4 Border => Style(ImGuiCol.Border);
    /// <summary>the corner you drag the main window by</summary>
    public Vector4 Grip(bool hovered, bool held) => Style(held ? ImGuiCol.ResizeGripActive : hovered ? ImGuiCol.ResizeGripHovered : ImGuiCol.ResizeGrip);

    public Vector4 ButtonBg => Style(ImGuiCol.Button);
    public Vector4 ButtonHover => Style(ImGuiCol.ButtonHovered);
    public Vector4 ButtonHeld => Style(ImGuiCol.ButtonActive);
    /// <summary>lit, with no accent of its own</summary>
    public virtual Vector4 ButtonLit => Style(ImGuiCol.ButtonActive);
    /// <summary>so "on" never shows by colour alone</summary>
    public virtual Vector4 LitRing => Style(ImGuiCol.CheckMark);
    /// <summary>around the picked colour ball, the ball's own colour says nothing</summary>
    public virtual Vector4 PickRing => LitRing;
    /// <summary>the theme's own, also inside a card</summary>
    public Vector4 CardBg => BaseFrameBg;
    public Vector4 DropTarget => Style(ImGuiCol.DragDropTarget);
    public virtual Vector4 PlaceEmpty => Style(ImGuiCol.FrameBg);
    public virtual Vector4 Tab => Style(ImGuiCol.TabActive);
    public virtual Vector4 TabHover => Style(ImGuiCol.TabHovered);
    public virtual Vector4 SectionBar => Style(ImGuiCol.Header);
    public virtual Vector4 SectionBarHover => Style(ImGuiCol.HeaderHovered);
    public virtual Vector4 SectionBarHeld => Style(ImGuiCol.HeaderActive);
    /// <summary>the same open or closed</summary>
    public virtual Vector4 SectionRow => SectionBar;
    public virtual Vector4 SectionRowHover => SectionBarHover;
    /// <summary>the in-use dot</summary>
    public virtual Vector4 Marker => Style(ImGuiCol.CheckMark);
    public virtual Vector4 NewMark => Marker;

    public abstract Vector4 Danger { get; }
    /// <summary>null: only text and edge in <see cref="Danger"/></summary>
    public abstract Vector4? DangerFill { get; }
    public abstract Vector4 Good { get; }
    public abstract Vector4 Wait { get; }
    public abstract Vector4 Bad { get; }
    public abstract Vector4 PowerOn { get; }
    /// <summary>null: a normal lit button</summary>
    public abstract Vector4? PowerFill { get; }
    /// <summary>red means off</summary>
    public abstract Vector4 PowerOff { get; }
    /// <summary>null: normal buttons</summary>
    public abstract Vector4? DiscordFill { get; }
    public abstract Vector4? KoFiFill { get; }

    public abstract Accent Now { get; }
    public abstract Accent Together { get; }
    public abstract Accent Fun { get; }
    public abstract Accent Dps { get; }
    public abstract Accent Settings { get; }
    /// <summary>amber for give, pink for receive</summary>
    public abstract Accent Give { get; }
    public abstract Accent Receive { get; }
    public abstract Accent Heart { get; }
    public abstract Accent Sync { get; }
    /// <summary>the theme's own, also inside a card</summary>
    public Vector4 TileBg => BaseButton;
    public Vector4 TileHover => BaseButtonHover;
    /// <summary>connected, on its way, can't connect, off</summary>
    public Vector4 SyncDot(Slappy.SyncState s) => s switch
    {
        Slappy.SyncState.Connected => Good,
        Slappy.SyncState.Connecting or Slappy.SyncState.SigningIn => Wait,
        Slappy.SyncState.CantConnect => Bad,
        _ => TextDim,
    };
    /// <summary>for "any colour" and "no dye"</summary>
    public Vector4[] AnySlices { get; } = { new(0.92f, 0.22f, 0.22f, 1), new(0.25f, 0.78f, 0.3f, 1), new(0.25f, 0.45f, 0.95f, 1) };
    public Vector4 NoDye => new(HandleBrown, 1);
    /// <summary>no dye, then the sample colours</summary>
    public static readonly Vector3 HandleBrown = new(0.36f, 0.22f, 0.13f);
    public static readonly Vector3 SampleSteel = new(0.6f);
    public static readonly Vector3 SampleGold = new(0.9f, 0.5f, 0.1f);
    public static readonly Vector3 SampleBlack = new(0.1f);
    public static Vector4 Dye(Vector3 c) => new(c, 1);

    // the main window has a colour per card like slappy. every other window has one, for small marks only. the rest
    // stays neutral

    /// <summary>no colour of its own</summary>
    public abstract Accent Neutral { get; }

    /// <summary>amber, pink is only for receiving and the heart</summary>
    public Accent DpsWindow => Dps;

    public Accent SettingsTab => Settings;

    /// <summary>rounded cards with a coloured edge, else lines between them</summary>
    public abstract bool Cards { get; }
    /// <summary>0 without cards</summary>
    public abstract float CardPadUnits { get; }
    public abstract float CardRoundingUnits { get; }
    /// <summary>coloured, never bigger</summary>
    public abstract bool ColouredHeadings { get; }
    public abstract bool Tiles { get; }
    /// <summary>round icon buttons</summary>
    public abstract bool Round { get; }
    /// <summary>coral to amber, else the tab colour</summary>
    public abstract bool GradientLine { get; }
    public abstract Vector4 LineFrom { get; }
    public abstract Vector4 LineTo { get; }

    public float Rounding(Vector2 size) => Round ? MathF.Min(size.X, size.Y) / 2 : ImGui.GetStyle().FrameRounding;

    public Vector4 Heading(Accent a) => ColouredHeadings && a != Neutral ? a.Colour : Text;

    /// <summary>null: the normal text colour</summary>
    public Vector4? Tint(Accent a) => ColouredHeadings && a != Neutral ? a.Colour : null;

    /// <summary>the accent, or the theme's lit colour</summary>
    public Vector4 LitFill(Accent? a) => a is { } x && ColouredHeadings ? x.Lit : ButtonLit;

    /// <summary>this colour, as see-through as the other one</summary>
    /// <summary>slappy's own cage dots (Cages.cs:208)</summary>
    public const uint CageHole = 0xFFB469FF, CageDrip = 0xFFFFC040;

    /// <summary>text greyed, for a row that's switched off but still clickable</summary>
    public static IDisposable Dimmed(bool dim) => ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled), dim);

    public static uint SameAlpha(Vector4 colour, uint like) => (U32(colour) & 0x00FFFFFF) | (like & 0xFF000000);

    /// <summary>a bit darker and never see-through, so overlaps don't show</summary>
    public static uint Dimmer(uint colour)
    {
        var c = ImGui.ColorConvertU32ToFloat4(colour);
        return ImGui.ColorConvertFloat4ToU32(new Vector4(c.X * 0.65f, c.Y * 0.65f, c.Z * 0.65f, c.W));
    }

    public Vector4 SwitchedOn => ColouredHeadings ? Give.Colour : Good;

    public static Vector4[] ConsentFills => Current.Consent;
    /// <summary>allow, ask and deny. they take <see cref="OnFill"/> icons</summary>
    protected virtual Vector4[] Consent { get; } = { new(0.18f, 0.6f, 0.28f, 1), new(0.76f, 0.56f, 0.06f, 1), new(0.78f, 0.16f, 0.18f, 1) };

    /// <summary>ticks, knobs and outlines are grey, else they carry the theme's colour</summary>
    public virtual bool NeutralControls => true;

    /// <summary>looks like a real magnet in both themes</summary>
    public static readonly Vector4 MagnetRed = new(0.90f, 0.22f, 0.20f, 1), MagnetTip = new(0.96f, 0.96f, 0.96f, 1);

    public Vector4 IconOn(Accent? a, bool lit) => lit && ColouredHeadings ? OnFill : a is { } x && ColouredHeadings ? x.Colour : TileText;

    // window, card, control: each a step away from the one behind it. inside a card every frame gets its own
    // background and a thin edge, in many themes the colours alone are too close

    private static int depth;
    private static Vector4 baseFrameBg, baseButton, baseButtonHover;

    /// <summary>the theme's own colours, read before we push anything</summary>
    protected static void Capture()
    {
        if (depth++ > 0) return;
        baseFrameBg = Style(ImGuiCol.FrameBg);
        baseButton = Style(ImGuiCol.Button);
        baseButtonHover = Style(ImGuiCol.ButtonHovered);
    }

    protected static void Release() => depth = Math.Max(0, depth - 1);

    /// <summary>the theme's own, whatever is pushed</summary>
    protected static Vector4 BaseFrameBg => depth > 0 ? baseFrameBg : Style(ImGuiCol.FrameBg);
    protected static Vector4 BaseButton => depth > 0 ? baseButton : Style(ImGuiCol.Button);
    protected static Vector4 BaseButtonHover => depth > 0 ? baseButtonHover : Style(ImGuiCol.ButtonHovered);

    /// <summary>behind a control</summary>
    public virtual Vector4 Well => BaseFrameBg;
    public virtual Vector4 WellHover => Style(ImGuiCol.FrameBgHovered);
    public virtual Vector4 WellHeld => Style(ImGuiCol.FrameBgActive);
    /// <summary>a thin line around a field</summary>
    public virtual Vector4 Edge => Border;
    public virtual Vector4 EdgeHover => Border;
    /// <summary>a light wash over what's below</summary>
    public virtual Vector4 Washed(Vector4 under, float amount) => under;

    // a checkbox's edge: normal, hovered, greyed
    public virtual Vector4 BoxEdge => Border;
    public virtual Vector4 BoxEdgeHover => Border;
    public virtual Vector4 BoxEdgeOff => Border;
    /// <summary>ticked, greyed, and the tick</summary>
    public virtual Vector4 BoxOn => Style(ImGuiCol.CheckMark);
    public virtual Vector4 BoxOnOff => Style(ImGuiCol.CheckMark);
    public virtual Vector4 Tick => Ground;
    /// <summary>a slider's parts</summary>
    public virtual Vector4 Track => Style(ImGuiCol.FrameBg);
    public virtual Vector4 TrackOff => Style(ImGuiCol.FrameBg);
    public virtual Vector4 ZeroMark => Style(ImGuiCol.Separator);
    public virtual Vector4 Knob => Style(ImGuiCol.SliderGrab);
    public virtual Vector4 KnobOff => Style(ImGuiCol.SliderGrab);
    public virtual Vector4 Halo => Style(ImGuiCol.SliderGrab);
    /// <summary>the picked half of a choice</summary>
    public virtual Vector4 Picked => Style(ImGuiCol.ButtonActive);
    /// <summary>the edge while typing</summary>
    public virtual Vector4 SearchFocus => Border;

    /// <summary>as WCAG defines it</summary>
    public static float Luminance(Vector4 c)
    {
        static float L(float v) => v <= 0.03928f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        return 0.2126f * L(c.X) + 0.7152f * L(c.Y) + 0.0722f * L(c.Z);
    }

    /// <summary>as WCAG defines it</summary>
    public static float Contrast(Vector4 a, Vector4 b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (MathF.Max(x, y) + 0.05f) / (MathF.Min(x, y) + 0.05f);
    }

    public static Vector4 Over(Vector4 top, Vector4 under) =>
        new(top.X * top.W + under.X * (1 - top.W), top.Y * top.W + under.Y * (1 - top.W), top.Z * top.W + under.Z * (1 - top.W), 1);

    public static Vector4 Opaque(Vector4 c) => Over(c, new Vector4(0, 0, 0, 1));

    /// <summary>the window's background</summary>
    public Vector4 Ground => Style(ImGuiCol.WindowBg);

    /// <summary>left and right in a frame, 0 is the theme's</summary>
    public virtual float FramePadUnits => 0;

    /// <summary>everything in a card. pop with <see cref="PopCard"/></summary>
    public (int Colours, int Vars) PushCard(Accent a)
    {
        if (!Cards) return (0, 0);
        Capture();
        var (well, hover, held, edge) = (Well, WellHover, WellHeld, Edge);
        var h = Gui.H;
        var style = ImGui.GetStyle();
        ImGui.PushStyleColor(ImGuiCol.FrameBg, well);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, hover);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, held);
        ImGui.PushStyleColor(ImGuiCol.Border, edge);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1 * ImGuiHelpers.GlobalScale);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, h / 2);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(Gui.FramePadX, MathF.Max(style.FramePadding.Y, (h - ImGui.GetFontSize()) / 2)));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(style.ItemSpacing.X, Gui.Gap));
        return (4, 4);
    }

    public static void PopCard((int Colours, int Vars) n)
    {
        if (n.Colours == 0 && n.Vars == 0) return;
        PopPanel(n);
        Release();
    }

    /// <summary>hides imgui's slider since we draw our own, unless you're typing in it</summary>
    public virtual (int Colours, int Vars) PushSliderInner(bool typing) => (0, 0);

    /// <summary>dropdowns and text fields</summary>
    public virtual (int Colours, int Vars) PushField() => (0, 0);

    public virtual (int Colours, int Vars) PushSearch(float padLeft) => (0, 0);

    /// <summary>when nothing is picked</summary>
    public int PushPlaceholder()
    {
        ImGui.PushStyleColor(ImGuiCol.Text, TextDim);
        return 1;
    }

    /// <summary>in PreDraw, popped in PostDraw with <see cref="PopWindowStyle"/></summary>
    public virtual (int Colours, int Vars) PushWindow(string who) => (0, 0);

    /// <summary>a part that slides out of a window, with a title strip and round outer corners</summary>
    public void Slab(ImDrawListPtr draw, Vector2 at, Vector2 size, float strip, bool right, bool focused, float roundTop, float roundBottom)
    {
        var style = ImGui.GetStyle();
        var (top, r) = (style.WindowRounding * roundTop, style.WindowRounding * roundBottom);
        // no strip, so the top belongs to the rest
        var titled = strip > 0;
        if (!titled) strip = MathF.Round(size.Y / 2);
        draw.AddRectFilled(at + new Vector2(0, MathF.Min(strip, size.Y)), at + size, U32(Ground), r, right ? ImDrawFlags.RoundCornersBottomRight : ImDrawFlags.RoundCornersBottomLeft);
        draw.AddRectFilled(at, at + new Vector2(size.X, MathF.Min(strip, size.Y)), U32(titled ? Style(focused ? ImGuiCol.TitleBgActive : ImGuiCol.TitleBg) : Ground), top,
            right ? ImDrawFlags.RoundCornersTopRight : ImDrawFlags.RoundCornersTopLeft);
        if (titled && style.FrameBorderSize > 0) draw.AddLine(at + new Vector2(0, strip - 1), at + new Vector2(size.X, strip - 1), U32(Style(ImGuiCol.Border)), style.FrameBorderSize);
        if (style.WindowBorderSize > 0)
            draw.AddRect(at, at + size, U32(Style(ImGuiCol.Border)), MathF.Min(top, r), right ? ImDrawFlags.RoundCornersRight : ImDrawFlags.RoundCornersLeft, style.WindowBorderSize);
    }

    /// <summary>fills the round corners on the side something slides out of</summary>
    public static void SquareCorners(ImDrawListPtr draw, Vector2 at, Vector2 size, bool right, bool top, bool bottom)
    {
        var r = ImGui.GetStyle().WindowRounding;
        if (r <= 0) return;
        draw.PushClipRect(at, at + size, false);
        var x = right ? at.X + size.X : at.X;
        var inX = right ? x - r : x + r;
        void Notch(float y, float inY, ImGuiCol colour)
        {
            draw.PathLineTo(new Vector2(x, y));
            // along the corner's circle
            var from = MathF.Atan2(y - inY, 0);
            var to = MathF.Atan2(0, x - inX);
            if (to - from > MathF.PI) to -= MathF.Tau;
            if (from - to > MathF.PI) to += MathF.Tau;
            draw.PathArcTo(new Vector2(inX, inY), r, from, to, 8);
            draw.PathFillConvex(U32(Style(colour)));
        }
        if (top) Notch(at.Y, at.Y + r, ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) ? ImGuiCol.TitleBgActive : ImGuiCol.TitleBg);
        if (bottom) Notch(at.Y + size.Y, at.Y + size.Y - r, ImGuiCol.WindowBg);
        draw.PopClipRect();
    }

    public static void PopWindowStyle((int Colours, int Vars) n)
    {
        if (n.Colours == 0 && n.Vars == 0) return;
        PopPanel(n);
        Release();
    }

    /// <summary>what each window was drawn with, for the self test</summary>
    public static readonly System.Collections.Generic.Dictionary<string, (Vector4 Ground, Vector4 Card, Vector4 Panel)> Grounds = new();

    /// <summary>the theme's accents, which slappy's look should never show</summary>
    public static System.Collections.Generic.List<Vector4> ThemeAccents() =>
        new[] { ImGuiCol.CheckMark, ImGuiCol.SliderGrab, ImGuiCol.SliderGrabActive, ImGuiCol.TabActive, ImGuiCol.ButtonActive, ImGuiCol.HeaderActive }
            .Select(c => Style(c)).ToList();

    /// <summary>behind the lists at the side</summary>
    public virtual Vector4 PanelBg => CardBg;

    public static void PopWindow(int count)
    {
        if (count > 0) ImGui.PopStyleColor(count);
    }

    /// <summary>pop with <see cref="PopWindow"/></summary>
    public virtual int PushEntry() => 0;

    /// <summary>pop with <see cref="PopPanel"/></summary>
    public virtual (int Colours, int Vars) PushPanel() => (0, 0);

    public static void PopPanel((int Colours, int Vars) n)
    {
        if (n.Colours > 0) ImGui.PopStyleColor(n.Colours);
        if (n.Vars > 0) ImGui.PopStyleVar(n.Vars);
    }

    /// <summary>pop with <see cref="PopPanel"/></summary>
    public virtual (int Colours, int Vars) PushPill() => (0, 0);
}

/// <summary>slappy's own look. values from SettingsWindow.cs and OptionsWindow.cs in 0.1.1385</summary>
public class SlappyTheme : Theme
{
    /// <summary>the colours, apart from the shapes, so another theme can wear slappy's look</summary>
    protected sealed record Palette
    {
        // SettingsWindow.cs:33-51, 1361-1362, 1110-1111
        public Vector4 OnFill { get; init; } = new(1f, 1f, 1f, 1f);
        public Vector4 Coral { get; init; } = new(1f, 0.45f, 0.4f, 1f);
        public Vector4 CoralLit { get; init; } = new(0.84f, 0.3f, 0.27f, 1f);
        public Vector4 Teal { get; init; } = new(0.28f, 0.84f, 0.74f, 1f);
        public Vector4 TealLit { get; init; } = new(0.12f, 0.56f, 0.49f, 1f);
        public Vector4 Amber { get; init; } = new(1f, 0.72f, 0.3f, 1f);
        public Vector4 AmberLit { get; init; } = new(0.82f, 0.5f, 0.12f, 1f);
        public Vector4 Sky { get; init; } = new(0.45f, 0.72f, 1f, 1f);
        public Vector4 SkyLit { get; init; } = new(0.2f, 0.46f, 0.78f, 1f);
        public Vector4 Muted { get; init; } = new(0.66f, 0.62f, 0.6f, 1f);
        public Vector4 Soft { get; init; } = new(0.93f, 0.9f, 0.87f, 1f);
        public Vector4 Good { get; init; } = new(0.5f, 0.92f, 0.55f, 1f);
        public Vector4 Wait { get; init; } = new(1f, 0.8f, 0.4f, 1f);
        public Vector4 Bad { get; init; } = new(1f, 0.45f, 0.4f, 1f);
        public Vector4 Stop { get; init; } = new(0.78f, 0.14f, 0.16f, 1f);
        public Vector4 StopEdge { get; init; } = new(1f, 0.5f, 0.5f, 0.35f);
        public Vector4 SwitchOn { get; init; } = new(0.2f, 0.7f, 0.3f, 1f);
        public Vector4 Pink { get; init; } = new(1f, 0.55f, 0.78f, 1f);
        public Vector4 PinkLit { get; init; } = new(0.72f, 0.28f, 0.52f, 1f);
        public Vector4 Discord { get; init; } = new(0.345f, 0.396f, 0.949f, 1f);
        public Vector4 KoFi { get; init; } = new(1f, 0.506f, 0.247f, 1f);
        // OptionsWindow.cs:293 and 862 (sub headings), 749-750 (a lit settings header)
        public Vector4 Settings { get; init; } = new(1f, 0.6f, 0.85f, 1f);
        public Vector4 SettingsLit { get; init; } = new(0.75f, 0.25f, 0.55f, 0.85f);
        // Carry.cs:354, HoldHandsWindow.cs:349
        public Vector4 Empty { get; init; } = new(0.2f, 0.2f, 0.2f, 0.35f);
        // for lit things without an accent
        public Vector4 MidGrey { get; init; } = new(0.42f, 0.42f, 0.45f, 1f);
        public Vector4 NeutralEdge { get; init; } = new(0.55f, 0.55f, 0.58f, 1f);
    }

    private readonly Palette p;

    public SlappyTheme() : this(new Palette()) { }
    protected SlappyTheme(Palette palette) => p = palette;

    private Vector4 Soft => p.Soft;
    private Vector4 Muted => p.Muted;
    /// <summary>ticked boxes and knobs</summary>
    protected virtual Vector4 Control => Soft;

    public override string Name => "Slappy";
    public override Vector4 TextDim => Muted;
    public override Vector4 TileText => Soft;
    public override Vector4 OnFill => p.OnFill;
    public override Vector4 ButtonLit => p.MidGrey;
    // like the heart: on is the filled colour, no ring around it
    public override Vector4 LitRing => Faded(p.OnFill, 0);
    public override Vector4 PickRing => Faded(p.OnFill, 0.85f);
    public override Vector4 PlaceEmpty => p.Empty;
    public override Vector4 Marker => Faded(Soft, 0.7f);
    public override Vector4 NewMark => p.Amber;
    public override Vector4 TextOff => Faded(Muted, 0.55f);
    public override Vector4 Separator => Faded(Soft, 0.08f);
    // neutral, so the theme's tab colour doesn't show
    public override Vector4 Tab => Faded(Soft, 0.08f);
    public override Vector4 TabHover => Faded(Soft, 0.05f);
    public override Vector4 PanelBg => Faded(Soft, 0);
    public override Vector4 Danger => p.StopEdge;
    public override Vector4? DangerFill => p.Stop;
    public override Vector4 Good => p.Good;
    public override Vector4 Wait => p.Wait;
    public override Vector4 Bad => p.Bad;
    public override Vector4 PowerOn => p.SwitchOn;
    public override Vector4? PowerFill => p.SwitchOn;
    public override Vector4 PowerOff => p.Stop;
    public override Vector4? DiscordFill => p.Discord;
    public override Vector4? KoFiFill => p.KoFi;

    public override Accent Now => new(p.Coral, p.CoralLit);
    public override Accent Together => new(p.Coral, p.CoralLit);
    public override Accent Fun => new(p.Teal, p.TealLit);
    public override Accent Dps => new(p.Amber, p.AmberLit);
    public override Accent Settings => new(p.Settings, p.SettingsLit);
    public override Accent Give => new(p.Amber, p.AmberLit);
    public override Accent Receive => new(p.Pink, p.PinkLit);
    public override Accent Heart => new(p.Pink, p.PinkLit);
    public override Accent Sync => new(p.Sky, p.SkyLit);
    public override Accent Neutral => new(p.NeutralEdge, p.MidGrey);

    public override bool Cards => true;
    public override float CardPadUnits => 12;        // SettingsWindow.cs:895 CardPadding
    public override float CardRoundingUnits => 10;   // SettingsWindow.cs:917
    public override bool ColouredHeadings => true;
    public override bool Tiles => true;
    public override bool Round => true;
    public override bool GradientLine => true;
    public override Vector4 LineFrom => p.Coral;
    public override Vector4 LineTo => p.Amber;

    public override (int Colours, int Vars) PushWindow(string who)
    {
        // slappy uses the dalamud theme with its accents on top. here every control is neutral too, so the theme's
        // accent never shows
        Capture();
        Grounds[who] = (Opaque(Ground), Opaque(CardBg), PanelBg);
        var (well, hairline) = (Well, Edge);
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, Muted);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, Faded(Soft, 0));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Faded(Soft, 0.16f));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, Faded(Soft, 0.26f));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, Faded(Soft, 0.34f));
        ImGui.PushStyleColor(ImGuiCol.FrameBg, well);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Washed(well, 0.05f));
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Washed(well, 0.08f));
        ImGui.PushStyleColor(ImGuiCol.Border, hairline);
        ImGui.PushStyleColor(ImGuiCol.CheckMark, Control);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, Control);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, Control);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, Washed(BaseButton, 0.16f));
        ImGui.PushStyleColor(ImGuiCol.Header, Faded(Soft, 0.14f));
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, Faded(Soft, 0.08f));
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, Faded(Soft, 0.18f));
        ImGui.PushStyleColor(ImGuiCol.Separator, Faded(Soft, 0.08f));
        ImGui.PushStyleColor(ImGuiCol.SeparatorHovered, Faded(Soft, 0.2f));
        ImGui.PushStyleColor(ImGuiCol.SeparatorActive, Faded(Soft, 0.3f));
        ImGui.PushStyleColor(ImGuiCol.TextSelectedBg, Faded(Soft, 0.25f));
        ImGui.PushStyleColor(ImGuiCol.NavHighlight, Faded(Soft, 0.4f));
        ImGui.PushStyleColor(ImGuiCol.DragDropTarget, Faded(Soft, 0.6f));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1 * ImGuiHelpers.GlobalScale);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, ImGui.GetFrameHeight() / 2);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 8 * ImGuiHelpers.GlobalScale);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 1 * ImGuiHelpers.GlobalScale);
        return (22, 4);
    }

    public override Vector4 SectionRow => CardBg;
    public override Vector4 SectionRowHover => Washed(CardBg, 0.05f);

    public override int PushEntry()
    {
        ImGui.PushStyleColor(ImGuiCol.Header, Faded(Soft, 0.08f));
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, Faded(Soft, 0.05f));
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, Faded(Soft, 0.11f));
        return 3;
    }

    public override (int Colours, int Vars) PushPanel()
    {
        // the same background everywhere
        ImGui.PushStyleColor(ImGuiCol.ChildBg, PanelBg);
        ImGui.PushStyleColor(ImGuiCol.Border, Faded(Border, 0));
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, CardRoundingUnits * ImGuiHelpers.GlobalScale);
        return (2, 1);
    }

    // every field has it already
    public override (int Colours, int Vars) PushPill() => (0, 0);

    public override (int Colours, int Vars) PushField()
    {
        // from slappy's DpsComboStyle (SettingsWindow.cs:1499)
        var well = Well;
        ImGui.PushStyleColor(ImGuiCol.FrameBg, well);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Washed(well, 0.05f));
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Washed(well, 0.05f));
        ImGui.PushStyleColor(ImGuiCol.Button, well);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Washed(well, 0.05f));
        ImGui.PushStyleColor(ImGuiCol.Border, Edge);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, ImGui.GetFrameHeight() / 2);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(Gui.FramePadX, ImGui.GetStyle().FramePadding.Y));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1 * ImGuiHelpers.GlobalScale);
        return (6, 3);
    }

    // some themes have buttons in nearly the card's colour. use a darker one then
    private static bool WellTooClose => MathF.Abs(Luma(BaseButton) - Luma(BaseFrameBg)) < 0.035f;
    private static float Luma(Vector4 c) => 0.2126f * c.X + 0.7152f * c.Y + 0.0722f * c.Z;
    public override Vector4 Well => WellTooClose ? Darker(BaseFrameBg, 0.55f) : BaseButton;
    // inside is darker, hovered gets a light wash
    public override Vector4 WellHover => Washed(Well, 0.05f);
    public override Vector4 WellHeld => Washed(Well, 0.08f);
    public override Vector4 Edge => Faded(Soft, 0.12f);
    public override Vector4 EdgeHover => Faded(Soft, 0.22f);
    public override Vector4 Washed(Vector4 under, float amount) =>
        new(under.X + (Soft.X - under.X) * amount, under.Y + (Soft.Y - under.Y) * amount, under.Z + (Soft.Z - under.Z) * amount, under.W);
    public override Vector4 BoxEdge => Faded(Soft, 0.22f);
    public override Vector4 BoxEdgeHover => Faded(Soft, 0.4f);
    public override Vector4 BoxEdgeOff => Faded(Soft, 0.1f);
    public override Vector4 BoxOn => Control;
    public override Vector4 BoxOnOff => Faded(Control, 0.35f);
    public override Vector4 Tick => Opaque(Ground);
    public override Vector4 Track => Faded(Soft, 0.16f);
    public override Vector4 TrackOff => Faded(Soft, 0.08f);
    public override Vector4 ZeroMark => Faded(Soft, 0.4f);
    public override Vector4 Knob => Control;
    public override Vector4 KnobOff => Faded(Muted, 0.55f);
    public override Vector4 Halo => Faded(Control, 0.12f);
    public override Vector4 Picked => Washed(Well, 0.16f);
    public override Vector4 SearchFocus => Faded(Soft, 0.35f);
    public override float FramePadUnits => 12;   // SettingsWindow.cs:1500

    private static Vector4 Darker(Vector4 c, float k) => new(c.X * k, c.Y * k, c.Z * k, 1);

    public override (int Colours, int Vars) PushSliderInner(bool typing)
    {
        var none = Faded(Soft, 0);
        var well = typing ? Well : none;
        ImGui.PushStyleColor(ImGuiCol.FrameBg, well);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, well);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, well);
        ImGui.PushStyleColor(ImGuiCol.Border, typing ? Edge : none);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, none);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, none);
        ImGui.PushStyleColor(ImGuiCol.Text, typing ? Text : none);
        // as wide as the knob, so imgui puts the grab where we draw it
        ImGui.PushStyleVar(ImGuiStyleVar.GrabMinSize, Gui.KnobSize);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, typing ? 1 * ImGuiHelpers.GlobalScale : 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, ImGui.GetFrameHeight() / 2);
        return (7, 3);
    }

    public override (int Colours, int Vars) PushSearch(float padLeft)
    {
        var (rest, hover) = Gui.InCard ? (Well, WellHover) : (CardBg, Hover(CardBg));
        ImGui.PushStyleColor(ImGuiCol.FrameBg, rest);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, hover);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, rest);
        ImGui.PushStyleColor(ImGuiCol.Border, Faded(Soft, 0));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, ImGui.GetFrameHeight() / 2);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(padLeft, ImGui.GetStyle().FramePadding.Y));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        return (4, 3);
    }
}

/// <summary>catppuccin mocha with mauve, in slappy's shapes. brings its own backgrounds, so the dalamud theme
/// doesn't show through. lit fills are pastel with dark words on them</summary>
public sealed class MochaTheme : SlappyTheme
{
    private static readonly Vector4 Rosewater = Hex(0xF5E0DC), Pink = Hex(0xF5C2E7), Mauve = Hex(0xCBA6F7), Red = Hex(0xF38BA8),
        Peach = Hex(0xFAB387), Yellow = Hex(0xF9E2AF), Green = Hex(0xA6E3A1), Teal = Hex(0x94E2D5), Sapphire = Hex(0x74C7EC),
        Blue = Hex(0x89B4FA), Lavender = Hex(0xB4BEFE), Ink = Hex(0xCDD6F4), Subtext = Hex(0xA6ADC8), Overlay = Hex(0x9399B2),
        Surface0 = Hex(0x313244), Surface1 = Hex(0x45475A), Base = Hex(0x1E1E2E), Mantle = Hex(0x181825), Crust = Hex(0x11111B);
    // between base, surface0 and surface1: window, card and control need a step each
    private static readonly Vector4 Card = Hex(0x262637), Control0 = Hex(0x353648);

    public MochaTheme() : base(new Palette
    {
        OnFill = Crust,
        Coral = Mauve, CoralLit = Mauve,
        Teal = Teal, TealLit = Teal,
        Amber = Peach, AmberLit = Peach,
        Sky = Blue, SkyLit = Blue,
        Muted = Subtext, Soft = Ink,
        Good = Green, Wait = Yellow, Bad = Red,
        Stop = Red, StopEdge = Faded(Red, 0.5f), SwitchOn = Green,
        Pink = Pink, PinkLit = Pink,
        Discord = Lavender, KoFi = Peach,
        Settings = Lavender, SettingsLit = Lavender,
        Empty = Faded(Crust, 0.55f), MidGrey = Overlay, NeutralEdge = Overlay,
    }) { }

    public override string Name => "Catppuccin";
    public override bool NeutralControls => false;
    protected override Vector4 Control => Mauve;
    public override Vector4 LineFrom => Mauve;
    public override Vector4 LineTo => Pink;
    public override Vector4 NewMark => Rosewater;
    protected override Accent GuideAccent => new(Sapphire, Sapphire);
    protected override Vector4[] Consent { get; } = { Green, Yellow, Red };

    /// <summary>like <see cref="Theme.SectionColours"/>. the fills are darkened, the words on them stay light</summary>
    public static (Vector4 Accent, Vector4 Fill)? Section(string id)
    {
        Vector4? c = id switch
        {
            "pussy" or "penis" or "knot" or "licking" => Pink,
            "anus" => Mauve,
            "titjob" or "jiggle" => Green,
            "blowjob" or "faces" => Sapphire,
            "hands" or "dangle" => Peach,
            "climax" or "cum" or "liquids" => Rosewater,
            "bulge" => Lavender,
            _ => null,
        };
        return c is { } x ? (x, Over(Faded(x, 0.36f), Base)) : null;
    }

    public override (int Colours, int Vars) PushWindow(string who)
    {
        // first, so slappy's look builds on these and not on the dalamud theme's
        ImGui.PushStyleColor(ImGuiCol.Text, Ink);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Mantle);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Faded(Mantle, 0));
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Base);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Card);
        ImGui.PushStyleColor(ImGuiCol.Button, Control0);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Surface1);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, Crust);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, Over(Faded(Mauve, 0.18f), Base));
        ImGui.PushStyleColor(ImGuiCol.TitleBgCollapsed, Crust);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Faded(Mauve, 0.25f));
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Faded(Mauve, 0.6f));
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Mauve);
        ImGui.PushStyleColor(ImGuiCol.TableHeaderBg, Surface0);
        var (colours, vars) = base.PushWindow(who);
        return (colours + 14, vars);
    }
}

/// <summary>the plain dalamud theme</summary>
public sealed class DalamudTheme : Theme
{
    public override string Name => "Dalamud";
    public override Vector4 Danger => ImGuiColors.DalamudRed;
    public override Vector4? DangerFill => null;
    public override Vector4 Good => ImGuiColors.HealerGreen;
    public override Vector4 Wait => ImGuiColors.DalamudYellow;
    public override Vector4 Bad => ImGuiColors.DalamudRed;
    public override Vector4 PowerOn => ImGuiColors.HealerGreen;
    public override Vector4? PowerFill => null;
    public override Vector4 PowerOff => ImGuiColors.DalamudRed;
    public override Vector4? DiscordFill => null;
    public override Vector4? KoFiFill => null;

    private Accent Plain => new(Text, ButtonLit);
    public override Accent Now => Plain;
    public override Accent Together => Plain;
    public override Accent Fun => Plain;
    public override Accent Dps => Plain;
    public override Accent Settings => Plain;
    public override Accent Give => Plain;
    public override Accent Receive => Plain;
    public override Accent Heart => Plain;
    public override Accent Sync => Plain;
    public override Accent Neutral => Plain;

    public override bool Cards => false;
    public override float CardPadUnits => 0;
    public override float CardRoundingUnits => 0;
    public override bool ColouredHeadings => false;
    public override bool Tiles => false;
    public override bool Round => false;
    public override bool GradientLine => false;
    public override Vector4 LineFrom => TabHover;
    public override Vector4 LineTo => TabHover;
}
