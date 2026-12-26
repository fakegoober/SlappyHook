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

public sealed partial class MainWindow
{
    /// <summary>for docking the dps settings next to it</summary>
    public Vector2 WindowPos { get; private set; }
    public int DrawnFrame { get; private set; } = -1;

    private void DrawTabs()
    {
        var frame = ImGui.GetFrameCount();
        var snap = lastFrame < frame - 1;
        lastFrame = DrawnFrame = frame;
        WindowPos = ImGui.GetWindowPos();
        BoxOn = config.BoxMode;
        var t = shape.Step(config.CompactActions ? 100 : 0, snap) / 100;
        var here = 1 - dpsAway.Step(!AdultOn || config.HideDpsInMain && DpsButtonsElsewhere() ? 100 : 0, snap) / 100;
        var letters = LettersH(t);
        var moving = ActionsHeight(false) + (ActionsHeight(true) - ActionsHeight(false)) * t + (letters + dpsRest) * here;

        var top = ImGui.GetCursorPos();
        ImGui.SetCursorPos(top + new Vector2(ContentW - H, (TabH - H) / 2));
        if (Icon("##layout", config.CompactActions ? FontAwesomeIcon.ExpandAlt : FontAwesomeIcon.CompressAlt,
                (config.CompactActions ? Words.MakeBigger : Words.MakeSmaller) + (SavedExtra != Vector2.Zero ? "\n" + Words.SmallestSize : "")))
        {
            config.CompactActions = !config.CompactActions;
            config.Save();
        }
        // right click puts it back to its own size
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) SaveExtra(Vector2.Zero);
        LayoutRect = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        Ui.Tutorial.Mark("size", LayoutRect.Min, LayoutRect.Max);
#if !SELFTEST
        Tutorial?.Offer();
#endif
        ImGui.SetCursorPos(top);
        Tabs(ContentW - H - Gap);
        var bodyTop = ImGui.GetCursorPosY();
        bodyTopWas = bodyTop;
        if (tab == 1)
        {
            // opened just now, so start from where it is
            if (tabDrawn != 1) StepSettingsSize(snap);
            Settings.Draw(InnerW, settingsH);
        }
        else
        {
            Settings.EndSyncDebug();
            PadIn();
            left = ImGui.GetCursorPosX();
            SlappyTab(t, snap, here);
            PadOut();
            // the dps card may only have been measured just now
            moving = ActionsHeight(false) + (ActionsHeight(true) - ActionsHeight(false)) * t + (letters + dpsRest) * here;
            restH = ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y - bodyTop - moving;
        }
        SizeGrip();
        RecordContent();
        // the window takes a new size one frame late, so skip the frames after a switch
        var now = ImGui.GetFrameCount();
        if (tabDrawn != tab || ImGui.IsWindowAppearing() || drawnAt != now - 1) switchedAt = now;
        drawnAt = now;
        if (now - switchedAt >= 2) SizesDrawn.Add((tab, ImGui.GetWindowSize()));
        tabDrawn = tab;
        SlappyTabHeight = restH + moving;
        // last, so this frame and the next window width agree
        shapeT = t;
        if (!MeasureCatalogueNext) return;
        MeasureCatalogueNext = false;
        MeasureTexts();
    }

    /// <summary>here is how much of the dps card shows, 0 is hidden</summary>
    private void SlappyTab(float t, bool snap, float here)
    {
        var w = InnerW;
        var off = !slappy.Enabled;
        // sample rows during the tutorial, so there's something to see
        var rows = TestNoRows ? Array.Empty<NowRow>() : Tutorial?.ShowsMain == true ? DemoRows : slappy.Now();
        var small = t >= 0.5f;
        var grouped = config.ActionsGrouped;
        // dragged height goes to the squares first, then half to the dps buttons, the rest to the pairs and right now
        var leftover = extraH;
        float boxGrow = 0;
        if (grouped && (BoxOn || small))
        {
            var least = OriginalBoxOf(small);
            var widthSide = (w - CardPad * 2 - CardGap - (TogetherShown.Length + FunActions.Length - 2) * TileGap) / (TogetherShown.Length + FunActions.Length);
            var side = Math.Clamp(MathF.Min(widthSide, least + extraH), least, MathF.Max(least, 160 * S));
            boxGrow = side - least;
            leftover = MathF.Max(0, extraH - boxGrow);
        }
        var dpsShown = here > 0.5f && !slappy.SelfLalafell;
        originalDpsGrow = config.DpsTwoRows && dpsShown && !small ? MathF.Min(leftover / 2, 2 * 26 * S) : 0;
        var rest = leftover - originalDpsGrow;
        var syncMore = Sync.ListUses(rest);
        var nowMore = MathF.Max(0, rest - syncMore);

        // in your order, the footer stays last
        foreach (var part in Configuration.Order(config.MainOrder))
        {
            var from = ImGui.GetCursorScreenPos();
            switch (part)
            {
                case "now":
                    NowCard(w, off, rows, snap, bigStop: config.BigStop && !small, nowMore);
                    MarkPart("now", from, w);
                    break;
                case "actions":
                    if (grouped) SideBySide(w, off, rows, boxGrow, small);
                    else ActionsCard(t, w, off, rows);
                    MarkPart("actions", from, w);
                    break;
                case "dps":
                    if (here <= 0) break;
                    DpsCard(t, w, off, rows, here);
                    MarkPart("dps", from, w);
                    break;
                case "sync":
                    BeginCard(T.Sync, w);
                    Sync.ListExtra = syncMore;
                    Sync.Card(left, w, off, 0, heading: false);
                    EndCard();
                    MarkPart("sync", from, w);
                    break;
            }
        }
        Footer(off, w);
    }

    private void ActionsCard(float t, float w, bool off, IReadOnlyList<NowRow> rows)
    {
        BeginCard(T.Together, w);
        var at = ImGui.GetCursorPos();
        var h = Between(ActionsHeight(false), ActionsHeight(true), t);
        // one form at a time, so names and icons never overlap
        var small = t >= 0.5f;
        var clip = ImGui.GetCursorScreenPos();
        ImGui.PushClipRect(clip - new Vector2(CardPad, 2 * S), clip + new Vector2(w + CardPad, h + 2 * S), true);
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * Math.Clamp(MathF.Abs(t * 2 - 1), 0.02f, 1));
        Actions(at, w, off, rows, small);
        ImGui.PopStyleVar();
        ImGui.PopClipRect();
        ImGui.SetCursorPos(at + new Vector2(0, h + ImGui.GetStyle().ItemSpacing.Y));
        EndCard();
    }

    /// <summary>stop all sits small in the heading, or big on the right</summary>
    private void NowCard(float w, bool off, IReadOnlyList<NowRow> rows, bool snap, bool bigStop, float more)
    {
        BeginCard(T.Now, w);
        if (!bigStop)
        {
            NowRows(rows, off, w, snap, more: more);
            EndCard();
            return;
        }
        var top = ImGui.GetCursorPos();
        NowRows(rows, off, w - BigStopW - Gap * 2, snap, bigStop: true, more: more);
        // as tall as the rows or stop all, whichever is taller
        var bottom = MathF.Max(ImGui.GetCursorPosY(), top.Y + BigStopH + ImGui.GetStyle().ItemSpacing.Y);
        ImGui.SetCursorPos(new Vector2(left + w - BigStopW, top.Y));
        BigStop(new Vector2(BigStopW, BigStopH), off);
        ImGui.SetCursorPos(new Vector2(left, bottom));
        EndCard();
    }

    /// <summary>opening settings starts from here</summary>
    private int tabDrawn = -1;
    private int switchedAt, drawnAt;

    /// <summary>uncovered from the top, what's below follows its edge</summary>
    private unsafe void DpsCard(float t, float w, bool off, IReadOnlyList<NowRow> rows, float here)
    {
        var letters = LettersH(t);
        var part = here < 1;
        var at = ImGui.GetCursorPos();
        var from = ImGui.GetCursorScreenPos();
        var reached = ImGuiP.GetCurrentWindow().Handle->DC.CursorMaxPos;
        if (part) ImGui.PushClipRect(from - new Vector2(CardPad, 0), from + new Vector2(w + CardPad, (letters + dpsRest) * here), true);
        BeginCard(T.Dps, w);
        if (slappy.SelfLalafell) RowText(Words.Lalafell, dim: true);
        else
        {
            var open = DpsOpen();
            dpsRow.Draw(left, w, off, rows, LetterWant(t), square: DpsSquare(), original: OriginalDps = config.DpsTwoRows, end:
                new DpsRow.EndButton(FontAwesomeIcon.SlidersH, DebugMode.Tip(open ? Words.CloseDpsSettings : Words.OpenDpsSettings), open, ToggleDps,
                    () => { if (DebugMode.Clicked()) openDebug(DebugTarget.Dps); }));
        }
        EndCard();
        dpsRest = ImGui.GetCursorPosY() - at.Y - letters;
        if (!part) return;
        ImGui.PopClipRect();
        // the hidden part takes no room
        var tall = (letters + dpsRest) * here;
        ImGuiP.GetCurrentWindow().Handle->DC.CursorMaxPos = new Vector2(MathF.Max(reached.X, from.X + w), MathF.Max(reached.Y, from.Y + tall));
        ImGui.SetCursorPos(at + new Vector2(0, tall));
    }

    /// <summary>for the self test</summary>
    public Vector2 OriginalBoxSize { get; private set; }
    public bool OriginalSquare => MathF.Abs(OriginalBoxSize.X - OriginalBoxSize.Y) < 1.5f;

    private static float BigStopW => MathF.Max(110 * S, Fit.Width(Words.StopAll) + 24 * S);
    private static float BigStopH => 70 * S;

    /// <summary>like the one in slappy's own window</summary>
    private void BigStop(Vector2 size, bool off)
    {
        var clicked = Button("##stopall", null, "", size, enabled: !off, danger: true, corner: 6 * S);
        Tip(Words.StopAllTip);
        if (clicked) slappy.StopAll();
        var p = ImGui.GetItemRectMin();
        var draw = ImGui.GetWindowDrawList();
        var ts = ImGui.CalcTextSize(Words.StopAll);
        var iconH = 26 * S;
        var y = p.Y + (size.Y - iconH - 4 * S - ts.Y) / 2;
        var colour = off ? T.TextOff : T.Text;
        CentredIcon(draw, new Vector2(p.X + size.X / 2, y + iconH / 2), FontAwesomeIcon.HandPaper, colour, scale: 1.5f);
        draw.AddText(new Vector2(MathF.Round(p.X + (size.X - ts.X) / 2), MathF.Round(y + iconH + 4 * S)), Theme.U32(colour), Words.StopAll);
        Fit.Inside("big STOP ALL", Words.StopAll, size.X - 12 * S);
    }

    /// <summary>
    /// decided at the window's own width, so dragging it wider makes the boxes bigger instead of fitting
    /// more in a row
    /// </summary>
    private static (List<SlappyAction[]> Rows, float Each, float[] Heights) BoxGrid(SlappyAction[] group, float w)
    {
        // the window is made wide enough for this
        var each = (w - (group.Length - 1) * TileGap) / group.Length;
        var two = group.Any(a => BoxLines(Words.Label(a), each).Length > 1);
        return (new List<SlappyAction[]> { group }, each, new[] { BoxRowH * group.Max(ScaleOf) + (two ? ImGui.GetTextLineHeight() : 0) });
    }

    private static float GridHeight(float[] heights) => heights.Sum() + (heights.Length - 1) * TileGap;

    /// <summary>both as tall as the taller one</summary>
    private void SideBySide(float w, bool off, IReadOnlyList<NowRow> rows, float grow, bool small = false)
    {
        // every box is the same width
        var inner = w - CardPad * 2 - CardGap;
        int nT = TogetherShown.Length, nF = FunActions.Length;
        var each = (inner - (nT + nF - 2) * TileGap) / (nT + nF);
        var wT = MathF.Round(nT * each + (nT - 1) * TileGap);
        var wF = inner - wT;
        var gT = BoxGrid(TogetherShown, wT);
        var gF = BoxGrid(FunActions, wF);
        // squares as big as both the width and the height allow, up to 160
        if (!small && !BoxOn)
        {
            SideBySideBars(off, rows, (T.Together, Words.Together, wT, TogetherShown), (T.Fun, Words.Fun, wF, FunActions));
            return;
        }
        var least = OriginalBoxOf(small);
        var tall = least + grow;
        var side = Math.Clamp(MathF.Min(MathF.Min(gT.Each, gF.Each), tall), least, MathF.Max(least, 160 * S));
        OriginalBoxSize = new Vector2(side, side);
        var top = ImGui.GetCursorScreenPos();
        var keep = left;
        float bottom = 0;
        foreach (var (accent, heading, width, grid, x) in new[]
                 {
                     (T.Together, Words.Together, wT, gT, top.X),
                     (T.Fun, Words.Fun, wF, gF, top.X + wT + CardPad * 2 + CardGap),
                 })
        {
            ImGui.SetCursorScreenPos(new Vector2(x, top.Y));
            left = ImGui.GetCursorPosX();
            // a group, so new lines start at this card
            ImGui.BeginGroup();
            BeginCard(accent, width);
            if (!small) Heading(heading, accent);
            var at = ImGui.GetCursorPos();
            var row = grid.Rows[0];
            // quarter steps, so dragging doesn't build lots of fonts
            var grown = MathF.Max(1, MathF.Floor(side / least * 4) / 4);
            var inset = (width - row.Length * side - (row.Length - 1) * TileGap) / 2;
            var y = at.Y + MathF.Round((tall - side) / 2);
            for (var i = 0; i < row.Length; i++)
                ActionTile(row[i], new Vector2(MathF.Round(at.X + inset + i * (side + TileGap)), y), new Vector2(side, side), small, off, rows, box: !small,
                    iconScale: ScaleOf(row[i]) * grown);
            ImGui.SetCursorPos(new Vector2(at.X, at.Y + tall + ImGui.GetStyle().ItemSpacing.Y));
            EndCard();
            bottom = MathF.Max(bottom, ImGui.GetCursorScreenPos().Y);
            ImGui.EndGroup();
        }
        left = keep;
        ImGui.SetCursorScreenPos(new Vector2(top.X, bottom));
        ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorScreenPos(new Vector2(top.X, bottom));
    }

    /// <summary>up to three in a row, both cards as tall as the taller one</summary>
    private void SideBySideBars(bool off, IReadOnlyList<NowRow> rows, params (Accent Accent, string Heading, float Width, SlappyAction[] Group)[] cards)
    {
        (List<SlappyAction[]> Rows, float Each, float[] Heights) Layout(SlappyAction[] group, float w)
        {
            for (var n = Math.Min(3, group.Length); ; n--)
            {
                var spread = Ui.Layout.Spread(group, n);
                var longest = spread.Max(r => r.Length);
                var each = (w - (longest - 1) * TileGap) / longest;
                var fits = spread.All(r => r.All(a => FlatTileNeed(Words.Label(a), ScaleOf(a)) <= each + 0.5f));
                if (!fits && n > 1) continue;
                return (spread, each, spread.Select(r => NameRowH * RowScale(r)).ToArray());
            }
        }
        var layouts = cards.Select(c => Layout(c.Group, c.Width)).ToArray();
        var tall = layouts.Max(l => GridHeight(l.Heights));
        var top = ImGui.GetCursorScreenPos();
        var keep = left;
        float bottom = 0;
        var x = top.X;
        for (var k = 0; k < cards.Length; k++)
        {
            var (accent, heading, width, _) = cards[k];
            var (grid, each, heights) = layouts[k];
            ImGui.SetCursorScreenPos(new Vector2(x, top.Y));
            left = ImGui.GetCursorPosX();
            ImGui.BeginGroup();
            BeginCard(accent, width);
            Heading(heading, accent);
            var at = ImGui.GetCursorPos();
            var y = at.Y;
            var longest = grid.Max(r => r.Length);
            for (var r = 0; r < grid.Count; r++)
            {
                var row = grid[r];
                var inset = (longest - row.Length) * (each + TileGap) / 2;
                for (var i = 0; i < row.Length; i++)
                    ActionTile(row[i], new Vector2(at.X + inset + i * (each + TileGap), y), new Vector2(each, heights[r]), false, off, rows, box: false);
                y += heights[r] + TileGap;
            }
            ImGui.SetCursorPos(new Vector2(at.X, at.Y + tall + ImGui.GetStyle().ItemSpacing.Y));
            EndCard();
            bottom = MathF.Max(bottom, ImGui.GetCursorScreenPos().Y);
            ImGui.EndGroup();
            x += width + CardPad * 2 + CardGap;
        }
        left = keep;
        ImGui.SetCursorScreenPos(new Vector2(top.X, bottom));
        ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorScreenPos(new Vector2(top.X, bottom));
    }

    /// <summary>the same button on the quick bar. quiet: a click does nothing</summary>
    public void QuickTile(SlappyAction a, Vector2 at, Vector2 size, bool off, IReadOnlyList<NowRow> rows, float iconScale, bool quiet) =>
        ActionTile(a, at, size, true, off, rows, false, iconScale, onBar: true, quiet);

    /// <summary>click does it, right click opens its window</summary>
    private void ActionTile(SlappyAction a, Vector2 at, Vector2 size, bool small, bool off, IReadOnlyList<NowRow> rows, bool box, float iconScale = 0,
        bool onBar = false, bool quiet = false)
    {
        var target = slappy.Target;
        ImGui.SetCursorPos(at);
        var (lit, why) = StateOf(a, rows);
        var kind = WindowOf(a);
        var window = kind is { } k ? WindowFor(k) : ActionWindowFor(a);
        // in gpose these are put between two characters in their windows, the command does nothing there
        var posed = window != null && slappy.InGpose && a is SlappyAction.Carry or SlappyAction.HoldHands or SlappyAction.Leash or SlappyAction.Balloon;
        if (posed) why = null;
        var held = kind != null && DebugMode.Held;
        var clicked = FlatTile($"##act{a}", ActionIcon(a), small ? null : Words.Label(a), size, lit, !off && NoTarget.Ready(why),
            FunActions.Contains(a) ? T.Fun : T.Together, iconScale > 0 ? iconScale : ScaleOf(a), box: box);
        // for the action tutorial
        if (!onBar) Tutorial.Mark("act" + a, ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (window != null && !off && !quiet && ImGui.IsItemHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) ToggleWindow(window);
        var tip = held ? Words.DebugClickTip : posed ? Words.GposeOpensWindow : (why ?? Words.ActionTip(a, target?.First, lit)) + (window != null ? "\n" + Words.RightClickWindow : "");
        Tip(small ? Words.Label(a) + "\n" + tip : tip);
        if (quiet) return;
        if (kind is { } d && DebugMode.Clicked()) openDebug(d);
        else if (clicked && posed && !held && !window!.IsOpen) ToggleWindow(window);
        else if (clicked && why == null && !held) slappy.Run(a);
    }

    private void Actions(Vector2 at, float w, bool off, IReadOnlyList<NowRow> rows, bool small)
    {
        var target = slappy.Target;
        var y = at.Y;
        var (layoutRows, each, heights) = ActionLayout(small, w);
        for (var r = 0; r < layoutRows.Count; r++)
        {
            var row = layoutRows[r];
            var rowH = heights[r];
            var longest = layoutRows.Max(x => x.Length);
            var inset = (longest - row.Length) * (each + TileGap) / 2;
            for (var i = 0; i < row.Length; i++)
            {
                ActionTile(row[i], new Vector2(at.X + inset + i * (each + TileGap), y), new Vector2(each, rowH), small, off, rows, !small && BoxOn,
                    small ? rowH / IconRowH : ScaleOf(row[i]));
            }
            y += rowH + TileGap;
        }
    }

    private static float StopH => 20 * S;
#if SELFTEST
    private static readonly HashSet<string> stopLogged = new();
#endif
    private static float StopW => MathF.Max(88 * S, Fit.Width(Words.StopAll) + 16 * S);

    /// <summary>more is the height it may take from dragging</summary>
    private void NowRows(IReadOnlyList<NowRow> rows, bool off, float w, bool snap, bool bigStop = false, float more = 0)
    {
        if (bigStop)
        {
            // here stop all is the big button on the right
            Heading(Words.RightNow, T.Now);
            if (rows.Count == 0)
            {
                ImGui.SameLine(0, Gap * 2);
                RowText(Words.NothingGoingOn, dim: true);
                Tip(Words.NothingHint);
            }
        }
        else NowHeading(rows.Count == 0 ? Words.NothingGoingOn : null, Words.NothingHint, off, left, w, slappy);
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var most = 136 * S + more;
        // a running hand or mouth has its speed on a second line
        var rates = rows.Select(r => off ? null : slappy.Rate(r)).ToList();
        var tall = rows.Count * H + rates.Count(r => r != null) * (ImGui.GetFrameHeight() + spacing) + (rows.Count - 1) * spacing;
        // the list's own gap counts too
        var want = rows.Count == 0 ? (more > spacing + 1 ? more - spacing : 0) : MathF.Max(MathF.Min(tall, most), more);
        var h = nowHeight.Step(want, snap || dragFrom != default || wider.Moving || taller.Moving);
        if (h < 1) return;
        // the scrollbar is in the card's margin, so rows keep their width
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, MathF.Max(6 * S, CardPad - 2 * S));
        var keep = left;
        var wide = w + CardPad;
        var scrolls = !nowHeight.Moving && tall > most;
        // without cards there's no margin, so leave room for it
        var inner = scrolls ? MathF.Min(w, wide - ImGui.GetStyle().ScrollbarSize - 2 * S) : w;
        ImGui.SetCursorPosX(left);
        using (var list = ImRaii.Child("##now", new Vector2(wide, MathF.Round(h)), false,
                   scrolls ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar))
        {
            if (list)
            {
                left = 0;
                for (var i = 0; i < rows.Count; i++)
                {
                    using var id = ImRaii.PushId(i);
                    NowLine(rows[i], off, inner);
                    if (rates[i] is not { } rate) continue;
                    ImGui.SetCursorPosX(left + RowIconWidth);
                    // the wheel scrolls the list once it's long
                    DpsRow.RateBar(slappy, rows[i], rate, inner - RowIconWidth, dpsRow.DryRun, wheel: !scrolls);
                }
            }
        }
        left = keep;
        ImGui.PopStyleVar();
    }

    /// <summary>the dps settings draw the same line</summary>
    public static void NowHeading(string? word, string? wordTip, bool off, float left, float w, ISlappy slappy, bool dry = false)
    {
        Heading(Words.RightNow, T.Now);
        if (word != null)
        {
            ImGui.SameLine(0, Gap * 2);
            RowText(word, dim: true);
            Tip(wordTip);
        }
        // as far from the right as from the top
        var inset = T.Cards && Gui.InCard ? MathF.Max(0, CardPadY + (H - StopH) / 2 - CardPad) : 0;
        ImGui.SameLine(left + w - StopW - inset);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (H - StopH) / 2);
        if (Button("##stopall", null, Words.StopAll, new Vector2(StopW, StopH), enabled: !off, danger: true) && !dry) slappy.StopAll();
        Tip(Words.StopAllTip);
