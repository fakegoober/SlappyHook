using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

/// <summary>
/// the dps buttons, shared by the main window and the dps settings: letters, give or receive, and the right
/// click menu
/// </summary>
public sealed partial class DpsRow
{
    public static readonly DpsLetter[] Letters = { DpsLetter.P, DpsLetter.A, DpsLetter.M, DpsLetter.T, DpsLetter.L, DpsLetter.R };

    private readonly ISlappy slappy;
    private readonly Configuration config;
    private DpsLetter menuLetter;
    /// <summary>opened where it's drawn, the id is the same for both rows</summary>
    private bool openMenu;

    public DpsRow(ISlappy slappy, Configuration config)
    {
        this.slappy = slappy;
        this.config = config;
    }

    private static Theme T => Theme.Current;

    /// <summary>the longest name plus some room</summary>
    public static float NamesNeed => Enum.GetValues<DpsLetter>().Select(l => Fit.Width(Words.LetterName(l))).Append(Fit.Width(Words.Penis)).Max() + 12 * Gui.S;

    public static float LetterNeed
    {
        get
        {
            using var font = LetterFont.Push();
            return Letters.Max(l => Fit.Width(l.ToString())) + 8 * S;
        }
    }

    /// <summary>how fast one running hand or mouth goes. either of you can move it, it isn't saved</summary>
    public static void RateBar(ISlappy slappy, NowRow row, LiveRate rate, float width, bool off, bool wheel)
    {
        var value = rate.Value;
        // a pair's hand tapping you goes at their own tap speed
        off |= rate.Tapping && !rate.Mine;
        using (ImRaii.Disabled(off))
        {
            if (Bar("##rate", "", ref value, rate.Min, rate.Max, Words.PerMinute, width)) slappy.SetRate(row, value);
            if (rate.Mine && ImGui.IsItemClicked(ImGuiMouseButton.Right)) slappy.ResetRate(row);
            if (wheel && !off && ImGui.IsItemHovered() && ImGui.GetIO().MouseWheel != 0)
                slappy.SetRate(row, Math.Clamp(MathF.Round(rate.Value / 5f + ImGui.GetIO().MouseWheel) * 5f, rate.Min, rate.Max));
        }
        Tip(RateTip(slappy, row, rate));
    }

    public static string RateTip(ISlappy slappy, NowRow row, LiveRate rate)
    {
        if (!rate.Tapping) return Words.RateTip(row.Who?.First, rate.Mine);
        if (!rate.Mine) return Words.TheyTapRate(row.Who?.First ?? "They");
        var back = slappy.DefaultSetting($"HandStrokes[{Math.Max(row.Side, 0)}].PatSpeed") is float d ? d : 60f;
        return Words.TapRateTip + "\n" + Words.RightClickBack(SettingsDrawer.Show(Words.PerMinute, back));
    }

    public bool SlappyHeart { get; init; }

    /// <summary>sample window, so clicks do nothing</summary>
    public bool DryRun { get; set; }

