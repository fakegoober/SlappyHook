using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Interface;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

public sealed partial class DpsWindow
{
    /// <summary>the longest word and the dot, and a scrollbar if it needs one</summary>
    private float SidebarW(float height)
    {
        var list = Available();
        var need = list.Count * ImGui.GetTextLineHeightWithSpacing() + Gap * 2 + ImGui.GetStyle().ItemSpacing.Y;
        // decided at the least height, so resizing never changes the width
        var least = height - MathF.Max(0, lastHeight - 320 * S);
        return MathF.Ceiling(DpsSections.All.Max(s => Fit.Width(ListName(s))) + ListPad + DotSlot + Gap * 3 + (need > least ? ImGui.GetStyle().ScrollbarSize : 0));
    }

    /// <summary>one word, the tooltip has the whole name</summary>
    private static string ListName(DpsSection s) => s.Short ?? s.Name;

    private void DrawSections(bool off, IReadOnlyList<NowRow> all)
    {
        Dragging();
        lastHeight = ImGui.GetWindowSize().Y;
        PadIn();
        left += CardPad;
        var w = AreaW - CardPad * 2;
        // with 18+ off none of this shows
        if (!MainWindow.AdultOn) { }
        else if (config.DpsMainButtons)
        {
            var buttonsFrom = ImGui.GetCursorScreenPos() - new Vector2(CardPad, 0);
            BeginCard(T.DpsWindow, w);
            if (slappy.SelfLalafell) RowText(Words.Lalafell, dim: true);
            else
                dpsRow.Draw(left, w, off, all, 38 * S, new DpsRow.EndButton(Glyph.House,
                    Main?.IsOpen == true ? Words.CloseMainWindow : Words.OpenMainWindow, Main?.IsOpen == true, ToggleMain));
            ImGui.SetCursorPosX(left);
            PresetRow(off, w);
            EndCard();
            Ui.Tutorial.Mark("dpsbuttons", buttonsFrom, new Vector2(buttonsFrom.X + w + CardPad * 2, ImGui.GetCursorScreenPos().Y - CardGap));
            BeginCard(T.Now, w);
            MainWindow.NowHeading(all.Count == 0 ? Words.NothingGoingOn : Words.GoingOn(all.Count),
                all.Count == 0 ? Words.NothingHint : string.Join("\n", all.Select(r => Words.Row(r) is var (b, a) ? b + (r.Who?.First ?? "") + a : "")), off, left, w, slappy, Debugging);
            EndCard();
        }
        else
        {
            BeginCard(T.DpsWindow, w);
            PresetRow(off, w);
            EndCard();
        }
        // one card for all of it
        BeginCard(T.DpsWindow, w);
        SearchRow(w);
        if (config.DpsFolded)
        {
            foldWant = MathF.Ceiling(ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y + CardFoot + ImGui.GetStyle().WindowPadding.Y);
            EndCard(rule: false, last: true);
            PadOut();
            return;
        }
        if (config.DpsSectionView != 0 || query.Trim().Length > 0) ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorPosX(left);
        var sections = Available();
        var height = PaneHeight;
        var areaFrom = ImGui.GetCursorScreenPos() - new Vector2(CardPad, 0);
        var searching = query.Trim().Length > 0;
        if (searching)
        {
            ImGui.SetCursorPosX(left - CardPad);
            var top = ImGui.GetCursorPosY();
            using var child = ImRaii.Child("##results", new Vector2(AreaW, height), false, PaneFlags);
            if (child)
            {
                PadIn();
                SeenWidth();
                Results(sections, query.Trim());
                Wants(top);
                PadOut();
            }
        }
        else if (Sidebar) SidebarView(sections, height);
        else if (config.DpsSectionView == 1) InUseFirst(sections, height);
        else DropdownView(sections);
        if (!searching) Ui.Tutorial.Mark("dpsinuse", areaFrom, areaFrom + new Vector2(AreaW, MathF.Max(ImGui.GetFrameHeight(), ImGui.GetCursorScreenPos().Y - areaFrom.Y)));
        EndCard(rule: false, last: true);
        PadOut();
    }

    /// <summary>below the last row</summary>
    private static float CardFoot => T.Cards ? CardPadY : 0;
    private static float PaneHeight => MathF.Max(ImGui.GetContentRegionAvail().Y - CardFoot, 80 * S);

    private void ToggleMain()
    {
        if (Main is not { } main) return;
        main.IsOpen = !main.IsOpen;
    }

    private void DropdownView(IReadOnlyList<DpsSection> sections)
    {
        var current = Current(sections);
        ImGui.SetNextItemWidth(AreaW - CardPad * 2);
        using (var combo = Combo("##section", ListName(current)))
        {
            if (Lit(current))
            {
                var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
                ImGui.GetWindowDrawList().AddCircleFilled(new Vector2(max.X - ImGui.GetFrameHeight() - 8 * S, (min.Y + max.Y) / 2), 3 * S, Theme.U32(T.Good));
            }
            if (combo) EntryList(sections, current, ImGui.GetContentRegionAvail().X);
        }
        if (ListName(current) != current.Name) Tip(current.Name);
        ImGui.Dummy(new Vector2(1, 2 * S));
        ImGui.SetCursorPosX(left - CardPad);
        Pane("##section" + current.Id, current, AreaW, PaneHeight, CardPad);
    }

    private void SidebarView(IReadOnlyList<DpsSection> sections, float height)
    {
        var current = Current(sections);
        var side = SidebarW(height);
        using (var list = ImRaii.Child("##sidebar2", new Vector2(side, height), false))
            if (list) EntryList(sections, current, ImGui.GetContentRegionAvail().X);
        ImGui.SameLine(0, Gap);
        Pane("##pane" + current.Id, current, AreaW - CardPad - side - Gap, height, 0);
    }

