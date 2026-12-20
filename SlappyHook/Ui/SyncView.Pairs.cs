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

public sealed partial class SyncView
{
    // the hover wash reaches this far past the text on the left
    private static float RowPad => 4 * S;
    // pause, choices and more
    private static float RowIcons => H * 3 + Gap * 2;
    private static float RowHeight => H + 2 * S;
    private static float StatusRoom => 18 * S;

    public void Page(float width)
    {
        var found = Found;
        var info = Info;
        if (Test == null && slappy.WalkProblem is { Length: > 0 } walk) TxtBad(walk, width);
        if (info.State == SyncState.Off)
        {
            Wrapped(Words.SyncOffLine, width);
            return;
        }
        var x0 = ImGui.GetCursorPosX();

        // the online count goes to the tooltip if there's no room
        var (code, remembered) = Code;
        var chip = ChipOrLater(code);
        var whole = StatusWidth(info) + Gap * 2 + chip <= width + 0.5f;
        var beside = whole || StatusWordWidth(info) + Gap * 2 + chip <= width + 0.5f;
        Status(info, detail: whole);
        if (beside) ImGui.SameLine(x0 + width - chip);
        else ImGui.SetCursorPosX(x0);
        Chip(code, remembered);
        if (info.State != SyncState.CantConnect && Test == null && slappy.SyncProblem.Length > 0)
        {
            ImGui.SetCursorPosX(x0);
            Wrapped(slappy.SyncProblem, width);
        }
        ImGui.SetCursorPosX(x0);
        AddField(width);
        AddMessage(x0, width);

        var codeRows = CodeRows();
        var autoRows = AutoRows();
        if (codeRows.Count + autoRows.Count > 8)
        {
            ImGui.SetCursorPosX(x0);
            Search("##pairsearch", Words.SearchPairs, ref query, width);
            Fit.Check(Words.SearchPairs, SearchRoom(width));
        }
        // folding is shared with the main window. searching shows everything
        PairGroups(codeRows, autoRows, found, width, query.Trim(), foldable: Config != null && query.Trim().Length == 0);
        Popups(found);
    }

    /// <summary>q filters them. foldable gives each group an arrow</summary>
    private void PairGroups(List<Row> codeRows, List<Row> autoRows, IReadOnlyList<string> found, float width, string q, bool foldable = false)
    {
        bool Match(Row r) => q.Length == 0 || new[] { r.Line1, r.Note, r.Code ?? "", r.FullName ?? "" }.Any(t => t.Contains(q, StringComparison.OrdinalIgnoreCase));

        if (Group("code", Words.AddedByCode(codeRows.Count), Words.PairsAbout, width, CodeSounds, foldable ? Config!.SyncCodeFolded : null) is { } codeFold)
        {
            Config!.SyncCodeFolded = codeFold;
            Config.Save();
        }
        var shown = codeRows.Where(Match).ToList();
        if (foldable && Config!.SyncCodeFolded) { }
        else
        {
            if (codeRows.Count == 0) EmptyRow(Words.NoPairsYet, Words.NoPairsYetTip, width);
            else if (shown.Count == 0) EmptyRow(Words.NoPairsMatch, null, width);
            Rows(Sorted(shown), width);
        }

        if (Test != null || slappy.GetSetting("AutoPair", true) is true)
        {
            if (Group("auto", Words.ThroughPlugins(found, autoRows.Count), Words.ThroughTip(found), width, AutoSounds, foldable ? Config!.SyncAutoFolded : null) is { } autoFold)
            {
                Config!.SyncAutoFolded = autoFold;
                Config.Save();
            }
            if (foldable && Config!.SyncAutoFolded) return;
            var autoShown = autoRows.Where(Match).ToList();
            if (autoRows.Count == 0) EmptyRow(Words.NoAutoPairs(found), Words.NoAutoPairsTip(found), width);
            else if (autoShown.Count == 0) EmptyRow(Words.NoPairsMatch, null, width);
            Rows(Sorted(autoShown), width);
        }
    }

    /// <summary>for the pairs in the main window</summary>
    public Configuration? Config { get; set; }
    private bool ListInMain => Config is { SyncListInMain: true } && Test == null;
    private Glide listHeight;
    /// <summary>the window was dragged taller, so more rows fit</summary>
    public float ListExtra { get; set; }
    private float listContent;

    // both headings and six whole rows
    private static float BaseMost => RowHeight * 6 + (H + 6 * S + ImGui.GetStyle().ItemSpacing.Y) * 2;

    /// <summary>how much of that the list can fill</summary>
    public float ListUses(float extra) => ListInMain && Config!.SyncListOpen ? Math.Clamp(listContent - BaseMost, 0, extra) : 0;