    private static bool Heart(float size, bool enabled, bool lit, bool slappyHeart)
    {
        CountHeart();
        var box = new Vector2(size, size);
        if (T.Round && slappyHeart)
        {
            // the same as slappy's own heart button
            var draw = ImGui.GetWindowDrawList();
            var from = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##heart", box);
            var hovered = ImGui.IsItemHovered() && enabled;
            var bg = lit ? hovered ? Theme.Hover(T.Heart.Lit) : T.Heart.Lit : hovered ? T.TileHover : T.TileBg;
            var icon = lit ? T.OnFill : T.Heart.Colour;
            if (!enabled) (bg, icon) = (Theme.Faded(bg, 0.5f), Theme.Faded(icon, 0.5f));
            // a size smaller than the other icons, it's the widest one and nearly touched the edge
            RoundIcon(draw, from + box / 2, size, FontAwesomeIcon.Heart, bg, icon);
            return pressed && enabled;
        }
        if (T.Round)
        {
            var draw = ImGui.GetWindowDrawList();
            var from = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##heart", box);
            var hovered = ImGui.IsItemHovered() && enabled;
            var held = ImGui.IsItemActive() && enabled;
            var pink = T.Heart.Lit;
            var bg = held ? Theme.Held(pink) : hovered ? Theme.Hover(pink) : pink;
            if (!lit) bg = Theme.Faded(bg, 0.55f);
            if (!enabled) bg = Theme.Faded(pink, 0.3f);
            var centre = from + box / 2;
            draw.AddCircleFilled(centre, size / 2, Theme.U32(bg), 24);
            if (lit) draw.AddCircle(centre, size / 2 - 1 * S, Theme.U32(T.LitRing), 24, 2 * S);
            var icon = enabled ? T.OnFill : Theme.Faded(T.OnFill, 0.5f);
            using (size >= HeartFont.MinDisc ? HeartFont.Push() : null)
                CentredIcon(draw, centre, FontAwesomeIcon.Heart, icon, keepFont: HeartFont.Available && size >= HeartFont.MinDisc);
            return pressed && enabled;
        }
        var clicked = Face("##heart", box, lit, enabled, T.Heart, T.Round ? size / 2 : ImGui.GetStyle().FrameRounding, out var at, out var fg);
        var colour = enabled && !lit ? T.Tint(T.Heart) ?? fg : fg;
        CentredIcon(ImGui.GetWindowDrawList(), at + box / 2, FontAwesomeIcon.Heart, colour);
        return clicked;
    }

    /// <summary>giving it's your penis, receiving it's whatever you have</summary>
    private static bool PIsPenis(bool receive, BodyRead selfBody) => !receive || selfBody.Penis == true;

    /// <summary>width over height</summary>
    private const float MelonsAspect = 1330f / 975f;

    public static string Picture(DpsLetter l, bool receive, BodyRead selfBody) => l switch
    {
        DpsLetter.P => PIsPenis(receive, selfBody) ? "eggplant" : "cat",
        DpsLetter.A => "peach", DpsLetter.M => "lips", DpsLetter.T => "melons", DpsLetter.L => "hand-left", _ => "hand-right",
    };

    /// <summary>looks and acts like the tiles in the main window. amber when giving, pink when receiving</summary>
    private bool Letter(DpsLetter l, Vector2 size, bool lit, bool enabled, Accent accent, string picture)
    {
        CountLetter();
        var text = l.ToString();
        var clicked = TileFace($"##letter{l}", size, lit, enabled, accent, out var at, out var fg, Gui.Kind.Letter);
        if (config.DpsIcons)
        {
            // whole pixels, so it stays sharp
            var px = (int)MathF.Round(MathF.Min(size.Y * 0.7f, size.X * 0.7f) / 2) * 2;
            // two next to each other fill the width, so they're drawn smaller than the rest
            if (picture == "melons") px = (int)MathF.Round(MathF.Min(px * 0.85f * MelonsAspect, size.X * 0.78f) / 2) * 2;
            if (Logo.Dps(picture).Get(px) is { } icon)
            {
                var mid = at + size / 2;
                var corner = new Vector2(MathF.Round(mid.X), MathF.Round(mid.Y)) - new Vector2(px / 2, px / 2);
                ImGui.GetWindowDrawList().AddImage(icon, corner, corner + new Vector2(px, px), Vector2.Zero, Vector2.One, Theme.U32(fg));
                return clicked;
            }
        }
        var name = picture == "eggplant" ? Words.Penis : Words.LetterName(l);
        var ns = ImGui.CalcTextSize(name);
        ImGui.GetWindowDrawList().AddText(new Vector2(MathF.Round(at.X + (size.X - ns.X) / 2), MathF.Round(at.Y + Gui.InkMiddle(name, size.Y))), Theme.U32(fg), name);
        Fit.Inside("DPS name", name, size.X - 8 * Gui.S);
        return clicked;
    }

