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

/// <summary>what the small windows share: width, rows, cards, sample data, and closing when they're empty</summary>
public abstract partial class SmallWindow : Window
{
    protected readonly ISlappy slappy;
    private readonly float width;
    protected float left;
    /// <summary>as wide as the longest label</summary>
    protected float Col;

    /// <summary>for the self test</summary>
    public bool MeasureCatalogueNext { get; set; }

    protected SmallWindow(ISlappy slappy, string title, string id, float width)
        : base(title + "###" + id, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse)
    {
        this.slappy = slappy;
        this.width = width;
    }

    private float? embedded;
    protected float W => embedded ?? (FixedWidth ? width * S : wide);

    /// <summary>inside another window (dangle in the dps settings)</summary>
    public void DrawEmbedded(float w)
    {
        embedded = w;
        try
        {
            left = ImGui.GetCursorPosX();
            Col = MathF.Min(Labels.DefaultIfEmpty("").Max(Fit.Width) + Gap * 3, W / 2);
            if (slappy.Available) Body();
            MeasureCatalogueNext = false;
        }
        finally { embedded = null; }
    }

    protected abstract IEnumerable<string> Labels { get; }

    public override void PreDraw()
    {
        if (!FixedWidth)
        {
            MeasureWidth();
            if (PlaceAt is { } at) ImGui.SetNextWindowPos(at, ImGuiCond.Always);
        }
        PlaceAt = null;
        ImGui.SetNextWindowContentSize(new Vector2(W + CardPad * 2, 0));
        pushed = Theme.Current.PushWindow(WindowName);
    }

    public override void PostDraw() => Theme.PopWindowStyle(pushed);

    private (int, int) pushed;

    /// <summary>together's colour, dangle has fun's</summary>
    protected virtual Accent Accent => Theme.Current.Together;

    /// <summary>for the self test</summary>
    public Vector2 LastSize { get; private set; }
    /// <summary>the size it'll have once its part is done opening or closing</summary>
    public Vector2 RestSize => LastSize + new Vector2(0, restDrawn);
    private float restDrawn, restNext;
    public Vector2 LastPos { get; private set; }

    protected ImGuiWindowPtr Self { get; private set; }
    protected bool Focused { get; private set; }

    /// <summary>the side box only draws in the same frame</summary>
    public int DrawnFrame { get; private set; } = -1;

    /// <summary>opened with the cog, null if it has none</summary>
    public virtual SidePanel? Side => null;

    /// <summary>for the self test</summary>
    public Vector2? SideSize => Side is { IsOpen: true } p && p.DrawnFrame >= DrawnFrame - 1 && DrawnFrame >= 0 ? p.LastSize : null;

    /// <summary>also ends the sample data</summary>
    public override void OnClose()
    {
        if (Side != null) Side.IsOpen = false;
        EndDebug();
    }

    /// <summary>opened with ctrl+alt+click: <see cref="Samples"/>, and nothing is sent</summary>
    public bool Debugging { get; private set; }

    /// <summary>index into <see cref="SampleNames"/></summary>
    public int DebugState { get; private set; }

    /// <summary>for the self test</summary>
    public int DebugLinesDrawn { get; private set; }

    public virtual string[] SampleNames => Array.Empty<string>();

    /// <summary>goes through Testing, so nothing is written</summary>
    protected virtual void ApplySample(int index) { }

    protected virtual void ClearSample() { }

    /// <summary>so a new sample isn't taken for someone arriving or saying no</summary>
    protected virtual void ResetTracking() { }

    public void OpenDebug(int index)
    {
        Debugging = true;
        DebugLinesDrawn = 0;
        ShowSample(index);
        IsOpen = true;
        BringToFront();
    }

    private void ShowSample(int index)
    {
        DebugState = Math.Clamp(index, 0, Math.Max(0, SampleNames.Length - 1));
        ResetTracking();
        ApplySample(DebugState);
    }

    /// <summary>the real state again</summary>
    public void EndDebug()
    {
        if (!Debugging) return;
        Debugging = false;
        ClearSample();
        ResetTracking();
        if (Side != null) Side.IsOpen = false;
    }