    /// <summary>scrolls after about six rows</summary>
    private void MainList(float x0, float width)
    {
        var most = BaseMost + ListExtra;
        // nothing measured yet the first time, so open towards the most it could need
        var want = Config!.SyncListOpen ? MathF.Min(listContent > 0 ? listContent : most, most) : 0;
        var h = listHeight.Step(want, ImGui.IsMouseDown(ImGuiMouseButton.Left) && ListExtra > 0 && Config.SyncListOpen && !listHeight.Moving);
        // draw from the first frame, so the rows get measured while it opens
        if (h < 1 && !Config.SyncListOpen) return;
        var found = Found;
        var scrolls = !listHeight.Moving && listContent > most + 0.5f;
        // in the card's margin, so the rows keep their width
        using var bar = ImRaii.PushStyle(ImGuiStyleVar.ScrollbarSize, MathF.Max(6 * S, CardPad - 2 * S));
        ImGui.SetCursorPosX(x0 - RowPad);
        using (var list = ImRaii.Child("##pairsmain", new Vector2(RowPad + width + (T.Cards ? CardPad : 0), MathF.Max(1, MathF.Round(h))), false,
                   scrolls ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar))
        {
            if (list)
            {
                var inner = T.Cards || !scrolls ? width : width - ImGui.GetStyle().ScrollbarSize - 2 * S;
                ImGui.Indent(RowPad);
                PairGroups(CodeRows(), AutoRows(), found, inner, "", foldable: Config != null);
                listContent = ImGui.GetCursorPosY();
                Popups(found);
            }
        }
    }

    /// <summary>as tall as a pair, its words under the names</summary>
    private static void EmptyRow(string text, string? tip, float width)
    {
        var p = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(p + new Vector2(StatusRoom, (RowHeight - ImGui.GetTextLineHeight()) / 2));
        TxtDim(text);
        Tip(tip);
        Fit.Check(text, width - StatusRoom);
        ImGui.SetCursorScreenPos(p + new Vector2(0, RowHeight));
        ImGui.Dummy(new Vector2(width, 0));
    }