    /// <summary>null if it can start</summary>
    private string? WhyNot(DpsLetter l, bool receive, Person? target, BodyRead targetBody, BodyRead selfBody) =>
        Refusal(l, receive, false, target?.First, targetBody, selfBody, slappy.SelfLalafell);

    /// <summary>
    /// why slappy would refuse this, or null. a body that isn't read yet never greys. targetFirst is null
    /// with nobody targeted, hands then go on yourself
    /// </summary>
    public static string? Refusal(DpsLetter l, bool receive, bool ass, string? targetFirst, BodyRead targetBody, BodyRead selfBody,
        bool selfLalafell)
    {
        if (selfLalafell) return Words.Lalafell;
        if (targetFirst == null) return l is DpsLetter.L or DpsLetter.R ? Shaftless(selfBody, null) : Words.TargetFirst;
        if (targetBody.Lalafell) return Words.Lalafell;
        return l switch
        {
            DpsLetter.P or DpsLetter.A => receive ? Penisless(targetBody, targetFirst) : Penisless(selfBody, null),
            DpsLetter.T => receive ? Penisless(selfBody, null) : Penisless(targetBody, targetFirst),
            DpsLetter.L or DpsLetter.R when !ass => receive ? Shaftless(selfBody, null) : Shaftless(targetBody, targetFirst),
            _ => null,
        };
    }

    /// <summary>who is null for you</summary>
    private static string? Penisless(BodyRead b, string? who) =>
        b.Penis == false ? who == null ? Words.YouNoPenis : Words.NoPenis(who) : null;

    /// <summary>slappy needs shaft bones or a pussy for a hand</summary>
    private static string? Shaftless(BodyRead b, string? who) =>
        b.Read && b.Shaft == false && !b.Fingered ? who == null ? Words.YouNoShaft : Words.NoShaft(who) : null;

    /// <summary>the rows that light this button</summary>
    private static List<NowRow> Going(DpsLetter l, bool receive, IReadOnlyList<NowRow> rows) =>
        rows.Where(r => r.Dps is { } d && d.Letter == l && (d.OnYourself || d.Giving == !receive)).ToList();

    private static string LetterLine(DpsLetter l, bool receive, bool running, Person? target, BodyRead targetBody, BodyRead selfBody,
        IReadOnlyList<NowRow> rows, string? why, float width)
    {
        if (running)
        {
            var going = Going(l, receive, rows);
            var row = going.FirstOrDefault(r => target != null && r.Who?.Actor == target.Actor) ?? going.FirstOrDefault();
            if (row?.Dps is { } run)
            {
                var (b, a) = Words.DpsStopParts(run);
                return run.OnYourself ? b + a : Words.NamePhrase(b, row.Who?.First ?? "", a, width, out _);
            }
        }
        if (why != null && why != Words.TargetFirst) return why;
        if (target == null) return l is DpsLetter.L or DpsLetter.R ? Words.DpsSelf(l, selfBody) : Words.TargetFirst;
        var (before, after) = Words.DpsPhrase(l, receive, receive ? selfBody : targetBody);
        return Words.NamePhrase(before, target.First, after, width, out _);
    }

    /// <summary>Why greys it and is its tooltip, Tip is the tooltip of a usable one</summary>
    public sealed record MenuItem(string Text, string? Why, Action Run, bool Separator = false)
    {
        public string? Tip { get; init; }
    }

