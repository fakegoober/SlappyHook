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
/// the sync card and the sync page. one for both tabs, so the code you're typing shows in both. with <see
/// cref="Test"/> set nothing is written
/// </summary>
public sealed partial class SyncView
{
    private readonly ISlappy slappy;
    private readonly SyncMemory memory;
    private readonly Action openPage;
    private string addText = "";
    private (AddResult Result, string? Who)? message;
    private long copiedAt = -10_000;
    private string query = "";
    private Row? menuRow, choicesRow, removeRow;
    private string? openNext;
    private string noteEdit = "";
    private bool focusNote;

    /// <summary>made up state, for the self test and debug mode</summary>
    public TestState? Test { get; set; }

    /// <summary>ctrl+alt+click in debug mode</summary>
    public Action? OpenDebugPage { get; set; }

    public sealed record TestState(SyncInfo Info, string? Code, IReadOnlyList<CodePair> Pairs, IReadOnlyList<AutoPairRow> Auto,
        IReadOnlyList<string> Found, bool Copied = false, (AddResult, string?)? Message = null, string Typed = "");

    public SyncView(ISlappy slappy, SyncMemory memory, Action openPage)
    {
        this.slappy = slappy;
        this.memory = memory;
        this.openPage = openPage;
    }

    private static Theme T => Theme.Current;

    private SyncInfo Info => Test?.Info ?? slappy.Sync();
    private IReadOnlyList<string> Found => Test?.Found ?? slappy.SyncPluginsFound();
    private bool Copied => Test?.Copied ?? Environment.TickCount64 - copiedAt < 2000;
    private (AddResult Result, string? Who)? Message => Test != null ? Test.Message : message;
    private bool CanEdit => Test != null || slappy.CanEditPairs;

    /// <summary>the one from the server, else the last one this character had</summary>
    private (string? Code, bool Remembered) Code
    {
        get
        {
            if (Test != null) return (Test.Code, false);
            if (slappy.SyncCode is { } live) return (live, false);
            return memory.Now is { Code.Length: > 0 } c ? (c.Code, true) : (null, false);
        }
    }

    private sealed record Row(bool Auto, string Key, string? Uid, string? Code, string Line1, string Short, string? FullName, string Note,
        string Status, string StatusTip, bool Own, bool Paused, nint Near, PairChoices Choices, int Rank, string AutoName);

    private List<Row> CodeRows()
    {
        var rows = new List<Row>();
        var defaults = Test != null ? new PairChoices(false, false, false, false, false, false, true) : slappy.DefaultChoices;
        foreach (var p in Test?.Pairs ?? slappy.CodePairs())
        {
            var mem = Test != null ? TestMemory(p) : memory.Of(p.Uid);
            var name = p.NearName is { Length: > 0 } nn && nn != "Someone" ? nn : mem?.Name is { Length: > 0 } m ? m : null;
            var shortName = name != null ? First(name) : p.Note.Length > 0 ? p.Note : p.Code;
            string status, tip;
            int rank;
            if (p.Paused) (status, tip, rank) = (Words.Paused, Words.PausedTip(shortName), 5);
            else if (p.Near != 0) (status, tip, rank) = (Words.StatusNearby, Words.NearbyTip(shortName), 0);
            else if (p.Online) (status, tip, rank) = (Words.StatusOnline, Words.OnlineTip(shortName), 1);
            else if (mem?.LastSeen is { } seen) (status, tip, rank) = (Words.StatusOffline, Words.LastSeen(seen), 3);
            else if (mem == null || mem.Before) (status, tip, rank) = (Words.StatusOffline, Words.NotWatchedTip, 3);
            else (status, tip, rank) = (Words.StatusNotSeen, Words.NotSeenTip, 2);
            rows.Add(new Row(false, p.Uid, p.Uid, p.Code, name ?? (p.Note.Length > 0 ? p.Note : p.Code), shortName, name, p.Note,
                status, tip, p.Choices != defaults, p.Paused, p.Near, p.Choices, rank, ""));
        }
        return rows;
    }

    private static SyncPairMemory? TestMemory(CodePair p) => p.Note == "Fenn from the Discord" ? new SyncPairMemory()
        : p.Online || p.Near != 0 ? null : new SyncPairMemory { LastSeen = DateTime.UtcNow.AddDays(-2) };