    private void Rows(IEnumerable<Row> rows, float width)
    {
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 0));
        foreach (var r in rows) PairRow(r, width);
    }

    /// <summary>its name, its sounds and the fold arrow. folded null: no arrow. clicking returns the new state</summary>
    private bool? Group(string key, string text, string tip, float width, string sounds, bool? folded = null)
    {
        using var id = ImRaii.PushId(key);
        ImGui.Dummy(new Vector2(1, 2 * S));
        var at = ImGui.GetCursorScreenPos();
        RowText(text, colour: T.Heading(T.Sync));
        bool? result = null;
        if (folded is { } g && ImGui.IsItemClicked()) result = !g;
        Tip(folded is { } h ? tip + "\n" + (h ? Words.ShowGroup : Words.HideGroup) : tip);
        Fit.Check(text, width - H * 2 - Gap * 2);
        // in the column of the card's and the rows' shields, the arrow in the last one
        ImGui.SetCursorScreenPos(new Vector2(at.X + width - H * 2 - Gap, at.Y));
        var all = On(AllSounds) || !slappy.HasSetting(AllSounds);
        Sounds("##groupsounds", sounds, all, all ? null : Words.PairSoundsOff, sounds == AutoSounds ? Words.AutoSoundsTip : Words.GroupSoundsTip, small: true);
        if (folded is { } f)
        {
            ImGui.SetCursorScreenPos(new Vector2(at.X + width - H, at.Y));
            if (ImGui.InvisibleButton("##fold", new Vector2(H, H))) result = !f;
            var hovered = ImGui.IsItemHovered();
            Tip(f ? Words.ShowGroup : Words.HideGroup);
            Gui.Arrow(ImGui.GetWindowDrawList(), at + new Vector2(width - H / 2, H / 2), !f, hovered ? T.Text : T.TextDim);
        }
        var y = at.Y + H + 2 * S;
        Gui.HairLine(ImGui.GetWindowDrawList(), new Vector2(at.X, y), new Vector2(at.X + width, y), Theme.U32(T.Separator));
        ImGui.SetCursorScreenPos(new Vector2(at.X, y + 2 * S));
        return result;
    }

    /// <summary>a pin while near, else a dot. green while online, grey otherwise</summary>
    private static void StatusIcon(Row r, Vector2 centre)
    {
        var draw = ImGui.GetWindowDrawList();
        if (r.Status == Words.StatusNearby) GlyphAt(draw, centre, FontAwesomeIcon.MapMarkerAlt, T.Good);
        else draw.AddCircleFilled(centre, 4 * S, Theme.U32(r.Status == Words.StatusOnline ? T.Good : Theme.Faded(T.TextDim, 0.6f)), 16);
    }

    /// <summary>status, name, note if there's room, and the icons. right click opens the menu too</summary>
    private void PairRow(Row r, float width)
    {
        using var id = ImRaii.PushId((r.Auto ? "a" : "c") + r.Key);
        var line = ImGui.GetTextLineHeight();
        var height = RowHeight;
        var p = ImGui.GetCursorScreenPos();
        var hovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByPopup) && ImGui.IsMouseHoveringRect(p - new Vector2(RowPad, 0), p + new Vector2(width, height));
        if (hovered) ImGui.GetWindowDrawList().AddRectFilled(p - new Vector2(RowPad, 0), p + new Vector2(width, height), Theme.U32(Theme.Faded(T.Text, 0.07f)), 4 * S);
        var textY = p.Y + (height - line) / 2;
        var nameX = p.X + StatusRoom;
        var room = p.X + width - RowIcons - Gap * 2 - nameX;

        ImGui.SetCursorScreenPos(p);
        ImGui.Dummy(new Vector2(StatusRoom, height));
        Tip(r.Status + "\n" + r.StatusTip);
        StatusIcon(r, new Vector2(p.X + 5 * S, p.Y + height / 2));

        // the name may be cut, hover shows all of it
        ImGui.SetCursorScreenPos(new Vector2(nameX, textY));
        var name = Fit.Phrase("", r.Line1, "", room, out _);
        if (r.Paused) TxtDim(name); else Txt(name);
        Tip(r.Auto ? Words.AutoNameTip(r.AutoName, Found)
            : r.Line1 + (r.Code != null && r.Line1 != r.Code ? "\n" + Words.CodeLine(r.Code) : "") +
              (r.FullName != null && r.Note.Length > 0 ? "\n" + Words.NoteLine(r.Note) : ""));
        var extra = !r.Auto && r.FullName != null && r.Note.Length > 0 ? r.Note : null;
        var left = room - Fit.Width(name);
        if (extra != null && left >= Fit.Width(" · " + Fit.ShortestName))
        {
            ImGui.SameLine(0, 0);
            TxtDim(Fit.Phrase(" · ", extra, "", left, out _));
            Tip(extra);
        }

        ImGui.SetCursorScreenPos(new Vector2(p.X + width - RowIcons, p.Y + (height - H) / 2));
        var edit = CanEdit;
        var pauseTip = edit ? (r.Paused ? Words.ResumeRowTip(r.Short) : Words.PauseRowTip(r.Short)) : Words.CantEditPairs;
        if (Bare("##pause", r.Paused ? FontAwesomeIcon.Play : FontAwesomeIcon.Pause, pauseTip, r.Paused ? T.Heading(T.Give) : null, edit)) TogglePause(r);
        ImGui.SameLine(0, Gap);
        // the shield of the card's permissions, blue while they differ from those
        // also blue while their sounds aren't their list's
        var ownSound = Test == null && slappy.PairMuted(r.Key) != null;
        var choicesTip = edit ? (r.Own ? Words.OwnChoicesTip(r.Short) + "\n" : "") + Words.ChoicesTip(r.Short) + (PairMutedNow(r) ? "\n" + Words.PairMutedTip : "") : Words.CantEditPairs;
        if (Bare("##choices", FontAwesomeIcon.ShieldAlt, choicesTip, r.Own || ownSound ? T.Heading(T.Sync) : null, edit)) OpenChoices(r, false);
        ImGui.SameLine(0, Gap);
        if (Bare("##more", FontAwesomeIcon.EllipsisV, Words.MoreTip(r.Short))) OpenMenu(r);
        if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) OpenMenu(r);
        ImGui.SetCursorScreenPos(new Vector2(p.X, p.Y + height));
        ImGui.Dummy(new Vector2(width, 0));
    }

    public static void MeasurePage(float width, IReadOnlyList<string> found)
    {
        var chip = ChipWidth(WidestCode);
        foreach (var s in Enum.GetValues<SyncState>())
            Fit.CheckWidth("status " + Words.SyncWord(s) + " + code", MathF.Max(StatusWordWidth(new SyncInfo(s, null, 0, 0, "")), chip), width);
        Fit.Check(Words.CodeLater, width);
        Fit.CheckWidth("field + Add pair", FieldNeed + Gap + AddButtonWidth, width);
        foreach (var r in Enum.GetValues<AddResult>())
            if (r == AddResult.Added) Fit.Check(Words.AddMessage(r, null), width - ImGui.GetTextLineHeight() - Gap);
            else Fit.CheckWrapped(Words.AddMessage(r, "Alexandrine"), width, 2);
        Fit.Check(Words.SearchPairs, SearchRoom(width));
        Fit.Check(Words.AddedByCode(200), width - H * 2 - Gap * 2);
        foreach (var f in new[] { found, new[] { "Lightless" }, new[] { "Lightless", "Snowcloak" }, Array.Empty<string>() })
        {
            Fit.Check(Words.ThroughPlugins(f, 100), width - H * 2 - Gap * 2);
            Fit.Check(Words.NoAutoPairs(f), width);
        }
        Fit.Check(Words.NoPairsYet, width);
        Fit.CheckWrapped(Words.SyncOffLine, width, 2);
        // names are cut, the icons never
        Fit.CheckWidth("pair row", StatusRoom + Fit.Width(Fit.ShortestName) + Gap * 2 + RowIcons, width);
    }
}
