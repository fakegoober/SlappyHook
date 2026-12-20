using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// the dps settings, instead of slappy's own window. the dps buttons and preset on top, then a search and
/// one section at a time
/// </summary>
public sealed partial class DpsWindow : Window
{
    private readonly ISlappy slappy;
    private readonly Configuration config;
    private readonly Action openSlappyDps;
    private readonly Action openSlappyHoles;
    private readonly DpsRow dpsRow;
    private readonly SettingsDrawer drawer;
    private string query = "";
    private string presetName = "";
    private int presetDelete = -1;
    private bool askDelete;
    private readonly HashSet<string> sessionNew = new();
    private string? unknownFor;
    private Ctrl[] unknown = Array.Empty<Ctrl>();
    private float left;
    private readonly DpsGpose gpose;
    private readonly DpsGposeGrab grab;
    private readonly DpsHoles holes;
    private readonly DpsCages cages;

    /// <summary>its content shows in the dangle section</summary>
    public DangleWindow? Dangle { get; set; }

    /// <summary>for the self test</summary>
    public bool MeasureCatalogueNext { get; set; }

    private static readonly FontAwesomeIcon[] ViewIcons = { FontAwesomeIcon.List, FontAwesomeIcon.Stream, FontAwesomeIcon.Columns };

    public DpsWindow(ISlappy slappy, Configuration config, Action openSlappyDps, Action openSlappyHoles)
        : base(Words.DpsTitle + "###SlappyHookDps", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.slappy = slappy;
        this.config = config;
        this.openSlappyDps = openSlappyDps;
        this.openSlappyHoles = openSlappyHoles;
        dpsRow = new DpsRow(slappy, config);
        drawer = new SettingsDrawer(slappy);
        gpose = new DpsGpose(slappy, drawer);
        grab = new DpsGposeGrab(slappy);
        holes = new DpsHoles(slappy, drawer, gpose);
        cages = new DpsCages(slappy, drawer);
        DpsSections.OpenSection = SelectSection;
        pin = MakePin();
        buttonsHere = MakeSwitch(FontAwesomeIcon.ThLarge, 1, Words.MainButtons, Words.MainButtonsTip, () => config.DpsMainButtons, () => ShowMainButtons(!config.DpsMainButtons));
        autoOpen = MakeSwitch(FontAwesomeIcon.Play, 2, Words.OpenOnDpsStart, Words.OpenOnDpsStartTip, () => AutoOpens, FlipAutoOpen);
        side = new DpsSide(slappy);
        Size = new Vector2(420, 680);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    private bool Sidebar => config.DpsSectionView == 2;

    private float W => (Sidebar ? 560 : 400) * S;

    /// <summary>
    /// with the cards' edges and the scrollbar, which is always there so opening a section never changes
    /// the width
    /// </summary>
    private float AreaW => (LastSize.X > 0 ? LastSize.X : WidthUnits * S) - ImGui.GetStyle().WindowPadding.X * 2;

    private static float Bar => ImGui.GetStyle().ScrollbarSize;

    private const ImGuiWindowFlags Scrolls = ImGuiWindowFlags.AlwaysVerticalScrollbar;

    /// <summary>the same with or without a scrollbar</summary>
    private static float CardInner => ImGui.GetContentRegionAvail().X - CardPad;

    /// <summary>for the self test, has to be one per view</summary>
    public Dictionary<int, HashSet<int>> AreaWidths { get; } = new();

    private void SeenWidth()
    {
        if (!Fit.Measuring) return;
        var view = query.Trim().Length > 0 ? 9 : config.DpsSectionView;
        if (!AreaWidths.TryGetValue(view, out var set)) AreaWidths[view] = set = new HashSet<int>();
        set.Add((int)MathF.Round(CardInner));
    }

    public override void PreDraw()
    {
        Place();
        pushed = T.PushWindow("DPS window");
    }

    public override void PostDraw()
    {
        Theme.PopWindowStyle(pushed);
        DrawSide();
    }

    private static Theme T => Theme.Current;
    private (int, int) pushed;

    /// <summary>the gpose section with made up characters</summary>
    public bool TestGpose
    {
        get => gpose.Testing;
        set => gpose.Testing = grab.Testing = holes.Testing = value;
    }

    /// <summary>for the self test, in &lt;see cref="Words.HoleSamples"/&gt;</summary>
    public int HolesSample { get => holes.Sample; set => holes.Sample = value; }

    /// <summary>for the self test: the see-through was put on by the section</summary>
    public bool HolesApplied => holes.Applied;

    /// <summary>after every frame, so the section lets go when it isn't drawn</summary>
    public void AfterFrame() => holes.FrameEnd();

    public void HolesCleanup() => holes.Cleanup();

    /// <summary>opened with ctrl+alt+click, nothing is sent</summary>
    public bool Debugging { get; private set; }
    public int DebugState { get; private set; }

    /// <summary>for the self test</summary>
    public int DebugLinesDrawn { get; private set; }

    public void OpenDebug(int index)
    {
        Debugging = true;
        DebugLinesDrawn = 0;
        ShowSample(index);
        dpsRow.DryRun = drawer.DryRun = gpose.DryRun = grab.DryRun = holes.DryRun = cages.DryRun = true;
        IsOpen = true;
        BringToFront();
    }

    private void ShowSample(int index)
    {
        DebugState = Math.Clamp(index, 0, Words.DebugGposeStates.Length - 1);
        TestGpose = DebugState == 1;
        if (TestGpose) SelectSection("gpose");
    }

    public void EndDebug()
    {
        if (!Debugging) return;
        Debugging = false;
        TestGpose = false;
        dpsRow.DryRun = drawer.DryRun = gpose.DryRun = grab.DryRun = holes.DryRun = cages.DryRun = false;
    }

    /// <summary>the normal way, with the real state</summary>
    public void Open()
    {
        if (!AdultGuard.Allowed) return;
        EndDebug();
        IsOpen = true;
    }

    public override void OnClose()
    {
        EndDebug();
        side.Close();
    }

    private IReadOnlyList<DpsSection> Available()
    {
        var version = slappy.SlappyVersion;
        // with 18+ off only the ones that aren't 18+
        return DpsSections.All.Where(s => DpsSections.Has(version, s.Since) && (!s.GposeOnly || slappy.InGpose || TestGpose) &&
                                          (MainWindow.AdultOn || s.Sfw) &&
                                          (s.Body != SectionBody.NewFromSlappy || unknown.Length > 0)).ToList();
    }

    private Ctrl[] ControlsOf(DpsSection s) => s.Body == SectionBody.NewFromSlappy ? unknown : s.Controls;

    private IEnumerable<string> Keys(DpsSection s) => 
        new[] { s.Id }.Concat(ControlsOf(s).Where(drawer.Visible).Where(c => c.Field != null).Select(c => s.Id + "/" + c.Key));

    private void RefreshUnknown()
    {
        var key = slappy.Version ?? "";
        if (unknownFor == key) return;
        unknownFor = key;
        var known = new HashSet<string>(KnownSettings.Fields.Concat(KnownSettings.Ignored));
        unknown = slappy.UnknownSettings(known)
            .Select(u => new Ctrl { Kind = CtrlKind.Unknown, Label = SettingsDrawer.Humanize(u.Field), Field = u.Field, UnknownType = u.Type, Words = new[] { u.Field } })
            .ToArray();
        DpsSections.NewFromSlappy.Controls = unknown;
    }

    private void InitSeen()
    {
        if (config.SeenDpsInit && config.SeenDpsSections) return;
        // on the first run everything counts as seen, so nothing says new
        var fieldsSeen = config.SeenDps.Select(k => k.IndexOf('/') is var i and >= 0 ? k[(i + 1)..] : null).Where(f => f != null).ToHashSet();
        foreach (var s in DpsSections.All.Where(s => DpsSections.Has(slappy.SlappyVersion, s.Since)))
            foreach (var k in Keys(s))
            {
                var field = k.IndexOf('/') is var i and >= 0 ? k[(i + 1)..] : null;
                if (field == null ? !s.SlappyNew : !config.SeenDpsInit || fieldsSeen.Contains(field)) config.SeenDps.Add(k);
            }
        config.SeenDpsInit = true;
        config.SeenDpsSections = true;
        config.Save();
    }

    private bool IsNew(DpsSection s) => Keys(s).Any(k => !config.SeenDps.Contains(k));

    /// <summary>the new fields in it still say so until you reload</summary>
    private void MarkSeen(DpsSection s)
    {
        if (Fit.Measuring) return;   // the self test opens them all, that doesn't count
        var fresh = Keys(s).Where(k => !config.SeenDps.Contains(k)).ToList();
        if (fresh.Count == 0) return;
        foreach (var k in fresh) { sessionNew.Add(k); config.SeenDps.Add(k); }
        config.Save();
    }

    private Func<Ctrl, bool> NewCtrl(DpsSection s) => c => sessionNew.Contains(s.Id + "/" + c.Key);

    private static float DotSlot => 12 * S;
    private static float Slots => DotSlot;

    /// <summary>"New" and the in-use dot</summary>
    private void Marks(DpsSection s, float x)
    {
        Mark(s, x);
    }

    /// <summary>the longest label, half the width at most</summary>
    private float LabelColumn(float pane)
    {
        var labels = new[] { Words.Speed, Words.Preset, Words.Section }.Select(Fit.Width)
            .Concat(DpsSections.All.SelectMany(s => s.Controls).Concat(unknown).Where(drawer.Visible).Select(SettingsDrawer.LabelNeed));
        return MathF.Min(labels.Max() + Gap * 3, pane / 2);
    }

    private float SidebarWidth => DpsSections.All.Max(s => Fit.Width(s.Name)) + Slots + Pad * 2 + ImGui.GetStyle().WindowPadding.X * 2 + Bar;

    private float PaneWidth => Sidebar ? W - SidebarWidth - Gap : W;

    public override void Draw()
    {
        left = ImGui.GetCursorPosX();
        if (!slappy.Available)
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + W);
            Gui.Txt(Words.NotLoaded);
            ImGui.PopTextWrapPos();
            return;
        }
        if (Debugging)
        {
            var pick = DebugState;
            if (DebugMode.Line(left, W + CardPad * 2, Words.DebugGposeStates, ref pick)) ShowSample(pick);
            DebugLinesDrawn++;
        }
        RefreshUnknown();
        InitSeen();
        drawer.Column = LabelColumn(PaneWidth - (config.DpsSectionView == 1 ? Indent : 0));
        var off = !slappy.Enabled;
        var all = slappy.Now();
        var rows = all.Where(r => r.Kind is NowKind.Dps or NowKind.TestToy).ToList();
        DrawSections(off, all);
        if (!MeasureCatalogueNext) return;
        MeasureCatalogueNext = false;
        MeasureTexts();
    }

    /// <summary>a list of saved names with load, save and delete: the dps presets, the positions of configure holes</summary>
    private sealed record PresetKind(string Id, Func<IReadOnlyList<string>?> List, Func<int> Picked, Action<int> Load, Action<string> Save,
        Action<int> Delete, string None, string Empty, string SaveWord, string Missing, string Taken, Func<string, string> DeleteTip,
        Func<string, string> DeleteAsk, Func<string?>? SaveOff = null);

    private PresetKind DpsPresets => dpsPresets ??= new("dps", slappy.Presets, () => slappy.PresetPicked, slappy.LoadPreset, slappy.SavePreset,
        slappy.DeletePreset, Words.PresetNone, Words.PresetEmpty, Words.SavePreset, Words.PresetsMissing, Words.PresetTaken, Words.DeletePresetTip,
        Words.DeletePresetAsk, () => slappy.InGpose ? Words.SavePresetGpose : null);
    private PresetKind? dpsPresets;

    private PresetKind HolePresets => holePresets ??= new("holes",
        () => holes.Testing ? DpsHoles.SamplePositions(holes.Sample) : slappy.HolePresets(), () => holes.Testing ? -1 : slappy.HolePresetPicked,
        i => { if (slappy.HolePresets() is { } names && i < names.Count) holes.LoadPositions(i, names[i]); },
        name => { if (!holes.Testing) slappy.SaveHolePreset(name); }, i => { if (!holes.Testing) slappy.DeleteHolePreset(i); },
        Words.HolePresetNone, Words.HolePresetEmpty, Words.SaveHolePreset, Words.HolePresetsMissing, Words.HolePresetTaken,
        Words.DeleteHolePresetTip, Words.DeleteHolePresetAsk);
    private PresetKind? holePresets;

    private void PresetRow(bool off, float width) => PresetRow(DpsPresets, off, width);

    private void PresetRow(PresetKind kind, bool off, float width)
    {
        using var kid = ImRaii.PushId(kind.Id);
        var presets = kind.List();
        var x0 = ImGui.GetCursorPosX();
        if (presets == null)
        {
            ImGui.PushTextWrapPos(x0 + width);
            Gui.TxtDim(kind.Missing);
            ImGui.PopTextWrapPos();
            return;
        }
        float column = 0;
        var comboWidth = width - column - H - Gap;
        var picked = kind.Picked();
        var none = picked < 0 || picked >= presets.Count;
        var preview = none ? kind.None : Fit.Phrase("", presets[picked], "", ComboRoom(comboWidth), out _);
        Fit.Check(kind.None, ComboRoom(comboWidth));
        ImGui.SetNextItemWidth(comboWidth);
        using (ImRaii.Disabled(off))
        using (var combo = Combo("##preset", preview, placeholder: none))
        {
            if (combo)
            {
                if (presets.Count == 0) Gui.TxtDim(kind.Empty);
                for (var i = 0; i < presets.Count; i++)
                {
                    using var id = ImRaii.PushId(i);
                    // the delete button sits inside its right end
                    var full = ImGui.GetContentRegionAvail().X;
                    var x = ImGui.GetCursorPosX();
                    var mark = ImGui.GetTextLineHeight();
                    var name = Fit.Phrase("", presets[i], "", full - mark - FramePadX * 2, out var cut);
                    if (ImGui.Selectable(name, i == picked, ImGuiSelectableFlags.AllowItemOverlap, new Vector2(full, 0)) && !Debugging) kind.Load(i);
                    if (cut) Tip(presets[i]);
                    ImGui.SameLine(x + full - mark);
                    if (Icon("##delete", FontAwesomeIcon.Times, kind.DeleteTip(presets[i]), size: mark))
                    {
                        presetDelete = i;
                        askDelete = true;
                        ImGui.CloseCurrentPopup();
                    }
                }
            }
        }
        ImGui.SameLine(0, Gap);
        var saveOff = kind.SaveOff?.Invoke();
        if (Icon("##savepreset", FontAwesomeIcon.Save, saveOff ?? kind.SaveWord, !off && saveOff == null))
        {
            presetName = picked >= 0 && picked < presets.Count ? presets[picked] : "";
            ImGui.OpenPopup("##savepresetpopup");
        }
        SavePopup(kind, presets);
        DeletePopup(kind, presets);
    }

    private void SavePopup(PresetKind kind, IReadOnlyList<string> presets)
    {
        using var popup = ImRaii.Popup("##savepresetpopup");
        if (!popup) return;
        Gui.Txt(kind.SaveWord);
        if (ImGui.IsWindowAppearing()) ImGui.SetKeyboardFocusHere();
        var enter = Input("##presetname", Words.PresetName, ref presetName, 64, 260 * S, ImGuiInputTextFlags.EnterReturnsTrue);
        var name = presetName.Trim();
        var taken = presets.Contains(name);
        if (taken)
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 260 * S);
            Gui.TxtDim(kind.Taken);
            ImGui.PopTextWrapPos();
        }
        var saveWord = taken ? Words.ReplaceIt : Words.Save;
        if (Button("##savepresetdo", null, saveWord, new Vector2(ButtonWidth(null, saveWord), H), enabled: name.Length > 0) || (enter && name.Length > 0))
        {
            if (!Debugging) kind.Save(name);
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##savepresetcancel", null, Words.Cancel, new Vector2(ButtonWidth(null, Words.Cancel), H))) ImGui.CloseCurrentPopup();
    }

    private void DeletePopup(PresetKind kind, IReadOnlyList<string> presets)
    {
        if (askDelete) { askDelete = false; ImGui.OpenPopup("##deletepreset"); }
        using var popup = ImRaii.Popup("##deletepreset");
        if (!popup) return;
        if (presetDelete < 0 || presetDelete >= presets.Count) { ImGui.CloseCurrentPopup(); return; }
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 300 * S);
        Gui.Txt(kind.DeleteAsk(presets[presetDelete]));
        ImGui.PopTextWrapPos();
        if (Button("##deleteyes", FontAwesomeIcon.Trash, Words.Delete, new Vector2(ButtonWidth(FontAwesomeIcon.Trash, Words.Delete), H), danger: true))
        {
            if (!Debugging) kind.Delete(presetDelete);
            presetDelete = -1;
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##deleteno", null, Words.Cancel, new Vector2(ButtonWidth(null, Words.Cancel), H))) { presetDelete = -1; ImGui.CloseCurrentPopup(); }
    }

    private void SearchRow(float width)
    {
        var buttons = 2;
        var was = query;
        Search("##search", Words.SearchDps, ref query, width - buttons * (H + Gap));
        Ui.Tutorial.Mark("dpssearch", ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        Fit.Check(Words.SearchDps, SearchRoom(width - buttons * (H + Gap)));
        if (query != was && query.Trim().Length > 0) Fold(false);   // typing shows what it finds
        ImGui.SameLine(0, Gap);
        var folded = config.DpsFolded;
        if (Icon("##fold", folded ? FontAwesomeIcon.AngleDoubleDown : FontAwesomeIcon.AngleDoubleUp, folded ? Words.UnfoldSettings : Words.FoldSettings))
            Fold(!folded);
        ImGui.SameLine(0, Gap);

        var view = Math.Clamp(config.DpsSectionView, 0, 2);
        if (Icon("##view", ViewIcons[view], Words.ShowSectionsAsTip(Words.SectionViews[view]) + ("\n" + Words.DefaultSizeTip))) ImGui.OpenPopup("##viewpopup");
        Ui.Tutorial.Mark("dpsstyle", ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) ResetSize();
        using var popup = ImRaii.Popup("##viewpopup");
        if (!popup) return;
        Gui.TxtDim(Words.ShowSectionsAs);
        foreach (var i in Words.SectionOrder)
        {
            using (ImRaii.PushFont(UiBuilder.IconFont)) Gui.Txt(ViewIcons[i].ToIconString());
            ImGui.SameLine();
            if (ImGui.Selectable(Words.SectionViews[i], i == view)) 
            {
                config.DpsSectionView = i;
                if (i == 1) config.DpsSection = "";
                config.Save();
            }
        }
    }

    private const float IndentUnits = 16;
    private static float Indent => IndentUnits * S;

    private DpsSection Current(IReadOnlyList<DpsSection> sections) =>
        sections.FirstOrDefault(s => s.Id == config.DpsSection) ?? sections[0];

    private void Select(DpsSection s)
    {
        config.DpsSection = s.Id;
        config.Save();
    }

    /// <summary>sections, then tools</summary>
    private void EntryList(IReadOnlyList<DpsSection> sections, DpsSection current, float width)
    {
        var x0 = ImGui.GetCursorPosX();
        void Entry(DpsSection s)
        {
            using var id = ImRaii.PushId(s.Id);
            var name = ListName(s);
            Fit.Check(name, width - Slots - (0) - ListPad);
            if (ListEntry(name, s == current, width - Slots - Gap)) Select(s);
            Stripe(s);
            if (name != s.Name) Tip(s.Name);
            Marks(s, x0 + width - Slots);
        }
        foreach (var s in sections.Where(s => !s.Tool)) Entry(s);
        Rule(width);
        foreach (var s in sections.Where(s => s.Tool)) Entry(s);
    }

    /// <summary>a thin stripe in its colour</summary>
    private void Stripe(DpsSection s)
    {
        if (!config.ColourDps || Theme.SectionColours(s.Id) is not { } c) return;
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        ImGui.GetWindowDrawList().AddRectFilled(min + new Vector2(0, 3 * S), new Vector2(min.X + 3 * S, max.Y - 3 * S), Theme.U32(c.Accent), 1.5f * S);
    }

    private void InUseFirst(IReadOnlyList<DpsSection> sections, float height)
    {
        ImGui.SetCursorPosX(left - CardPad);
        var top = ImGui.GetCursorPosY();
        using var child = ImRaii.Child("##inusefirst", new Vector2(AreaW, height), false, Scrolls);
        if (!child) return;
        PadIn();
        SeenWidth();
        openBody = 0;
        InUseFirstList(sections);
        WantsList(top);
        PadOut();
    }

    private void InUseFirstList(IReadOnlyList<DpsSection> sections)
    {
        var inUse = sections.Where(s => !s.Tool && Lit(s)).ToList();
        var rest = sections.Where(s => !s.Tool && !inUse.Contains(s)).ToList();
        if (inUse.Count > 0)
        {
            Gui.TxtDim(Words.InUseNow);
            foreach (var s in inUse) Header(s);
            Gui.TxtDim(Words.Other);
        }
        foreach (var s in rest) Header(s);
        Gui.TxtDim(Words.Tools);
        foreach (var s in sections.Where(s => s.Tool)) Header(s);
    }

    /// <summary>a row with an arrow. one is open at a time, another click closes it</summary>
    private void Header(DpsSection s)
    {
        using var id = ImRaii.PushId(s.Id);
        var open = config.DpsSection == s.Id;
        var width = CardInner;
        var x0 = ImGui.GetCursorPosX();
        // the open row and its content are one card
        var rowH = T.Cards ? H + 2 * S : H;
        var past = 0;
        var inset = T.Cards ? 6 * S : 0;
        if (open && T.Cards && false) BeginCard(T.DpsWindow, width, padTop: false, roundingUnits: 8);
        var at = ImGui.GetCursorScreenPos() - new Vector2(past, 0);
        var size = new Vector2(width + past * 2, rowH);
        ImGui.SetCursorScreenPos(at);
        var clickedHeader = ImGui.InvisibleButton("##header", size);
        Stripe(s);
        if (clickedHeader)
        {
            config.DpsSection = open ? "" : s.Id;
            config.Save();
        }
        var hovered = ImGui.IsItemHovered();
        var name = ListName(s);
        Tip(open ? Words.CloseSection : name != s.Name ? s.Name : null);
        var draw = ImGui.GetWindowDrawList();
        if (T.Cards)
        {
            var rounding = 8 * S;
            draw.AddRectFilled(at, at + size, Theme.U32(Theme.Faded(T.Text, (open ? 0.12f : 0.06f) + (hovered ? 0.04f : 0))), rounding);
        }
        else if (open || hovered)
            draw.AddRectFilled(at, at + size, Theme.U32(hovered ? T.SectionRowHover : T.SectionRow), ImGui.GetStyle().FrameRounding);
        var p = at + new Vector2(CardPad + (T.Cards ? 0 : Gap * 2), 0) - new Vector2(CardPad - past - inset, 0);
        var caret = open ? FontAwesomeIcon.CaretDown : FontAwesomeIcon.CaretRight;
        GlyphAt(draw, new Vector2(p.X + Indent / 2 - Gap, p.Y + rowH / 2), caret, T.Cards && (open || hovered) ? T.Text : T.TextDim);
        var ts = ImGui.CalcTextSize(name);
        draw.AddText(new Vector2(p.X + Indent, p.Y + (rowH - ts.Y) / 2), Theme.U32(T.Text), name);
        Fit.Check(name, width - Indent - inset * 2 - Slots - Gap);
        // in the middle of the row
        var after = ImGui.GetCursorPos();
        ImGui.SetCursorPos(new Vector2(x0, after.Y - rowH - ImGui.GetStyle().ItemSpacing.Y + (rowH - ImGui.GetTextLineHeight()) / 2));
        ImGui.Dummy(new Vector2(1, 0));
        Marks(s, x0 + width - inset - Slots);
        ImGui.SetCursorPos(after);
        if (!open) return;
        var bodyTop = ImGui.GetCursorPosY();
        if (T.Cards)
        {
            ImGui.Dummy(new Vector2(1, MathF.Max(0, 8 * S - ImGui.GetStyle().ItemSpacing.Y)));
            Body(s, width);
            ImGui.Dummy(new Vector2(1, Gap));
            openBody = ImGui.GetCursorPosY() - bodyTop;
            return;
        }
        ImGui.Indent(Indent);
        Body(s, width - Indent);
        ImGui.Unindent(Indent);
        ImGui.Dummy(new Vector2(1, Gap));
        openBody = ImGui.GetCursorPosY() - bodyTop;
    }

    private void Body(DpsSection s, float width)
    {
        MarkSeen(s);
        using var id = ImRaii.PushId(s.Id);
        drawer.Accent = T.DpsWindow;
        Gui.BarFill = config.ColourDps && T.Cards ? Theme.SectionColours(s.Id)?.Fill : null;
        try { BodyOf(s, width); }
        finally { drawer.Accent = null; Gui.BarFill = null; }
    }

    /// <summary>slappy's Reset on its section bar (OptionsWindow.cs:694), as the section's last row</summary>
    private void SectionReset(DpsSection s, float width)
    {
        if (s.SlappyIndex is not { } index) return;
        var has = Debugging || slappy.SectionResets(index);
        var same = !Debugging && has && slappy.SectionIsDefault(index);
        // slappy resets the edited character's copy, but the dangle window shows your own
        var otherCopy = !Debugging && s.Body == SectionBody.Dangle && slappy.InGpose && slappy.PoseEditing != 0;
        var why = !has ? Words.MissingFeature : otherCopy ? Words.SectionResetDangleGpose : same ? Words.AlreadyDefault : null;
        ImGui.Dummy(new Vector2(1, Gap));
        var w = ButtonWidth(FontAwesomeIcon.UndoAlt, Words.SectionReset);
        Fit.CheckWidth(Words.SectionReset, w, width);
        if (Button("##sectionreset", FontAwesomeIcon.UndoAlt, Words.SectionReset, new Vector2(w, H), enabled: why == null, danger: true))
            ImGui.OpenPopup("##sectionresetask");
        Tip(why ?? Words.SectionResetTip(s.Name));
        // as Reset stats: it can't be undone
        using var popup = ImRaii.Popup("##sectionresetask");
        if (!popup) return;
        Gui.Txt(Words.SectionResetAsk(s.Name));
        Gui.TxtDim(Words.CantUndo);
        if (Button("##sectionresetyes", null, Words.SectionResetYes, new Vector2(ButtonWidth(null, Words.SectionResetYes), H), danger: true))
        {
            if (!Debugging) slappy.ResetSection(index);
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##sectionresetno", null, Words.Cancel, new Vector2(ButtonWidth(null, Words.Cancel), H))) ImGui.CloseCurrentPopup();
    }

    private void BodyOf(DpsSection s, float width)
    {
        // in gpose, unless they're always yours
        if (s.Body is SectionBody.Controls or SectionBody.NewFromSlappy && s != DpsSections.TestToy) gpose.EditingBar(width);
        if (s == DpsSections.Penis && !Debugging) slappy.PenisSettingsShown();
        RunningSpeeds(s, width);
        switch (s.Body)
        {
            case SectionBody.Controls:
                drawer.Draw(s.Controls, width, NewCtrl(s));
                SectionReset(s, width);
                break;
            case SectionBody.NewFromSlappy:
                Note(Words.NewFromSlappyNote, width);
                drawer.Draw(unknown, width, NewCtrl(s));
                break;
            case SectionBody.ConfigureHoles when holes.Here:
                gpose.EditingBar(width);
                holes.Draw(width, w => PresetRow(HolePresets, false, w));
                break;
            case SectionBody.ConfigureHoles:
                // a slappy without what it needs: its own window
                Note(Words.ConfigureHolesNote, width);
                Fit.Check(Words.OpenConfigureHoles, width - Pad * 2);
                if (Button("##holes", null, Words.OpenConfigureHoles, new Vector2(ButtonWidth(null, Words.OpenConfigureHoles), H)) && !Debugging)
                    openSlappyHoles();
                Tip(Words.OpenConfigureHolesTip);
                break;
            case SectionBody.Cages:
                cages.Draw(width);
                break;
            case SectionBody.Dangle:
                if (Dangle != null)
                {
                    // sample settings, nothing is written
                    var was = Dangle.TestMode;
                    Dangle.TestMode |= Debugging;
                    try { Dangle.DrawEmbedded(width); }
                    finally { Dangle.TestMode = was; }
                }
                SectionReset(s, width);
                break;
            case SectionBody.Gpose:
                gpose.Draw(width);
                break;
            case SectionBody.GposeGrab:
                gpose.EditingBar(width);
                grab.Draw(width);
                break;
            default:
                drawer.Draw(s.Controls, width, NewCtrl(s));
                break;
        }
    }

    private static void Note(string text, float width)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        Gui.TxtDim(text);
        ImGui.PopTextWrapPos();
    }

    private static bool Matches(string? text, string q) => text != null && text.Contains(q, StringComparison.OrdinalIgnoreCase);

    private void Results(IReadOnlyList<DpsSection> sections, string q)
    {
        var any = false;
        var width = CardInner;
        foreach (var s in sections)
        {
            using var id = ImRaii.PushId(s.Id);
            // one card per section
            var accent = T.DpsWindow;
            var carded = false;
            void Card()
            {
                if (carded) return;
                carded = true;
            }
            var whole = Matches(s.Name, q) || s.Words.Any(w => Matches(w, q));
            var controls = ControlsOf(s);
            if (s.Body is SectionBody.Controls or SectionBody.NewFromSlappy && controls.Length > 0)
            {
                string? group = null;
                string? shownHeading = null;
                var hands = false;
                foreach (var c in controls.Where(drawer.Visible))
                {
                    if (c.Kind == CtrlKind.Group) { group = c.Label; continue; }
                    if (c.Kind == CtrlKind.HandPick) continue;
                    if (!whole && !Matches(c.Label, q) && !c.Words.Any(w => Matches(w, q)) && !Matches(group, q)) continue;
                    var heading = group != null ? $"{ListName(s)}: {group}" : ListName(s);
                    if (heading != shownHeading)
                    {
                        Card();
                        ResultHeading(heading, width, accent, s);
                        shownHeading = heading;
                    }
                    if (!hands && c.Field?.Contains("{h}") == true)
                    {
                        hands = true;
                        drawer.Draw(controls.Where(x => x.Kind == CtrlKind.HandPick).ToList(), width);
                    }
                    drawer.Accent = accent;
                    // they keep their section's colour
                    Gui.BarFill = config.ColourDps && T.Cards ? Theme.SectionColours(s.Id)?.Fill : null;
                    drawer.Draw(new[] { c }, width, NewCtrl(s));
                    Gui.BarFill = null;
                    drawer.Accent = null;
                    any = true;
                }
            }
            else if (whole)
            {
                Card();
                ResultHeading(ListName(s), width, accent, s);
                Body(s, width);
                any = true;
            }
            if (carded && false) EndCard(rule: false);
        }
        if (!any) Gui.TxtDim(Words.NothingFound);
    }

    private void ResultHeading(string text, float width, Accent accent, DpsSection s)
    {
        ImGui.Dummy(new Vector2(1, Gap));
        Gui.Txt(text);
        if (config.ColourDps && Theme.SectionColours(s.Id) is { } c)
        {
            var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            ImGui.GetWindowDrawList().AddRectFilled(new Vector2(min.X - 7 * S, min.Y + 1 * S), new Vector2(min.X - 4 * S, max.Y - 1 * S), Theme.U32(c.Accent), 1.5f * S);
        }
        Fit.Check(text, width);
        var p = ImGui.GetCursorScreenPos();
        Gui.HairLine(ImGui.GetWindowDrawList(), p, p + new Vector2(width, 0), Theme.U32(T.Separator));
        ImGui.Dummy(new Vector2(width, Gap));
    }

    /// <summary>for the self test</summary>
    public void SelectSection(string id) => config.DpsSection = id;
}