    /// <summary>
    /// with nobody targeted the menu still lists everything, greyed, so you can see what a target would
    /// give you
    /// </summary>
    public List<MenuItem> MenuItems(DpsLetter l, IReadOnlyList<NowRow> rows, Person? target, BodyRead targetBody, BodyRead selfBody,
        bool targetsSelf = false)
    {
        var items = new List<MenuItem>();
        // hands on your target's, or on your own with nobody targeted
        if (l == DpsLetter.T && slappy.HasGrabTits)
            items.Add(new MenuItem(slappy.GrabbingTits ? Words.LetGoOfTits : Words.GrabTits,
                slappy.SelfLalafell ? Words.Lalafell : null, () => slappy.ToggleGrabTits()));
        var hands = l is DpsLetter.L or DpsLetter.R;
        var lalafell = slappy.SelfLalafell;
        var taps = hands && CanTap(l);
        if (hands)
        {
            var own = rows.FirstOrDefault(r => r.Dps is { OnYourself: true } d && d.Letter == l);
            var why = lalafell ? Words.Lalafell : target != null ? Words.ClearTargetFirst
                : own != null ? null : Refusal(l, true, false, null, default, selfBody, false);
            // on your own penis the hand strokes or taps it
            var onPenis = taps && selfBody.Read && selfBody.Penis == true;
            if (!onPenis)
                items.Add(new MenuItem(own?.Dps is { } ownRun ? Words.DpsStop(ownRun, "") : Words.DpsSelf(l, selfBody), why, () => slappy.DpsStart(l, true)));
            else
                foreach (var tap in new[] { false, true })
                {
                    var stops = own?.Dps is { } run && run.Pat == tap;
                    var text = stops ? Words.DpsStop(own!.Dps!, "") : tap ? Words.TapSelf : Words.DpsSelf(l, selfBody);
                    items.Add(new MenuItem(text, why, MotionRun(l, tap, running: own != null, stops, () => slappy.DpsStart(l, true))) { Tip = tap ? Words.TapTip : null });
                }
        }
        var selfItems = items.Count;
        if (target == null && targetsSelf && hands) return items;
        var ass = l is DpsLetter.M or DpsLetter.L or DpsLetter.R && slappy.HasAssVariant;
        foreach (var receive in new[] { true, false })
        foreach (var onAss in ass ? new[] { false, true } : new[] { false })
        {
            if (target == null)
            {
                // nobody targeted, so the neutral words
                var body = receive ? selfBody : default;
                var (b, a) = onAss ? Words.DpsAssPhrase(l, receive) : Words.DpsPhrase(l, receive, body);
                var why = Refusal(l, receive, onAss, Words.YourTarget, default, selfBody, lalafell) ?? Words.TargetFirst;
                items.Add(new MenuItem(Words.TargetPhrase(b, a), why, () => { }, Separator: hands && items.Count == selfItems));
                if (taps && !receive && !onAss)
                {
                    var (tb, ta) = Words.TapPhrase;
                    items.Add(new MenuItem(Words.TargetPhrase(tb, ta), why, () => { }));
                }
                continue;
            }
            var name = target.First;
            var acted = receive ? selfBody : targetBody;
            var whyNot = Refusal(l, receive, onAss, name, targetBody, selfBody, lalafell);
            // your hand on their penis strokes it or taps it, theirs on you is their choice
            var handjob = taps && !receive && !onAss && acted.Read && !acted.Fingered;
            foreach (var tap in handjob ? new[] { false, true } : new[] { false })
                items.Add(Item(l, receive, onAss, rows, whyNot, () =>
                {
                    var (b, a) = tap ? Words.TapPhrase : onAss ? Words.DpsAssPhrase(l, receive) : Words.DpsPhrase(l, receive, acted);
                    return Words.NamePhrase(b, name, a, MenuRoom, out _);
                }, handjob ? tap : null));
        }
        return items;
    }

    /// <summary>this slappy lets your hand tap a soft penis: it has the setting for it</summary>
    private bool CanTap(DpsLetter l) => slappy.HasSetting($"HandStrokes[{Hand(l)}].Motion");

    private static int Hand(DpsLetter l) => l == DpsLetter.R ? 1 : 0;

    /// <summary>
    /// the hand's way on a penis as slappy's part picker writes it (1 stroke, 2 tap), then it starts. while it runs,
    /// the other item only switches over and the same one stops it
    /// </summary>
    private Action MotionRun(DpsLetter l, bool tap, bool running, bool stops, Action start) => () =>
    {
        if (!stops) slappy.SetSetting($"HandStrokes[{Hand(l)}].Motion", tap ? 2 : 1);
        if (!running || stops) start();
    };