    private List<Row> AutoRows()
    {
        var rows = new List<Row>();
        foreach (var a in Test?.Auto ?? slappy.AutoPairs())
        {
            var shortName = First(a.Name);
            string status, tip;
            int rank;
            if (a.Paused) (status, tip, rank) = (Words.Paused, Words.PausedTip(shortName), 5);
            else if (a.Now && a.Address != 0) (status, tip, rank) = (Words.StatusNearby, Words.AutoNearbyTip(shortName), 0);
            else (status, tip, rank) = (Words.StatusAway, Words.AwayTip(shortName), 3);
            rows.Add(new Row(true, a.Ident, a.Uid, a.Uid is { Length: 10 } u ? u[..5] + "-" + u[5..] : null, a.Name, shortName, a.Name, "",
                status, tip, a.Own, a.Paused, a.Address, a.Choices, rank, a.Name));
        }
        return rows;
    }

    private static string First(string name) => name.Split(' ', 2)[0];

    private static IEnumerable<Row> Sorted(IEnumerable<Row> rows) =>
        rows.OrderBy(r => r.Rank).ThenBy(r => r.Line1, StringComparer.OrdinalIgnoreCase);

    /// <summary>the online count</summary>
    private static string StatusDetail(SyncInfo s) => s.State == SyncState.Connected && s.Online != null ? " " + s.Online : "";

    private static float DotRoom => 7 * S + 6 * S;

    public static float StatusWidth(SyncInfo s) => DotRoom + Fit.Width(Words.SyncWord(s.State) + StatusDetail(s));

    /// <summary>without the count, that goes to the tooltip if it doesn't fit</summary>
    public static float StatusWordWidth(SyncInfo s) => DotRoom + Fit.Width(Words.SyncWord(s.State));

    private static void Status(SyncInfo s, bool detail = true)
    {
        var more = StatusDetail(s);
        var tip = detail || more.Length == 0 ? Words.SyncStatusTip(s) : Words.SyncStatusTip(s) + "\n" + more.Trim();
        var p = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        draw.AddCircleFilled(new Vector2(p.X + 3.5f * S, p.Y + H / 2), 3.5f * S, Theme.U32(T.SyncDot(s.State)), 12);
        ImGui.Dummy(new Vector2(DotRoom, H));
        Tip(tip);
        ImGui.SameLine(0, 0);
        RowText(Words.SyncWord(s.State));
        Tip(tip);
        if (!detail || more.Length == 0) return;
        ImGui.SameLine(0, 0);
        RowText(more, dim: true);
        Tip(tip);
    }

    /// <summary>says "Copied" for a moment, at the same width</summary>
    private static float ChipWidth(string code) => MathF.Max(ButtonWidth(FontAwesomeIcon.Copy, code), ButtonWidth(FontAwesomeIcon.Check, Words.Copied));

    private void Chip(string? code, bool remembered)
    {
        if (code == null)
        {
            RowText(Words.CodeLater, dim: true);
            return;
        }
        var copied = Copied;
        if (Button("##code", copied ? FontAwesomeIcon.Check : FontAwesomeIcon.Copy, copied ? Words.Copied : code, new Vector2(ChipWidth(code), H))
            && Test == null)
        {
            ImGui.SetClipboardText(code);
            copiedAt = Environment.TickCount64;
        }
        Tip(copied ? Words.CodeCopiedTip : remembered ? Words.CodeChipTip + "\n" + Words.CodeRemembered : Words.CodeChipTip);
    }

    private static float AddButtonWidth => ButtonWidth(null, Words.AddPairButton);
    /// <summary>the hint and a normal code. a wider one scrolls</summary>
    private static float FieldNeed => MathF.Max(Fit.Width(Words.FriendsCode), Fit.Width(TypicalCode)) + FramePadX * 2 + 4 * S;

    private const string TypicalCode = "KX7PQ-M3WZA";

    /// <summary>W and M are the widest</summary>
    private const string WidestCode = "WMWMW-WMWMW";

    /// <summary>the code field and Add pair</summary>
    private void AddField(float width)
    {
        var edit = CanEdit;
        using (ImRaii.Disabled(!edit))
        {
            var typed = Test?.Typed ?? addText;
            var enter = Input("##addpair", Words.FriendsCode, ref typed, 16, width - AddButtonWidth - Gap, ImGuiInputTextFlags.EnterReturnsTrue);
            if (Test == null && typed != addText) { addText = typed; message = null; }
            Tip(edit ? Words.FriendsCodeTip : Words.CantEditPairs);
            Fit.Inside("field hint", Words.FriendsCode, width - AddButtonWidth - Gap - FramePadX * 2);
            ImGui.SameLine(0, Gap);
            if ((Button("##addpairbtn", null, Words.AddPairButton, new Vector2(AddButtonWidth, H), enabled: edit, rim: true) || enter) && Test == null)
                Add(addText);
            Tip(edit ? Words.AddFriendTip : Words.CantEditPairs);
        }
    }

