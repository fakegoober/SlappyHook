using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Utility;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>the main window: the slappy tab and the settings tab</summary>
public sealed partial class MainWindow : Window
{
    private const string DiscordLink = "https://discord.gg/bKswgraKvh";      // Slappy SettingsWindow.SplitLinks
    private const string KoFiLink = "https://ko-fi.com/candyappleffxiv";

    private static readonly SlappyAction[] TogetherActions =
        { SlappyAction.HoldHands, SlappyAction.Carry, SlappyAction.Kiss, SlappyAction.Hug, SlappyAction.Leash };
    private static readonly SlappyAction[] FunActions =
        { SlappyAction.Fight, SlappyAction.Phone, SlappyAction.Dangle, SlappyAction.Balloon, SlappyAction.Face, SlappyAction.Signs, SlappyAction.Props, SlappyAction.Status };

    private readonly ISlappy slappy;
    private readonly Configuration config;
    private readonly Action openSlappyOwn;
    private readonly Action openDps;
    private readonly Action<NowRow> openFor;
    private readonly Action<DebugTarget> openDebug;
    private readonly DpsRow dpsRow;

    /// <summary>the toy remote's icon in the dps card, true: at its keys</summary>
    public Action<bool>? OpenRemote { set => dpsRow.Remote = value; }
    public Action? OpenToybox { set => dpsRow.Toybox = value; }
    public Action? OpenPlappy { set => dpsRow.Plappy = value; }
    public SyncView Sync { get; }
    private int tab;
    private float left;

    /// <summary>for the self test</summary>
    public bool MeasureCatalogueNext { get; set; }

    public SettingsTab Settings { get; }

    public MainWindow(ISlappy slappy, Configuration config, SyncMemory syncMemory, Action openSlappyOwn, Action openDps, Action<NowRow> openFor,
        Action openSlappySettings, Action<DebugTarget> openDebug)
        : base(Words.WindowTitle + "###SlappyHookMain", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.slappy = slappy;
        this.config = config;
        this.openSlappyOwn = openSlappyOwn;
        this.openDps = openDps;
        this.openFor = openFor;
        this.openDebug = openDebug;
        dpsRow = new DpsRow(slappy, config) { SlappyHeart = true };
        Sync = new SyncView(slappy, syncMemory, () => ShowSettings("sync")) { Config = config };
        Settings = new SettingsTab(slappy, config, openSlappyOwn, openSlappySettings, Sync);
        Sync.OpenDebugPage = OpenSyncDebug;
    }

    public void SelectTab(int index) => tab = index;

    /// <summary>0 is slappy, 1 is settings</summary>
    public int Tab => tab;

    /// <summary>the sync page with sample data, until you leave it</summary>
    public void OpenSyncDebug()
    {
        tab = 1;
        Settings.OpenSyncDebug(1);
        IsOpen = true;
    }

    public override void OnClose()
    {
        Settings.EndSyncDebug();
        Closed?.Invoke();
    }

    /// <summary>null if there's no sample data for it</summary>
    private static DebugTarget? WindowOf(SlappyAction a) => a switch
    {
        SlappyAction.HoldHands => DebugTarget.Hold,
        SlappyAction.Carry => DebugTarget.Carry,
        SlappyAction.Leash => DebugTarget.Leash,
        SlappyAction.Dangle => DebugTarget.Dangle,
        SlappyAction.Balloon => DebugTarget.Balloon,
        _ => null,
    };

    private static DebugTarget? WindowOf(NowKind k) => k switch
    {
        NowKind.Hold => DebugTarget.Hold,
        NowKind.Carry => DebugTarget.Carry,
        NowKind.Leash or NowKind.LeashInHand => DebugTarget.Leash,
        NowKind.Balloon => DebugTarget.Balloon,
        NowKind.Dangle => DebugTarget.Dangle,
        _ => null,
    };

    /// <summary>without the scrollbar, which always has its room</summary>
    private static float W => SettingsW - ImGui.GetStyle().ScrollbarSize;

    /// <summary>for the self test</summary>
    public HashSet<(int Tab, Vector2 Size)> SizesDrawn { get; } = new();

    /// <summary>for the self test</summary>
    public Vector2 WindowSize { get; private set; }

    /// <summary>for the self test</summary>
    public float SlappyTabHeight { get; private set; }

    /// <summary>for the self test</summary>
    public bool TestNoRows { get; set; }