    /// <summary>"Stop ..." while exactly that is running. tap is null where the hand's way on a penis doesn't matter</summary>
    private MenuItem Item(DpsLetter l, bool receive, bool ass, IReadOnlyList<NowRow> rows, string? why, Func<string> phrase, bool? tap = null)
    {
        var row = rows.FirstOrDefault(r => r.Dps is { OnYourself: false } d && d.Letter == l && d.Giving == !receive && d.Ass == ass);
        void Start()
        {
            if (l is DpsLetter.M or DpsLetter.L or DpsLetter.R && slappy.HasAssVariant) slappy.DpsStart(l, receive, ass);
            else slappy.DpsStart(l, receive);
        }
        if (tap is { } t)
        {
            var stops = row?.Dps is { } r && r.Pat == t;
            if (stops)
            {
                var (sb, sa) = Words.DpsStopParts(row!.Dps!);
                return new MenuItem(Words.NamePhrase(sb, row.Who?.First ?? "", sa, MenuRoom, out _), null, MotionRun(l, t, true, true, Start));
            }
            return new MenuItem(phrase(), row != null ? null : why, MotionRun(l, t, row != null, false, Start)) { Tip = t ? Words.TapTip : null };
        }
        if (row?.Dps is { } run)
        {
            var (b, a) = Words.DpsStopParts(run);
            return new MenuItem(Words.NamePhrase(b, row.Who?.First ?? "", a, MenuRoom, out _), null, () => slappy.DpsStart(l, receive, ass));
        }
        return new MenuItem(phrase(), why, Start);
    }

    public static float MenuRoom => 400 * S;

    private void LetterMenu(IReadOnlyList<NowRow> rows, Person? target, BodyRead targetBody, BodyRead selfBody)
    {
        if (openMenu) { ImGui.OpenPopup("##lettermenu"); openMenu = false; }
        using var popup = ImRaii.Popup("##lettermenu");
        if (!popup) return;
        Gui.TxtDim(Words.MenuHeading(menuLetter));
        foreach (var (item, i) in MenuItems(menuLetter, rows, target, targetBody, selfBody, slappy.TargetsSelf).Select((x, i) => (x, i)))
        {
            using var id = ImRaii.PushId(i);
            if (item.Separator) ImGui.Separator();
            if (ImGui.Selectable(item.Text, false, !NoTarget.Ready(item.Why) ? ImGuiSelectableFlags.Disabled : ImGuiSelectableFlags.None))
                if (item.Why == null && !DryRun) item.Run();
            if (item.Why != null) Tip(item.Why);
            else if (item.Tip != null) Tip(item.Tip);
        }
        // click to copy, for a macro or hotbar
        ImGui.Separator();
        var command = Command(menuLetter, config.DpsReceive);
        if (ImGui.Selectable(Words.CopyCommand(command)) && !DryRun) ImGui.SetClipboardText(command);
        Tip(Words.CopyCommandTip);
        Fit.Check(Words.CopyCommand(command), MenuRoom);
    }

    public static string Command(DpsLetter l, bool receive) => $"/slappy {(receive ? "bot" : "top")} " + l switch
    {
        DpsLetter.P => "pussy",
        DpsLetter.A => "butthole",
        DpsLetter.M => "mouth",
        DpsLetter.T => "tits",
        DpsLetter.L => "lhand",
        _ => "rhand",
    };