    private void Add(string text)
    {
        var result = slappy.AddPair(text, out var uid);
        string? who = null;
        if (result == AddResult.Already) who = CodeRows().FirstOrDefault(r => r.Uid == uid)?.Short;
        if (result == AddResult.Added)
        {
            memory.Added(uid);
            addText = "";
        }
        message = (result, who);
    }

    private void AddMessage(float x, float width)
    {
        if (Message is not { } m) return;
        ImGui.SetCursorPosX(x);
        ImGui.PushTextWrapPos(x + width);
        var text = Words.AddMessage(m.Result, m.Who);
        if (m.Result == AddResult.Added)
        {
            var p = ImGui.GetCursorScreenPos();
            var line = ImGui.GetTextLineHeight();
            GlyphAt(ImGui.GetWindowDrawList(), new Vector2(p.X + line / 2, p.Y + line / 2), FontAwesomeIcon.Check, T.Good);
            ImGui.SetCursorPosX(x + line + Gap);
            TxtColored(T.Good, text);
            Tip(Words.AddedTip);
        }
        else TxtColored(T.Bad, text);
        ImGui.PopTextWrapPos();
    }

    private static float PairsWidth => ButtonWidth(null, Words.PairsButton);

    private static float ChipOrLater(string? code) => code != null ? ChipWidth(code) : Fit.Width(Words.CodeLater);

    /// <summary>all on one row if the field keeps enough room, else two</summary>
    private static bool OneRow(float width, string? code, float? slot = null) =>
        ChipOrLater(code) + Gap + FieldNeed + Gap + AddButtonWidth + Gap + (slot ?? PairsWidth) <= width + 0.5f;

    /// <summary>the footer of the main window</summary>
    public void FooterStatus(float room)
    {
        var info = Info;
        Status(info, StatusWidth(info) <= room + 0.5f);
    }

    /// <summary>the card on the slappy tab</summary>
    public void Card(float left, float width, bool off, float labelCol, bool heading = true)
    {
        var info = Info;
        if (heading)
        {
            Heading(Words.SyncHeading, T.Sync);
            if (DebugMode.Clicked()) OpenDebugPage?.Invoke();
            Tip(DebugMode.Tip(Words.SyncAbout));
            ImGui.SameLine(left + labelCol);
        }
        var x0 = left + labelCol;
        var room = width - labelCol;
        using var greyed = ImRaii.Disabled(off);
        if (info.State == SyncState.Off)
        {
            var bw = ButtonWidth(null, Words.TurnOnSync);
            RowText(SyncOffFits(room, Words.SyncOffLine) ? Words.SyncOffLine : Words.SyncIsOff, dim: true);
            Tip(Words.SyncOffLine);
            ImGui.SameLine(left + width - bw);
            if (Button("##syncon", null, Words.TurnOnSync, new Vector2(bw, H), enabled: !off) && Test == null) slappy.SetSync(true);
            Tip(Words.TurnOnSyncTip);
            return;
        }
        // your code, a friend's code, Add pair and Pairs
        var (code, remembered) = Code;
        Chip(code, remembered);
        var arrow = ListInMain;
        var slot = arrow ? H : PairsWidth;
        float x;
        if (OneRow(room, code, slot))
        {
            ImGui.SameLine(0, Gap);
            x = x0 + ChipOrLater(code) + Gap;
        }
        else
        {
            ImGui.SetCursorPosX(x0);
            x = x0;
        }
        var fieldAndAdd = left + width - x - Gap - slot;
        AddField(fieldAndAdd);
        ImGui.SameLine(0, Gap);
        if (arrow)
        {
            var open = Config!.SyncListOpen;
            if (Icon("##pairlist", open ? FontAwesomeIcon.AngleDoubleUp : FontAwesomeIcon.AngleDoubleDown, null) && !DebugMode.Held && Test == null)
            {
                Config.SyncListOpen = !open;
                Config.Save();
            }
            if (DebugMode.Clicked()) OpenDebugPage?.Invoke();
            Tip(DebugMode.Tip(open ? Words.HidePairs : Words.ShowPairs));
        }
        else
        {
            if (Button("##pairs", null, Words.PairsButton, new Vector2(PairsWidth, H)) && !DebugMode.Held) openPage();
            if (DebugMode.Clicked()) OpenDebugPage?.Invoke();
            Tip(DebugMode.Tip(Words.PairsButtonTip));
        }
        AddMessage(x0, room);
        if (arrow) MainList(x0, room);
    }

    /// <summary>the whole sentence, or only "Sync is off."</summary>
    private static bool SyncOffFits(float room, string text) => Fit.Width(text) + Gap * 2 + ButtonWidth(null, Words.TurnOnSync) <= room + 0.5f;