#if SELFTEST
        if (stopLogged.Add(T.Cards + (Gui.InCard ? "card" : "")))
        {
            var r0 = ImGui.GetItemRectMin(); var r1 = ImGui.GetItemRectMax();
            var win = ImGui.GetWindowPos(); var ws = ImGui.GetWindowSize();
            var lineH = ImGui.GetTextLineHeight();
            Plugin.Log.Information($"SelfTest STOP ALL {(T.Cards ? "Slappy" : "Dalamud")}{(Gui.InCard ? " in card" : "")}: {r1.X - r0.X:0}x{r1.Y - r0.Y:0}, " +
                $"card pad top {CardPadY + (H - StopH) / 2:0} right {CardPad + inset:0}, letters from top {InkMiddle(Words.StopAll, StopH):0} (line box {(StopH - lineH) / 2:0.#}), " +
                $"RIGHT NOW letters from top {InkMiddle(Words.RightNow, H) - (H - StopH) / 2:0}");
        }
#endif
        Fit.CheckWidth("RIGHT NOW + word + STOP ALL", HeadingWidth(Words.RightNow) + (word != null ? Gap * 2 + Fit.Width(word) : 0) + Gap * 2 + StopW + inset, w);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (H - StopH) / 2);
        ImGui.SetCursorPosX(left);
    }

    private void NowLine(NowRow row, bool off, float w)
    {
        ImGui.SetCursorPosX(left);
        var cog = Cog(row.Kind);
        var tools = Buttons(row.Kind);
        var toolsW = tools * H + (tools - 1) * Gap;
        var carried = row.Kind == NowKind.Carry && !row.Asking && !off ? slappy.CarryPlaces().FirstOrDefault(p => p.Who.Actor == row.Who?.Actor && !p.Asking) : null;
        // where else a dps can go
        var spot = "";
        var swaps = row.Kind == NowKind.Dps && !off ? dpsRow.Swaps(row, out spot) : null;
        // what the hands do and how fast
        var modes = row.Kind == NowKind.GrabTits && !off ? slappy.GrabTitsModes : null;
        var modeName = modes is { Count: > 0 } ? modes[Math.Clamp(slappy.GrabTitsMode, 0, modes.Count - 1)] : "";
        var styleName = carried != null ? Styles.CarryName(slappy, carried.Style) : swaps is { Count: > 0 } ? spot : modeName;
        IconText(RowIcon(row.Kind), RowIconWidth, colour: T.Tint(T.Now));
        ImGui.SameLine(0, 0);
        var (before, after) = Words.Row(row);
        var name = row.Name;
        var room = w - RowIconWidth - toolsW - Gap;
        // the style takes what it needs, the name gets the rest
        var styleW = (swaps is { Count: > 0 } || modeName != "") && carried == null ? MathF.Max(SlimNeed(styleName), modes is { Count: > 0 } ? modes.Max(m => SlimNeed(m)) : 0)
            : carried != null ? Math.Clamp(SlimNeed(styleName), 100 * S, MathF.Min(172 * S, room - Fit.Width(before + Fit.ShortestName + after) - Gap * 2)) : 0;
        RowText(Fit.Phrase(before, name, after, room - (styleW > 0 ? styleW + Gap : 0), out var cut));
        var tip = Words.RowTip(row);
        if (cut && (row.Text ?? row.Who?.FullName) is { } whole) tip = tip == null ? whole : whole + "\n" + tip;
        // how deep, where slappy knows it (its depth bar, SettingsWindow.cs:1589)
        if (row.Kind == NowKind.Dps && !dpsRow.DryRun && slappy.DepthCm(row) is { } deep) tip = (tip == null ? "" : tip + "\n") + Words.DepthNow(deep);
        Tip(tip);
        if (carried != null)
        {
            ImGui.SameLine(left + w - toolsW - Gap - styleW);
            if (Slim("##style", styleName, styleW)) ImGui.OpenPopup("##styles");
            Tip(Words.CarryStyleTip);
            using var popup = ImRaii.Popup("##styles");
            if (popup) Styles.CarryMenu(slappy, carried);
        }
        else if (styleW > 0 && modes is { Count: > 0 })
        {
            ImGui.SameLine(left + w - toolsW - Gap - styleW);
            if (Slim("##modes", styleName, styleW)) ImGui.OpenPopup("##grabmodes");
            Tip(Words.GrabTitsModeTip);
            using var popup = ImRaii.Popup("##grabmodes");
            if (popup)
            {
                for (var i = 0; i < modes.Count; i++)
                    if (ImGui.Selectable(modes[i], i == slappy.GrabTitsMode) && !dpsRow.DryRun) slappy.GrabTitsMode = i;
                ImGui.Separator();
                var speed = slappy.GrabTitsSpeed * 100f;
                if (Bar("##grabspeed", Words.Speed, ref speed, 25, 300, "%.0f %%", 200 * S) && !dpsRow.DryRun) slappy.GrabTitsSpeed = speed / 100f;
                if (ImGui.IsItemClicked(ImGuiMouseButton.Right) && !dpsRow.DryRun) slappy.GrabTitsSpeed = 1f;
                Tip(Words.GrabTitsSpeedTip);
            }
        }
        else if (styleW > 0 && swaps != null)
        {
            ImGui.SameLine(left + w - toolsW - Gap - styleW);
            if (Slim("##swap", styleName, styleW)) ImGui.OpenPopup("##swaps");
            Tip(Words.SwapTip);
            using var popup = ImRaii.Popup("##swaps");
            if (popup)
                foreach (var (item, i) in swaps.Select((x, i) => (x, i)))
                {
                    using var id = ImRaii.PushId(i);
                    if (ImGui.Selectable(item.Text, false, !NoTarget.Ready(item.Why) ? ImGuiSelectableFlags.Disabled : ImGuiSelectableFlags.None)
                        && item.Why == null && !dpsRow.DryRun)
                        item.Run();
                    if (item.Why != null) Tip(item.Why);
                }
        }
        ImGui.SameLine(left + w - toolsW);
        if (ToolCount(row.Kind) > 0)
        {
            var n = row.Who?.First ?? "them";
            var place = slappy.LeashPlaces().FirstOrDefault(p => p.Who.Actor == row.Who?.Actor);
            if (Icon("##yank", FontAwesomeIcon.HandRock, row.Asking ? Words.NotYetYes(n) : Words.YankTip(n, row.Kind == NowKind.Balloon),
                    !off && !row.Asking && place != null) && place != null) slappy.Yank(place);
            ImGui.SameLine(0, Gap);
        }
        if (cog != null)
        {
            var kind = WindowOf(row.Kind);
            var window = kind is { } k ? WindowFor(k) : null;
            var open = window is { IsOpen: true } && window.Shows(row);
            if (Icon("##cog", FontAwesomeIcon.Cog, DebugMode.Tip(open ? Words.CloseWindow : cog), !off, lit: open, accent: T.Now) && !DebugMode.Held)
            {
                if (open) window!.IsOpen = false;
                else openFor(row);
            }
            if (kind is { } d && DebugMode.Clicked()) openDebug(d);
            ImGui.SameLine(0, Gap);
        }
        var canEnd = slappy.CanEnd(row, out var why);
        if (Icon("##end", FontAwesomeIcon.Times, canEnd ? Words.EndTip(row) : why, !off && canEnd) && row.Who?.Actor != DemoActor) slappy.End(row);
    }

    private void Footer(bool off, float w)
    {
        var y = ImGui.GetCursorPosY();
        if (Fit.Measuring) MeasureRound(ImGui.GetCursorScreenPos());
        ImGui.SetCursorPosX(left);
        if (!off) Sync.FooterStatus(w - FooterButtonsWidth - Gap * 3);
        ImGui.SetCursorPos(new Vector2(left + w + CardPad - FooterButtonsWidth, y));
        if (Disc("##discord", T.DiscordFill ?? T.TileBg, Logo.Discord)) Util.OpenLink(DiscordLink);
        Tip(Words.DiscordTip);
        ImGui.SameLine(0, Gap);
        if (Disc("##kofi", T.KoFiFill ?? T.TileBg, Logo.KoFi)) Util.OpenLink(KoFiLink);
        Tip(Words.KoFiTip);
        ImGui.SameLine(0, Gap);
        if (Power(off)) slappy.SetEnabled(off);
        Tip(off ? Words.TurnSlappyOn : Words.PowerTip);
    }

    private void MeasureTexts()
    {
        var w = InnerW;
        Fit.CheckWrapped(Words.GposeOpensWindow, 320 * S, 2);
        Tutorial?.Measure();
        DpsTutorial?.Measure();
        ActionTutorial?.Measure();
        AdultAsk?.Measure();
        foreach (var kind in Enum.GetValues<NowKind>().Where(k => k != NowKind.Dps))
        {
            var row = new NowRow
            {
                Kind = kind, Who = new Person(1, "Alexandrine Delacroix"), Side = 1, Slot = 2, BothHands = true,
                Part = kind switch { NowKind.Grab => "left cheek", NowKind.TestToy => "right hand", NowKind.Dangle => "arms, legs", _ => null },
            };
            var tools = Buttons(kind);
            var room = w - RowIconWidth - tools * H - tools * Gap - (kind == NowKind.Carry ? 100 * S + Gap : 0);
            var (before, after) = Words.Row(row);
            var named = kind is not (NowKind.KissMode or NowKind.LeashInHand or NowKind.Fight or NowKind.Phone or NowKind.Dangle or NowKind.TestToy or NowKind.Props or NowKind.HeldToy or NowKind.NameStatus or NowKind.Anim or NowKind.AnimAsk);
            // the remote on your own toys has no name in it
            if (kind == NowKind.RemoteToy) Fit.Phrase("Buzzing your test copy's toys", "", "", room, out _);
            Fit.Phrase(before, named ? "Alexandrine" : "", after, room, out _);
        }
        // a hand tapping a soft penis, yours and theirs
        foreach (var giving in new[] { true, false })
        {
            var (before, after) = Words.DpsRow(new DpsRun(DpsLetter.R, giving, false, false, false, false, true));
            Fit.Phrase(before, "Alexandrine", after, w - RowIconWidth - Buttons(NowKind.Dps) * (H + Gap), out _);
        }
        foreach (var row in Ui.Layout.Spread(ShownActions, 3))
            foreach (var a in row)
                Fit.CheckWidth("tile " + Words.Label(a), FlatTileNeed(Words.Label(a)), (w - (row.Length - 1) * TileGap) / row.Length);
        SyncView.MeasureCard(w, 0);
        Settings.Measure(w);
    }
}