    /// <summary>every text that can show with nobody targeted</summary>
    public IEnumerable<string> NoTargetTexts()
    {
        var bodies = new[] { new BodyRead(false, null, false, false), new BodyRead(true, true, false, false), new BodyRead(true, false, true, true) };
        foreach (var l in Letters)
            foreach (var self in bodies)
            {
                foreach (var targetsSelf in new[] { false, true })
                    foreach (var item in MenuItems(l, Array.Empty<NowRow>(), null, default, self, targetsSelf))
                        yield return item.Text;
                foreach (var receive in new[] { true, false })
                {
                    yield return LetterLine(l, receive, false, null, default, self, Array.Empty<NowRow>(), null, 9999);
                    var (b, a) = Words.DpsPhrase(l, receive, self);
                    yield return Words.NamePhrase(b, "", a);
                    yield return Words.NamePhrase(b, "", a, 9999, out _);
                    var (ab, aa) = Words.DpsAssPhrase(l, receive);
                    yield return Words.NamePhrase(ab, "", aa);
                    var (sb, sa) = Words.DpsStopParts(new DpsRun(l, !receive, false, false, false, true));
                    yield return Words.NamePhrase(sb, "", sa);
                    yield return Words.TargetPhrase(b, a);
                    var (nb, na) = Words.DpsPhrase(l, receive, default);
                    yield return Words.TargetPhrase(nb, na);
                    yield return Words.TargetPhrase(ab, aa);
                }
            }
        yield return Words.TargetFirst;
    }

    private void ClimaxTogether(bool off, Person? target, float size)
    {
        var pair = target != null && slappy.IsPair(target.Actor);
        var lit = target != null && slappy.InClimaxGroup(target.Actor);
        if (Button("##climaxtogether", Glyph.ForClimaxTogether, null, new Vector2(size, size), lit, !off && (pair || lit || (target == null && !NoTarget.Greys)), accent: T.Heart))
            if ((pair || lit) && !DryRun) slappy.ToggleClimaxGroup();
        var grouped = DryRun ? 2 : slappy.ClimaxGroupAdded;
        Tip(Words.ClimaxTogether + "\n" + (pair || lit ? Words.ClimaxTogetherTip(target!.First) : Words.ClimaxTogetherNeedsPair) +
            (grouped > 0 ? "\n" + Words.ClimaxGroupClearTip : ""));
        // slappy's "Clear group" (OptionsWindow.cs:345), as /slappy group clear
        if (!off && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) ImGui.OpenPopup("##groupmenu");
        using var popup = ImRaii.Popup("##groupmenu");
        if (!popup) return;
        using (ImRaii.Disabled(grouped == 0))
            if (ImGui.Selectable(Words.ClimaxGroupClear(grouped)) && grouped > 0 && !DryRun) slappy.ClearClimaxGroup();
        Tip(grouped == 0 ? Words.ClimaxGroupEmpty : Words.ClimaxGroupClearWho);
    }

    /// <summary>both words show, the picked one is lit</summary>
    private static bool Pill(bool receive, bool enabled, float half)
    {
        var draw = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(half * 2, H);
        var clicked = ImGui.InvisibleButton("##pill", size);
        var hovered = ImGui.IsItemHovered() && enabled;
        var rounding = H / 2;
        var fill = T.LitFill(receive ? T.Receive : T.Give);
        if (T.Round)
        {
            var well = T.Well;
            draw.AddRectFilled(p, p + size, Theme.U32(enabled ? well : Theme.Faded(well, 0.5f)), rounding);
            var other = receive ? p : p + new Vector2(half, 0);
            if (hovered) draw.AddRectFilled(other + new Vector2(2 * S), other + new Vector2(half, H) - new Vector2(2 * S), Theme.U32(T.WellHover), rounding);
            var litFrom = (receive ? p + new Vector2(half, 0) : p) + new Vector2(2 * S);
            var litTo = litFrom + new Vector2(half - 4 * S, H - 4 * S);
            draw.AddRectFilled(litFrom, litTo, Theme.U32(enabled ? fill : Theme.Faded(fill, 0.5f)), rounding);
            draw.AddRect(p, p + size, Theme.U32(T.Edge), rounding, ImDrawFlags.None, 1 * S);
        }
        else
        {
            var bg = hovered ? T.ButtonHover : T.ButtonBg;
            if (!enabled) bg = Theme.Faded(bg, 0.5f);
            draw.AddRectFilled(p, p + size, Theme.U32(bg), rounding);
            var litFrom = receive ? p + new Vector2(half, 0) : p;
            var litTo = litFrom + new Vector2(half, H);
            var corners = receive ? ImDrawFlags.RoundCornersRight : ImDrawFlags.RoundCornersLeft;
            draw.AddRectFilled(litFrom, litTo, Theme.U32(enabled ? fill : Theme.Faded(fill, 0.5f)), rounding, corners);
            draw.AddRect(litFrom, litTo, Theme.U32(T.LitRing), rounding, corners, 2 * S);
        }
        for (var i = 0; i < 2; i++)
        {
            var word = i == 0 ? Words.Give : Words.Receive;
            var on = (i == 1) == receive;
            var ws = ImGui.CalcTextSize(word);
            var colour = Theme.U32(!enabled ? (T.Round ? T.TextOff : T.TextDim) : on ? (T.Round ? T.OnFill : T.Text) : T.TextDim);
            draw.AddText(p + new Vector2(i * half + (half - ws.X) / 2, (H - ws.Y) / 2), colour, word);
        }
        return clicked && enabled;
    }