    private static void Wrapped(string text, float width)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        TxtDim(text);
        ImGui.PopTextWrapPos();
    }

    private void OpenMenu(Row r) { menuRow = r; openNext = "##pairmenu"; }

    private void OpenChoices(Row r, bool note)
    {
        choicesRow = r;
        noteEdit = r.Note;
        focusNote = note;
        openNext = "##pairchoices";
    }

    private void TogglePause(Row r)
    {
        if (Test != null) return;
        if (r.Auto) slappy.SetAutoPaused(r.Key, r.AutoName, !r.Paused);
        else slappy.SetPairPaused(r.Key, !r.Paused);
    }

    private void Popups(IReadOnlyList<string> found)
    {
        if (openNext != null)
        {
            ImGui.OpenPopup(openNext);
            openNext = null;
        }
        Menu();
        Choices(found);
        Confirm();
    }

    private void Menu()
    {
        if (menuRow is not { } r) return;
        using var popup = ImRaii.Popup("##pairmenu");
        if (!popup) return;
        var n = r.Short;
        var edit = CanEdit;
        var near = r.Near != 0 && !r.Paused;
        if (ImGui.MenuItem(Words.TargetPair(n), "", false, near) && Test == null) Target(r.Near);
        if (!near) Tip(Words.NotNear(n));
        if (ImGui.MenuItem(r.Paused ? Words.ResumePair(n) : Words.PausePair(n), "", false, edit)) TogglePause(r);
        if (ImGui.MenuItem(Words.PairChoicesItem(n), "", false, edit)) OpenChoices(r, false);
        if (!r.Auto)
        {
            if (ImGui.MenuItem(Words.EditNote, "", false, edit)) OpenChoices(r, true);
            if (ImGui.MenuItem(Words.CopyTheirCode(n)) && r.Code != null && Test == null) ImGui.SetClipboardText(r.Code);
        }
        if (r.Own)
        {
            if (ImGui.MenuItem(Words.UseDefaults, "", false, edit)) UseDefaults(r);
            Tip(Words.UseDefaultsTip(n));
        }
        if (r.Auto && r.Uid != null)
        {
            if (ImGui.MenuItem(Words.AddTheirCode(n), "", false, edit) && Test == null) Add(r.Uid);
            Tip(Words.AddTheirCodeTip(n));
        }
        if (!r.Auto)
        {
            ImGui.Separator();
            if (ImGui.MenuItem(Words.RemovePair(n), "", false, edit)) { removeRow = r; openNext = "##removepair"; }
        }
    }

    private void Target(nint actor)
    {
        foreach (var o in Plugin.Objects)
            if (o.Address == actor) { Plugin.Targets.Target = o; return; }
    }

    private void UseDefaults(Row r)
    {
        if (Test != null) return;
        if (r.Auto) slappy.AutoUseDefaults(r.Key);
        else slappy.SetPairChoices(r.Key, slappy.DefaultChoices);
    }

    private static float PopupW => 320 * S;

    private void Choices(IReadOnlyList<string> found)
    {
        if (choicesRow is not { } r) return;
        ImGui.SetNextWindowSize(new Vector2(PopupW, 0));
        using var popup = ImRaii.Popup("##pairchoices");
        if (!popup) return;
        // how the pair is now, the click changes it while the popup is open
        var live = (r.Auto ? AutoRows() : CodeRows()).FirstOrDefault(x => x.Key == r.Key) ?? r;
        var inner = ImGui.GetContentRegionAvail().X;
        Txt(Fit.Phrase("", live.Line1, "", inner, out var cut));
        if (cut) Tip(live.Line1);
        // where an auto pair comes from, and their code
        var second = r.Auto ? Words.SourceLine(Test != null ? null : Slappy.SyncSources.Of(live.AutoName), found, live.Code) : live.Code ?? "";
        TxtDim(Fit.Phrase("", second, "", inner, out var cut2));
        if (cut2) Tip(second);
        ImGui.Dummy(new Vector2(1, Gap));
        TxtDim(Words.AllowedWithoutAsking);
        var c = live.Choices;
        var values = new[] { c.Hands, c.Leash, c.Carry, c.Kiss, c.Undress, c.Dps };
        var changed = false;
        var x0 = ImGui.GetCursorPosX();
        for (var i = 0; i < values.Length; i++)
        {
            if (i % 2 == 1) ImGui.SameLine(x0 + inner / 2);
            var (label, tip) = Words.ChoiceRows[i];
            if (Check(label + "##ch" + i, ref values[i])) changed = true;
            Tip(tip);
            Fit.Check(label, inner / 2 - BoxWidth - Gap);
        }
        var touch = c.Touch;
        if (Check(Words.TouchReaches + "##touch", ref touch)) changed = true;
        Tip(Words.TouchReachesTip);
        Fit.Check(Words.TouchReaches, inner - BoxWidth);
        if (changed && Test == null)
        {
            var next = new PairChoices(values[0], values[1], values[2], values[3], values[4], values[5], touch);
            if (r.Auto) slappy.SetAutoChoices(r.Key, r.AutoName, next);
            else slappy.SetPairChoices(r.Key, next);
        }
        if (!r.Auto)
        {
            ImGui.Dummy(new Vector2(1, Gap));
            TxtDim(Words.NoteLabel);
            if (focusNote) { ImGui.SetKeyboardFocusHere(); focusNote = false; }
            if (Input("##note", Words.NoteHint, ref noteEdit, 40, inner) && Test == null) slappy.SetPairNote(r.Key, noteEdit);
            Fit.Inside("note hint", Words.NoteHint, inner - FramePadX * 2);
        }
        ImGui.Dummy(new Vector2(1, Gap));
        var defaults = ButtonWidth(null, Words.UseDefaults);
        if (Button("##defaults", null, Words.UseDefaults, new Vector2(defaults, H), enabled: live.Own && CanEdit, rim: true)) UseDefaults(live);
        Tip(live.Own ? Words.UseDefaultsTip(live.Short) : Words.AlreadyDefaults);
        var close = ButtonWidth(null, Words.Close);
        ImGui.SameLine(x0 + inner - close);
        if (Button("##close", null, Words.Close, new Vector2(close, H), rim: true)) ImGui.CloseCurrentPopup();
    }

    private void Confirm()
    {
        if (removeRow is not { } r) return;
        using var popup = ImRaii.Popup("##removepair");
        if (!popup) return;
        Txt(Words.RemoveAsk(r.Short));
        TxtDim(Words.RemoveNote);
        ImGui.Dummy(new Vector2(1, Gap));
        var bw = 90 * S;
        if (Button("##removeyes", null, Words.Remove, new Vector2(bw, H), danger: true))
        {
            if (Test == null)
            {
                slappy.RemovePair(r.Key);
                memory.Removed(r.Key);
            }
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##removeno", null, Words.Cancel, new Vector2(bw, H), rim: true)) ImGui.CloseCurrentPopup();
    }

    public static void MeasureCard(float width, float labelCol)
    {
        width -= labelCol;
        var typical = new SyncInfo(SyncState.Connected, "4,293 online", 0, 0, "");
        Plugin.Log.Information($"SelfTest Sync card: status {StatusWidth(typical):0} (\"12,345 online\" " +
            $"{StatusWidth(new SyncInfo(SyncState.Connected, "12,345 online", 0, 0, "")):0}), row room {width:0}, sync-off line beside " +
            $"{SyncOffFits(width, Words.SyncOffLine)}, one row with a typical code {OneRow(width, TypicalCode)} " +
            $"(chip {ChipWidth(TypicalCode):0} + field {FieldNeed:0} + Add pair {AddButtonWidth:0} + Pairs {PairsWidth:0} + gaps {Gap * 3:0})");
        Fit.CheckWidth(Words.SyncIsOff + " + " + Words.TurnOnSync, Fit.Width(Words.SyncIsOff) + Gap * 2 + ButtonWidth(null, Words.TurnOnSync), width);
        foreach (var code in new[] { WidestCode, "KX7PQ-M3WZA", null })
        {
            var x = OneRow(width, code) ? ChipOrLater(code) + Gap : 0;
            Fit.CheckWidth("sync row" + (x > 0 ? " (one row) " : " (field on its own row) ") + (code ?? Words.CodeLater) +
                ": field + Add pair + Pairs", x + FieldNeed + Gap + AddButtonWidth + Gap + PairsWidth, width);
            Fit.CheckWidth("code chip " + (code ?? Words.CodeLater), ChipOrLater(code), width);
            foreach (var r in Enum.GetValues<AddResult>()) Fit.CheckWrapped(Words.AddMessage(r, "Alexandrine"), width - x, 2);
        }
        Fit.Check(Words.FriendsCode, FieldNeed - FramePadX * 2);
        Fit.Check(Words.PairsButton, PairsWidth - Pad * 2);
        foreach (var s in Enum.GetValues<SyncState>())
            if (Words.SyncStatusTip(new SyncInfo(s, null, 0, 59, "")) is { } tip) Fit.CheckWrapped(tip, 320 * S, 4);
    }
}