    private static Theme T => Theme.Current;
    private (int, int) pushed;

    public override void PreDraw()
    {
        StepExtra();
        ImGui.SetNextWindowContentSize(NextContentSize());
        pushed = T.PushWindow("main window");
    }

    public override void PostDraw() => Theme.PopWindowStyle(pushed);

    /// <summary>opens the settings tab at that page</summary>
    public void ShowSettings(string pageId)
    {
        tab = 1;
        Settings.Select(pageId);
        IsOpen = true;
    }

    public override void Draw()
    {
        WindowSize = ImGui.GetWindowSize();
        left = ImGui.GetCursorPosX();
        if (!slappy.Available)
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + W);
            Gui.Txt(Words.NotLoaded);
            ImGui.PopTextWrapPos();
            return;
        }
        // slappy says this in its own window, which ours replaces
        if (slappy.HookProblem is { Length: > 0 } problem) Gui.TxtBad(problem, W);
        DrawTabs();
    }

    private static readonly (FontAwesomeIcon Icon, string Label)[] TabList =
        { (FontAwesomeIcon.HandPaper, Words.TabSlappy), (FontAwesomeIcon.Cog, Words.TabSettings) };

    private void Tabs(float all)
    {
        var tabWidth = (all - Gap) / TabList.Length;
        var draw = ImGui.GetWindowDrawList();
        var height = 30 * S;
        var start = ImGui.GetCursorScreenPos();
        for (var i = 0; i < TabList.Length; i++)
        {
            if (i > 0) ImGui.SameLine(0, Gap);
            var (icon, label) = TabList[i];
            var p = ImGui.GetCursorScreenPos();
            var size = new Vector2(tabWidth, height);
            if (ImGui.InvisibleButton($"##tab{i}", size)) tab = i;
            var hovered = ImGui.IsItemHovered();
            var active = tab == i;
            if (active || hovered)
                draw.AddRectFilled(p, p + size, Theme.U32(active ? T.Tab : T.TabHover), 5 * S, ImDrawFlags.RoundCornersTop);
            var iconSize = IconSize(icon);
            var labelSize = ImGui.CalcTextSize(label);
            Fit.Check(label, tabWidth - iconSize.X - IconGap - Pad * 2);
            var x = p.X + (size.X - iconSize.X - IconGap - labelSize.X) / 2;
            var colour = Theme.U32(active ? T.Text : T.TextDim);
            using (ImRaii.PushFont(UiBuilder.IconFont))
                draw.AddText(new Vector2(x, p.Y + (height - iconSize.Y) / 2), colour, icon.ToIconString());
            draw.AddText(new Vector2(x + iconSize.X + IconGap, p.Y + (height - labelSize.Y) / 2), colour, label);
            // the whole width of the tab
            if (active)
                AccentLine(new Vector2(p.X, p.Y + height - 3 * S), new Vector2(p.X + size.X, p.Y + height));
        }
        var y = start.Y + height;
        Gui.HairLine(draw, new Vector2(start.X, y), new Vector2(start.X + all, y), Theme.U32(T.Separator));
        ImGui.Dummy(new Vector2(all, 6 * S));
    }

    private static FontAwesomeIcon RowIcon(NowKind k) => k switch
    {
        NowKind.Hold or NowKind.HeldBy => FontAwesomeIcon.HandHoldingHeart,
        NowKind.Grab => FontAwesomeIcon.HandPaper,
        NowKind.Kiss or NowKind.KissMode => FontAwesomeIcon.Kiss,
        NowKind.Hug => FontAwesomeIcon.Heart,
        NowKind.Carry or NowKind.CarriedBy => FontAwesomeIcon.PeopleCarry,
        NowKind.Leash or NowKind.LeashInHand or NowKind.OnLeash => FontAwesomeIcon.Link,
        NowKind.Balloon or NowKind.Floating => Glyph.ForBalloon,
        NowKind.Fight => FontAwesomeIcon.FistRaised,
        NowKind.Phone => FontAwesomeIcon.MobileAlt,
        NowKind.Dangle => FontAwesomeIcon.Feather,
        NowKind.Grouped => FontAwesomeIcon.Users,
        NowKind.RemoteToy or NowKind.RemoteToyOnMe => FontAwesomeIcon.Gamepad,
        NowKind.TailDrag => FontAwesomeIcon.HandRock,
        NowKind.Props => FontAwesomeIcon.GlassMartiniAlt,
        NowKind.NameStatus => FontAwesomeIcon.CommentDots,
        NowKind.HeldToy => FontAwesomeIcon.Shapes,
        NowKind.Anim => FontAwesomeIcon.Film,
        NowKind.AnimAsk => FontAwesomeIcon.QuestionCircle,
        _ => FontAwesomeIcon.Fire,
    };

    /// <summary>the cog's tooltip, null if it has none</summary>
    private static string? Cog(NowKind k) => k switch
    {
        NowKind.Hold => Words.CogHold,
        NowKind.Carry => Words.CogCarry,
        NowKind.Leash or NowKind.LeashInHand or NowKind.Balloon => Words.CogLeash,
        NowKind.Dangle => Words.CogDangle,
        NowKind.KissMode => Words.CogKiss,
        NowKind.RemoteToy => Words.CogRemote,
        NowKind.Props => Words.CogProps,
        NowKind.NameStatus => Words.CogNameStatus,
        NowKind.HeldToy => Words.CogToys,
        _ => null,
    };

    /// <summary>leashes and balloons also have a yank button</summary>
    private static int ToolCount(NowKind k) => k is NowKind.Leash or NowKind.Balloon ? 1 : 0;

    private static int Buttons(NowKind k) => ToolCount(k) + (Cog(k) != null ? 1 : 0) + 1;

    private static float RowIconWidth => 24 * S;

    /// <summary>the same as slappy's</summary>
    private static float TileGap => 6 * S;

    /// <summary>is it on, and why can't it start (null if it can)</summary>
    private (bool Lit, string? Why) StateOf(SlappyAction a, IReadOnlyList<NowRow> rows)
    {
        var target = slappy.Target;
        var lit = slappy.IsLit(a);
        // without a target, hold hands lets go of everyone and carry opens your carries or gets you down. kiss, hug
        // and balloon only need one to start. fight needs a player, also during one
        var needsTarget = target == null && a switch
        {
            SlappyAction.Kiss or SlappyAction.Hug or SlappyAction.Balloon or SlappyAction.HoldHands => !lit,
            SlappyAction.Carry => !lit && rows.All(r => r.Kind != NowKind.CarriedBy),
            SlappyAction.Fight => true,
            _ => false,
        };
        var missing = a switch
        {
            SlappyAction.Face => slappy.IdleFaces().Count == 0,
            SlappyAction.Signs => !slappy.HasSigns,
            SlappyAction.Props => !slappy.HasProps,
            SlappyAction.Status => !slappy.HasNameStatus,
            _ => false,
        };
        var why = missing ? Words.MissingFeature
            : needsTarget ? Words.TargetFirst
            : a == SlappyAction.Fight && slappy.PlayerTarget == null ? Words.FightPlayersOnly : null;
        return (lit, why);
    }

    public static FontAwesomeIcon ActionIcon(SlappyAction a) => a switch
    {
        SlappyAction.HoldHands => FontAwesomeIcon.HandHoldingHeart,
        SlappyAction.Carry => FontAwesomeIcon.PeopleCarry,
        SlappyAction.Kiss => FontAwesomeIcon.Kiss,
        SlappyAction.Hug => FontAwesomeIcon.Heart,
        SlappyAction.Leash => FontAwesomeIcon.Link,
        SlappyAction.Fight => FontAwesomeIcon.FistRaised,
        SlappyAction.Phone => FontAwesomeIcon.MobileAlt,
        SlappyAction.Dangle => FontAwesomeIcon.Feather,
        SlappyAction.Face => FontAwesomeIcon.Smile,
        SlappyAction.Signs => FontAwesomeIcon.HandPaper,
        SlappyAction.Props => FontAwesomeIcon.GlassMartiniAlt,
        SlappyAction.Status => FontAwesomeIcon.CommentDots,
        _ => Glyph.ForBalloon,
    };

    private static float FooterButtonsWidth => H * 3 + Gap * 2;

    /// <summary>for the self test</summary>
    public (Vector2 Min, Vector2 Max) LayoutRect { get; private set; }

    /// <summary>
    /// a round button in the brand's colour. the icon font has no brand logos, so these come from our own
    /// masks, drawn on whole pixels around their real middle
    /// </summary>
    private static bool Disc(string id, Vector4 colour, Logo logoOf)
    {
        CountIcon();
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var box = new Vector2(H, H);
        var clicked = ImGui.InvisibleButton(id, box);
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        var bg = held ? Theme.Held(colour) : hovered ? Theme.Hover(colour) : colour;
        var fg = T.DiscordFill != null ? T.OnFill : T.Text;
        var (centre, logo, at, size) = DiscPlace(p, logoOf);
        draw.AddCircleFilled(centre, H / 2, Theme.U32(bg), CircleSegments(H / 2));
        if (logo is { } tex) draw.AddImage(tex, at, at + new Vector2(size, size), Vector2.Zero, Vector2.One, Theme.U32(fg));
        else GlyphAt(draw, centre, Fallback(logoOf), fg);
        Fit.Drawn("button " + id);
        return clicked;
    }

    /// <summary>the middle of both, and where the logo goes. an icon stands in if the logo can't be made</summary>
    private static (Vector2 Centre, ImTextureID? Logo, Vector2 At, int Size) DiscPlace(Vector2 p, Logo of)
    {
        var mid = p + new Vector2(H, H) / 2;
        var size = (int)MathF.Round(H * 0.33f) * 2;
        var corner = new Vector2(MathF.Round(mid.X), MathF.Round(mid.Y));
        if (of.Get(size) is { } logo) return (corner, logo, corner - new Vector2(size / 2, size / 2), size);
        return (GlyphInkCentre(mid, Fallback(of)), null, default, 0);
    }

    private static FontAwesomeIcon Fallback(Logo of) => of == Logo.KoFi ? FontAwesomeIcon.MugHot : FontAwesomeIcon.Comments;

    /// <summary>on a whole pixel for an even line, half for an odd one, so it stays sharp</summary>
    private static (Vector2 Centre, float R, float T) PowerPlace(Vector2 p)
    {
        var t = MathF.Max(1, MathF.Round(2 * S));
        var half = t % 2 == 1 ? 0.5f : 0f;
        var mid = p + new Vector2(H, H) / 2;
        var centre = new Vector2(MathF.Floor(mid.X) + half, MathF.Floor(mid.Y) + half);
        return (centre, MathF.Round(H * 0.26f), t);
    }

    /// <summary>green is on, red is off. drawn as lines, the font's icon isn't centred</summary>
    private static bool Power(bool off)
    {
        var p = ImGui.GetCursorScreenPos();
        var (centre, r, t) = PowerPlace(p);
        if (!T.Round)
        {
            var clickedPlain = Button("##power", null, null, new Vector2(H, H), lit: !off);
            PowerSymbol(ImGui.GetWindowDrawList(), centre, r, t, off ? T.PowerOff : T.PowerOn);
            return clickedPlain;
        }
        CountIcon();
        var draw = ImGui.GetWindowDrawList();
        var clicked = ImGui.InvisibleButton("##power", new Vector2(H, H));
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        var fill = off ? T.PowerOff : T.PowerFill ?? T.PowerOn;
        var bg = held ? Theme.Held(fill) : hovered ? Theme.Hover(fill) : fill;
        var segs = CircleSegments(H / 2);
        draw.AddCircleFilled(centre, H / 2, Theme.U32(bg), segs);
        if (!off) draw.AddCircle(centre, H / 2 - 1 * S, Theme.U32(T.LitRing), segs, 2 * S);
        PowerSymbol(draw, centre, r, t, T.OnFill);
        Fit.Drawn("button ##power");
        return clicked;
    }

    /// <summary>how far each logo is off centre, for the self test</summary>
    public static readonly Dictionary<string, float> RoundOffsets = new();

    private static void MeasureRound(Vector2 p)
    {
        foreach (var (name, of) in new[] { ("Discord", Logo.Discord), ("Ko-fi", Logo.KoFi) })
        {
            var (centre, logo, at, size) = DiscPlace(p, of);
            // the masks are centred already
            var ink = logo != null ? at + new Vector2(size, size) / 2 : GlyphInkCentre(centre, Fallback(of));
            RoundOffsets[$"{T.Name}: {name}{(logo == null ? " (no logo)" : "")}"] = (ink - centre).Length();
        }
        var (c, r, t) = PowerPlace(p);
        var (min, max) = PowerSymbolInk(c, r, t);
        foreach (var state in new[] { "power on", "power off" })
            RoundOffsets[$"{T.Name}: {state}"] = ((min + max) / 2 - c).Length();
    }

    /// <summary>a list and a page need more room than the slappy tab</summary>
    public static float SettingsW => 480 * S;

    public float BodyH => 460 * S;
}