    public static void MeasureMenu()
    {
        Fit.CheckWrapped(Words.ClimaxGroupClearWho, 320 * S, 3);
        Fit.CheckWrapped(Words.ClimaxGroupEmpty, 320 * S, 1);
        Fit.CheckWrapped(Words.SpeedGposeTip + "\n" + Words.SpeedTip, 320 * S, 3);
        Fit.CheckWrapped(Words.DepthNow(123.4f), 320 * S, 1);
        Fit.CheckWrapped(Words.TapTip, 320 * S, 2);
        Fit.CheckWrapped(Words.TapRateTip + "\n" + Words.RightClickBack(SettingsDrawer.Show(Words.PerMinute, 200)), 320 * S, 3);
        Fit.CheckWrapped(Words.TheyTapRate("Alexandrine"), 320 * S, 1);
        const string who = "Alexandrine";
        Fit.Check(Words.TapSelf, MenuRoom);
        var (tapB, tapA) = Words.TapPhrase;
        Fit.Phrase(tapB, who, tapA, MenuRoom, out _);
        Fit.Check(Words.TargetPhrase(tapB, tapA), MenuRoom);
        foreach (var l in new[] { DpsLetter.L, DpsLetter.R })
        foreach (var giving in new[] { true, false })
        {
            var (pb, pa) = Words.DpsStopParts(new DpsRun(l, giving, false, false, false, false, true));
            Fit.Phrase(pb, who, pa, MenuRoom, out _);
            Fit.Check(Words.DpsStop(new DpsRun(l, giving, true, false, false, false, true), ""), MenuRoom);
        }
        foreach (var l in Letters)
        {
            Fit.Check(Words.MenuHeading(l), MenuRoom);
            foreach (var receive in new[] { true, false })
            {
                foreach (var body in new[] { new BodyRead(false, null, false, false), new BodyRead(true, true, false, false), new BodyRead(true, false, true, true) })
                {
                    var (b, a) = Words.DpsPhrase(l, receive, body);
                    Fit.Phrase(b, who, a, MenuRoom, out _);
                }
                if (l is DpsLetter.M or DpsLetter.L or DpsLetter.R)
                {
                    var (b, a) = Words.DpsAssPhrase(l, receive);
                    Fit.Phrase(b, who, a, MenuRoom, out _);
                    var (sb, sa) = Words.DpsStopParts(new DpsRun(l, !receive, false, false, false, true));
                    Fit.Phrase(sb, who, sa, MenuRoom, out _);
                }
            }
        }
        Fit.Check(Words.ClearTargetFirst, MenuRoom);
        Fit.Check(Words.TargetFirst, MenuRoom);
        foreach (var l in Letters)
        foreach (var receive in new[] { true, false })
        {
            foreach (var body in new[] { default, new BodyRead(true, true, false, false), new BodyRead(true, false, true, true) })
            {
                var (b, a) = Words.DpsPhrase(l, receive, body);
                Fit.Check(Words.TargetPhrase(b, a), MenuRoom);
            }
            var (ab, aa) = Words.DpsAssPhrase(l, receive);
            Fit.Check(Words.TargetPhrase(ab, aa), MenuRoom);
        }
    }
}