    /// <summary>pad is the room on the left</summary>
    private void Pane(string id, DpsSection s, float w, float height, float pad)
    {
        var top = ImGui.GetCursorPosY();
        using var child = ImRaii.Child(id, new Vector2(w, height), false, PaneFlags);
        if (!child) return;
        if (pad > 0) ImGui.Indent(pad);
        SeenWidth();
        var width = CardInner;
        drawer.Column = LabelColumn(width);
        Body(s, width);
        Wants(top);
        if (pad > 0) ImGui.Unindent(pad);
    }

    /// <summary>as tall as its content, so it only scrolls at the end of the screen</summary>
    private ImGuiWindowFlags PaneFlags => config.DpsSectionView == 0 && !capped ? ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse : Scrolls;

    /// <summary>the height that shows every row closed</summary>
    private void WantsList(float top) => listWant = MathF.Ceiling(top + ImGui.GetCursorPosY() - openBody - ImGui.GetStyle().ItemSpacing.Y + CardFoot + ImGui.GetStyle().WindowPadding.Y);

    /// <summary>the height that shows all of it</summary>
    private void Wants(float top) => autoWant = MathF.Ceiling(top + ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y + CardFoot + ImGui.GetStyle().WindowPadding.Y);

    /// <summary>only while the tour shows them</summary>
    private static readonly HashSet<string> DemoLit = new() { "hands", "blowjob", "climax" };

    private bool Lit(DpsSection s) => s.InUse(slappy) || Ui.Tutorial.Showing("dpsinuse") && DemoLit.Contains(s.Id);

    /// <summary>green in use, amber if something in it is new</summary>
    private void Mark(DpsSection s, float x)
    {
        ImGui.SameLine(x);
        if (Lit(s)) SettingsDrawer.Dot(DotSlot, T.Good, Words.InUseDotTip);
        else if (IsNew(s)) SettingsDrawer.Dot(DotSlot, T.NewMark, Words.NewDotTip);
        else ImGui.Dummy(new Vector2(DotSlot, ImGui.GetTextLineHeight()));
    }

    /// <summary>the hands or mouths going on now, above their settings</summary>
    private void RunningSpeeds(DpsSection s, float width)
    {
        var hands = s == DpsSections.Hands;
        var licking = s == DpsSections.Licking;
        if (!hands && !licking && s != DpsSections.Blowjob) return;
        var off = !slappy.Enabled;
        var rated = slappy.Now().Select((row, i) => (Row: row, Index: i, Rate: slappy.Rate(row)))
            .Where(x => x.Rate != null && x.Row.Dps is { } d && (hands ? d.Letter is DpsLetter.L or DpsLetter.R : d.Letter == DpsLetter.M && d.Licks == licking)).ToList();
        if (rated.Count == 0) return;
        Caption(Words.SpeedOfEach, width);
        foreach (var (row, i, r) in rated)
        {
            using var id = ImRaii.PushId(i);
            var rate = r!;
            var (before, after) = Words.Row(row);
            var x = ImGui.GetCursorPosX();
            Gui.Txt(Fit.Phrase(before, row.Who?.First ?? "", after, width, out _));
            ImGui.SetCursorPosX(x);
            // no wheel here, it scrolls the settings
            DpsRow.RateBar(slappy, row, rate, width, off || Debugging, wheel: false);
        }
        ImGui.Dummy(new Vector2(1, 0));
    }

    private int drawnFrame = -1;
    public int DrawnFrame => drawnFrame;

    /// <summary>so the main window can hide its own</summary>
    public bool ShowsButtons => IsOpen && config.DpsMainButtons && drawnFrame >= ImGui.GetFrameCount() - 1;
    private ImGuiWindowPtr self;
    private bool focused;
    private readonly DpsSide side;
    public DpsSide Side => side;

    /// <summary>both sides out with made up actors</summary>
    public bool TestSide
    {
        get => side.Testing;
        set => side.Testing = value;
    }

    /// <summary>every frame, also while closed</summary>
    public void WatchAlign() => side.Watch();

    private void DrawSide()
    {
        if (drawnFrame != ImGui.GetFrameCount()) return;   // folded, or no slappy
        if (!MainWindow.AdultOn) return;   // all of this is dps
        if (!side.Draw(lastPos, LastSize, Docked ? !onLeft : null, !slappy.Enabled, Debugging, self, focused)) return;
        // dragging the slab's title moves the window too
        if (Docked) titleGrab = ImGui.GetMousePos();
        ImGuiP.StartMouseMovingWindow(self);
    }

    private void MeasureTexts()
    {
        var side = SidebarW(0);
        foreach (var w in new[] { AreaW - CardPad * 2 - Bar, AreaW - side - Gap - CardPad * 2 - Bar })
        {
            drawer.Column = LabelColumn(w);
            drawer.Measure(DpsSections.All.SelectMany(s => s.Controls).Concat(unknown), w);
            grab.Measure(w);
            gpose.Measure(w);
            holes.Measure(w);
            cages.Measure(w);
        }
        Fit.Check(Words.SearchDps, SearchRoom(AreaW - CardPad * 2 - 2 * (H + Gap)));
        DpsRow.MeasureMenu();
        var longest = DpsSections.All.Select(s => s.Name).OrderByDescending(Fit.Width).First();
        Fit.CheckWrapped(Words.SectionResetTip(longest), 320 * S, 2);
        foreach (var t in new[] { Words.SectionResetDangleGpose, Words.AlreadyDefault, Words.MissingFeature, Words.CantUndo })
            Fit.CheckWrapped(t, 320 * S, 2);
        Fit.CheckWidth("section reset ask", Fit.Width(Words.SectionResetAsk(longest)), 480 * S);
    }
}