    /// <summary>at the end of the row, lit while the box is open</summary>
    protected void SideCog(string show, string hide, bool enabled = true, string? why = null)
    {
        if (Side is not { } side) return;
        var open = side.IsOpen && enabled;
        var tip = !enabled ? why ?? show : open ? hide : show;
        if (Icon("##sidecog", FontAwesomeIcon.Cog, Debugging ? tip : DebugMode.Tip(tip), enabled, lit: open, size: H, accent: Accent) && enabled && !DebugMode.Held)
            side.IsOpen = !side.IsOpen;
        // ctrl+alt+click, also on a greyed cog
        if (!Debugging && DebugMode.Clicked() && SideSample >= 0)
        {
            OpenDebug(SideSample);
            side.IsOpen = true;
        }
    }

    /// <summary>the sample with something in the side box, -1 for none</summary>
    protected virtual int SideSample => -1;

    /// <summary>greyed, so the card keeps its height</summary>
    protected static void EmptyCombo(string id, float width, string tip)
    {
        using (ImRaii.Disabled())
        {
            ImGui.SetNextItemWidth(width);
            using var combo = Gui.Combo(id, Words.Style, placeholder: true);
        }
        Tip(tip);
    }

    public sealed override void Draw()
    {
        LastSize = ImGui.GetWindowSize();
        // the size is the one the last frame's content asked for
        (restDrawn, restNext) = (restNext, 0);
        LastPos = ImGui.GetWindowPos();
        Self = ImGuiP.GetCurrentWindow();
        Focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        left = ImGui.GetCursorPosX();
        if (Debugging)
        {
            var pick = DebugState;
            if (DebugMode.Line(left, W + CardPad * 2, SampleNames, ref pick)) ShowSample(pick);
            DebugLinesDrawn++;
        }
        Col = MathF.Min(Labels.DefaultIfEmpty("").Max(Fit.Width) + Gap * 3, W / 2);
        if (!slappy.Available && !Testing)
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + W);
            Gui.Txt(Words.NotLoaded);
            ImGui.PopTextWrapPos();
            return;
        }
        DrawnFrame = ImGui.GetFrameCount();
        PadIn();
        left += CardPad;
        BeginCard(Accent, W);
        if (Theme.Current.Cards) TextIn = BarPad;
        using var pad = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(FramePadX, ImGui.GetStyle().FramePadding.Y), Theme.Current.Cards);
        try
        {
            Body();
        }
        finally
        {
            TextIn = null;
            EndCard(rule: false, last: true);
            PadOut();
        }
        CloseAfterSlappy();
        if (MeasureCatalogueNext)
        {
            MeasureCatalogueNext = false;
            if (FixedWidth) MeasureCatalogue();
        }
    }

    protected abstract void Body();

    protected virtual bool CloseWhenEmpty => false;

    /// <summary>made up state, so clicks do nothing</summary>
    public virtual bool Testing => false;

    protected virtual void MeasureCatalogue() { }

    /// <summary>leaves the cursor where the control goes</summary>
    protected void Label(string label, string? tip = null)
    {
        Fit.Check(label, Col - Gap * 2);
        ImGui.SetCursorPosX(left);
        RowText(label);
        Tip(tip);
        ImGui.SameLine(left + Col);
    }

    protected float ControlWidth => W - Col;

    /// <summary>the name gets cut if it has to</summary>
    protected void GroupHeading(string before, string name = "", string after = "", string? tip = null, float toolsWidth = 0)
    {
        ImGui.SetCursorPosX(left);
        var text = Fit.Phrase(before, name, after, W - toolsWidth, out var cut);
        RowText(text, colour: Theme.Current.Tint(Accent));
        var t = cut ? name + (tip != null ? "\n" + tip : "") : tip;
        Tip(t);
    }

    /// <summary>a line, or the next card</summary>
    protected void Line()
    {
        if (Theme.Current.Cards && embedded == null)
        {
            EndCard(rule: false);
            BeginCard(Accent, W);
            return;
        }
        ImGui.SetCursorPosX(left);
        Rule(W);
    }

    /// <summary>reset is slappy's default, right click puts it back and counts as an edit</summary>
    protected bool SliderAt(string id, ref float value, float min, float max, string format, float w, string? tip, bool enabled = true,
        ResetTo? reset = null)
    {
        CheckSlider(id, format, min, max, w);
        bool changed;
        using (ImRaii.Disabled(!enabled))
            changed = Slider(id, ref value, min, max, format, w, flags: ImGuiSliderFlags.AlwaysClamp);
        Tip(reset != null && enabled ? (tip != null ? tip + "\n" : "") + Words.RightClickReset : tip);
        EditDone = ImGui.IsItemDeactivatedAfterEdit();
        if (reset is not { } r) return changed && enabled;
        if (enabled && ResetMenu.Draw(id, SettingsDrawer.Show(format, value), r))
        {
            value = r.Value;
            changed = true;
            EditDone = true;
        }
        return changed && enabled;
    }

    /// <summary>true when you let go, or after a reset</summary>
    protected bool EditDone { get; private set; }

    /// <summary>from a fresh copy of slappy's settings, null if unknown</summary>
    protected ResetTo? DefaultOf(string field, float scale, string format) =>
        slappy.DefaultSetting(field) is { } v ? new ResetTo(Convert.ToSingle(v) * scale, format) : null;

    protected static void Dim(string text, float room)
    {
        Fit.Check(text, room);
        Gui.TxtDim(text);
    }

    /// <summary>lit has a ring too, not only a colour</summary>
    protected static bool Ball(string id, Vector3? colour, bool lit, string tip, bool any = false)
    {
        var size = 22 * S;
        var at = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(size, size));
        var draw = ImGui.GetWindowDrawList();
        var centre = at + new Vector2(size / 2);
        var r = size / 2 - 3 * S;
        if (any && colour == null)
        {
            var slices = Theme.Current.AnySlices;
            for (var k = 0; k < 3; k++)
            {
                var from = -MathF.PI / 2 + k * MathF.Tau / 3;
                draw.PathLineTo(centre);
                draw.PathArcTo(centre, r, from, from + MathF.Tau / 3, 12);
                draw.PathFillConvex(ImGui.GetColorU32(slices[k]));
            }
        }
        else draw.AddCircleFilled(centre, r, Theme.U32(colour is { } dye ? Theme.Dye(dye) : Theme.Current.NoDye));
        draw.AddCircle(centre, size / 2 - 1 * S, Theme.U32(lit ? Theme.Current.PickRing : Theme.Current.Border), 0, lit ? 2 * S : 1 * S);
        Tip(tip);
        return clicked;
    }

    private readonly Glide[] columns = new Glide[2];
    private float wide;
    private int widthFrame = -10;

    /// <summary>next to the open windows</summary>
    public Vector2? PlaceAt { get; set; }

    /// <summary>the gap, or the swap button</summary>
    protected virtual float Between => Gap;

    /// <summary>for the longest name in each</summary>
    protected virtual (float Left, float Right) ColumnNeeds() => (0, 0);

    /// <summary>for its own words</summary>
    protected virtual float WordsNeed() => 0;

    /// <summary>null if it has none</summary>
    protected virtual (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf => null;

    protected Part KeysPart() => new(Words.KeysPart, Words.KeysPartTip, () =>
    {
        if (KeysOf is { } k) KeyBlock.Draw(slappy, k.Keys, k.Command, left, W, Testing || Debugging, k.NoKey);
    });

    /// <summary>a set width instead of one from the names</summary>
    protected virtual bool FixedWidth => false;

    /// <summary>drawn in the dps settings</summary>
    protected bool Embedded => embedded != null;

    protected float ColumnWidth(int column) => embedded != null ? (W - Between) / 2 : MathF.Round(columns[column].At);

    private void MeasureWidth()
    {
        var frame = ImGui.GetFrameCount();
        var snap = widthFrame < frame - 1;
        widthFrame = frame;
        var least = MathF.Max(240 * S - ImGui.GetStyle().WindowPadding.X * 2 - CardPad * 2, WordsNeed());
        if (KeysOf is { } keys) least = MathF.Max(least, KeyBlock.Need(keys.Keys, keys.Command));
        least = MathF.Max(least, partsNeed);
        var column = MathF.Ceiling((least - Between) / 2);
        var (a, b) = ColumnNeeds();
        columns[0].Step(MathF.Max(column, MathF.Ceiling(a)), snap);
        columns[1].Step(MathF.Max(column, MathF.Ceiling(b)), snap);
        wide = ColumnWidth(0) + ColumnWidth(1) + Between;
    }

    /// <summary>a button that opens a part of the window</summary>
    protected sealed record Part(string Name, string Tip, Action Draw);

    private string? openPart, drawnPart;
    private float partsNeed;
    private Glide partHeight;
    private readonly Dictionary<string, float> partHeights = new();
    private int partFrame = -10;

    public string? OpenPart => openPart;

    /// <summary>closes the one that's open</summary>
    public void ShowPart(string? name) => openPart = name;

    protected void TogglePart(string name) => openPart = openPart == name ? null : name;

    /// <summary>reset adds an icon at the end</summary>
    protected void Parts(Part[] parts, (bool Shown, string Tip, Action Do)? reset = null)
    {
        ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorPosX(left);
        var top = ImGui.GetCursorPos();
        partsNeed = parts.Length * parts.Max(p => OpenerNeed(p.Name)) + (parts.Length - 1) * Gap;
        // the first frame doesn't know their width yet
        var each = (MathF.Max(W, partsNeed) - (parts.Length - 1) * Gap) / parts.Length;
        for (var i = 0; i < parts.Length; i++)
        {
            ImGui.SetCursorPos(top + new Vector2(i * (each + Gap), 0));
            if (Opener("##open" + parts[i].Name, parts[i].Name, new Vector2(each, H), openPart == parts[i].Name))
                PartClicked(parts[i].Name);
            Tip(parts[i].Tip);
            // on the last button's right end
            if (reset is { Shown: true }) ImGui.SetItemAllowOverlap();
        }
        if (reset is { Shown: true } r)
        {
            ImGui.SetCursorPos(top + new Vector2(W - H, 0));
            if (Icon("##resetpart", FontAwesomeIcon.UndoAlt, r.Tip)) r.Do();
        }
        ImGui.SetCursorPos(top + new Vector2(0, H + ImGui.GetStyle().ItemSpacing.Y));

        var frame = ImGui.GetFrameCount();
        var snap = partFrame < frame - 1;
        partFrame = frame;
        if (openPart != null) drawnPart = openPart;
        var part = parts.FirstOrDefault(p => p.Name == drawnPart);
        if (part == null) return;
        var full = partHeights.GetValueOrDefault(part.Name);
        var h = partHeight.Step(openPart != null ? MathF.Max(full, 1) : 0, snap && full > 0);
        if (openPart == null && h < 1) return;
        var drawn = MathF.Max(1, MathF.Round(h));
        restNext = openPart == null ? -drawn - ImGui.GetStyle().ItemSpacing.Y : full > 0 ? MathF.Max(1, MathF.Round(full)) - drawn : 0;
        // in a child, so it's cut off while it opens. the bit of room is for the rings around picked colours
        var room = 2 * S;
        ImGui.SetCursorPosX(left - room);
        var keep = left;
        using (var child = ImRaii.Child("##part", new Vector2(W + room * 2, drawn), false,
                   ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground))
        {
            if (child)
            {
                ImGui.SetCursorPos(new Vector2(room, Gap));
                left = room;
                using (ImRaii.PushIndent(room, false)) part.Draw();
                partHeights[part.Name] = ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y + 1 * S;
            }
        }
        left = keep;
        ImGui.SetCursorPosX(left);
    }

    protected virtual void PartClicked(string name) => TogglePart(name);

    /// <summary>you didn't open it, so it closes when it's empty</summary>
    public bool OpenedBySlappy { get; set; }

    protected virtual bool HasSomeone => true;
    private bool hadSomeone;

    private void CloseAfterSlappy()
    {
        if (hadSomeone && !HasSomeone && OpenedBySlappy && CloseWhenEmpty && !Testing) IsOpen = false;
        hadSomeone = HasSomeone;
    }

    /// <summary>the row's cog closes it then</summary>
    public virtual bool Shows(NowRow row) => true;

    /// <summary>trail is kept free at the end</summary>
    protected void PillRow(float trail, params (string Id, string Label, string? Tip, bool Enabled, Action Do, Action? Right)[] buttons)
    {
        ImGui.SetCursorPosX(left);
        var each = (W - trail - (buttons.Length - 1) * Gap) / buttons.Length;
        for (var i = 0; i < buttons.Length; i++)
        {
            if (i > 0) ImGui.SameLine(left + i * (each + Gap));
            var b = buttons[i];
            if (Button(b.Id, null, b.Label, new Vector2(each, H), enabled: b.Enabled)) b.Do();
            if (b.Right != null && ImGui.IsItemClicked(ImGuiMouseButton.Right)) b.Right();
            Tip(b.Tip);
        }
    }

    /// <summary>the name on the left, the box on the right, and the whole row clicks</summary>
    protected bool ToggleRow(string id, string label, ref bool on, string? tip, bool enabled = true)
    {
        ImGui.SetCursorPosX(left);
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(W, H);
        var clicked = ImGui.InvisibleButton(id + "row", size) && enabled;
        var hovered = ImGui.IsItemHovered() && enabled;
        if (hovered) ImGui.GetWindowDrawList().AddRectFilled(p, p + size, Theme.U32(Theme.Current.Washed(Theme.Current.CardBg, 0.06f)), Theme.Current.Cards ? 6 * S : ImGui.GetStyle().FrameRounding);
        Tip(tip);
        var after = ImGui.GetCursorPos();
        // lines up with the words in buttons
        var pad = ImGui.GetStyle().FramePadding.X;
        ImGui.SetCursorScreenPos(p);
        ImGui.SetCursorPosX(left + pad);
        RowText(label, dim: !enabled);
        Fit.Check(label, W - pad - H - Gap);
        // lines up with the icons in other rows
        ImGui.SetCursorScreenPos(new Vector2(p.X + W - H + (H - BoxSide) / 2, p.Y));
        var box = on;
        using (ImRaii.Disabled(!enabled))
            if (Check(id, ref box) && enabled) clicked = true;
        ImGui.SetCursorPos(after);
        if (clicked) on = !on;
        return clicked;
    }

    /// <summary>for two next to each other</summary>
    protected static float PillsNeed(float trail, params string[] labels) => labels.Max(Fit.Width) * labels.Length + labels.Length * 12 * S + (labels.Length - 1) * Gap + trail;

    /// <summary>with its tooltip and right click reset. log: finer at the low end</summary>
    protected bool BarRow(string id, string label, ref float value, float min, float max, string format, string? tip, bool enabled = true,
        ResetTo? reset = null, float width = 0, bool log = false)
    {
        if (width <= 0)
        {
            ImGui.SetCursorPosX(left);
            width = W;
        }
        bool changed;
        using (ImRaii.Disabled(!enabled)) changed = Bar(id, label, ref value, min, max, format, width, log);
        Tip(reset != null && enabled ? (tip != null ? tip + "\n" : "") + Words.RightClickReset : tip);
        EditDone = ImGui.IsItemDeactivatedAfterEdit();
        if (enabled && reset is { } r && ResetMenu.Draw(id, SettingsDrawer.Show(format, value), r))
        {
            value = r.Value;
            changed = EditDone = true;
        }
        return changed && enabled;
    }

    /// <summary>a name when taken, dim words when free</summary>
    protected PlaceCell Cell(string id, Person? who, string free, bool lit, string? tip, FontAwesomeIcon? icon = null, bool enabled = true,
        bool drag = false, bool drop = false, bool wheel = false) => new()
    {
        Id = id, Num = "", Who = who?.FullName, Sub = who == null ? free : null, Icon = icon, IconRight = true, Lit = lit, LitAs = Accent,
        Enabled = enabled, Tip = tip, Drag = drag, Drop = drop, Wheel = wheel,
    };

    /// <summary>always with room for the icon, so asking never makes the window wider</summary>
    protected static float NameNeed(Person who) => Fit.Width(who.FullName) + 2 * Ui.Places.PadX + 24 * S;

    /// <summary>over a column of places or pills, whose words are centred too</summary>
    protected void Head(string text, float from, float width, Vector4? colour = null)
    {
        Fit.Check(text, width);
        ImGui.SetCursorPosX(MathF.Round(from + MathF.Max(0, (width - Fit.Width(text)) / 2)));
        RowText(text, dim: colour == null, colour: colour);
    }

    /// <summary>over bars and dropdowns, level with their words. first: at the top of a part, which has some room already</summary>
    protected void Over(string text, bool first = false)
    {
        ImGui.Dummy(new Vector2(1, first ? 0 : Gap));
        ImGui.SetCursorPosX(left + BarPad);
        Caption(text, W - BarPad * 2);
    }

    /// <summary>a wrapped note, level with the words in the rows</summary>
    protected void Note(string text, bool dim = true)
    {
        ImGui.SetCursorPosX(left + BarPad);
        ImGui.PushTextWrapPos(left + W - BarPad);
        if (dim) TxtDim(text);
        else Txt(text);
        ImGui.PopTextWrapPos();
    }

    /// <summary>for a few seconds. centred where it stands in for the heads</summary>
    protected void SaidNoRow(string name, bool centred = false)
    {
        var text = Fit.Phrase("", name, Words.SaidNoAfter, W - BarPad * 2, out var cut);
        if (centred) Head(text, left, W, Theme.Current.Tint(Accent));
        else
        {
            ImGui.SetCursorPosX(left + BarPad);
            RowText(text, colour: Theme.Current.Tint(Accent));
        }
        if (cut) Tip(name + Words.SaidNoAfter);
    }
}
