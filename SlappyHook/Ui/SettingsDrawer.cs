using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

/// <summary>
/// draws a list of <see cref="Ctrl"/>. everything is written through <see cref="ISlappy.SetSetting"/>. what
/// can't be used is greyed with the reason, never hidden
/// </summary>
public sealed class SettingsDrawer
{
    private readonly ISlappy slappy;
    private readonly Dictionary<string, Vector3> colourEdits = new();

    public ISlappy Slappy => slappy;

    /// <summary>which hand the page is about, 0 left, 1 right</summary>
    public int Hand { get; set; }

    /// <summary>the hand of the list being drawn now, for greying rules that depend on that hand's settings</summary>
    public static int HandNow { get; private set; }

    /// <summary>always your own settings, never a gpose character's</summary>
    public bool AllMain { get; set; }

    /// <summary>sample window, nothing is written</summary>
    public bool DryRun { get; set; }

    /// <summary>width of the label column, set every frame</summary>
    public float Column { get; set; } = 150;

    /// <summary>group headings take it, null is slappy's pink</summary>
    public Accent? Accent { get; set; }

    public SettingsDrawer(ISlappy slappy) => this.slappy = slappy;

    public static float BoxWidth => Gui.BoxWidth;

    /// <summary>sliders have their name inside, so no label</summary>
    private static bool InBar(Ctrl c) => c.Kind is CtrlKind.Slider or CtrlKind.Range or CtrlKind.Tick or CtrlKind.TickCombo;

    /// <summary>0 if it has no label there</summary>
    public static float LabelNeed(Ctrl c) => InBar(c) ? 0 : c.Kind switch
    {
        CtrlKind.Tick or CtrlKind.TickCombo => BoxWidth + Fit.Width(c.Label),
        CtrlKind.Slider or CtrlKind.Range or CtrlKind.Combo or CtrlKind.HandPick or CtrlKind.MoanVoice or CtrlKind.Choice or CtrlKind.Colour => Fit.Width(c.Label),
        CtrlKind.Unknown when c.UnknownType != typeof(bool) => Fit.Width(c.Label),
        _ => 0,
    };

    /// <summary>room for its longest text, 0 if any width will do</summary>
    public float ControlNeed(Ctrl c)
    {
        var frame = FramePadX * 2;
        float Drop(IEnumerable<string> names) => names.DefaultIfEmpty("").Max(Fit.Width) + ImGui.GetFrameHeight() + frame + 2 * S;
        return c.Kind switch
        {
            CtrlKind.Combo => Drop(slappy.Names(c.Options ?? "") ?? Array.Empty<string>()),
            CtrlKind.MoanVoice => Drop(slappy.Names("MoanNames") ?? Array.Empty<string>()),
            // always both words. goes under its label if it has to
            CtrlKind.Choice when IsToggle(c) => SegmentedWidth(ChoiceNames(c)[0], ChoiceNames(c)[1]),
            CtrlKind.Choice => Drop(ChoiceNames(c).Append(DpsSections.Mixed)),
            CtrlKind.Range => 2 * RangeHalfNeed(c) + RangeGap,
            CtrlKind.Slider => SliderNeed(c.Format, Range(c).Min, Range(c).Max),
            CtrlKind.HandPick => SegmentedWidth(Words.HandLeft, Words.HandRight),
            _ => 0,
        };
    }

    /// <summary>room between the two sliders of a range</summary>
    public static float RangeGap => Theme.Current.Cards ? 12 * S : Gap;

    /// <summary>for one of the two sliders</summary>
    public static float RangeHalfNeed(Ctrl c) => MathF.Max(SliderNeed("from " + c.Format, c.Min, c.Max), SliderNeed("to " + c.Format, c.Min, c.Max));

    /// <summary>under each other if they don't fit side by side</summary>
    public static bool RangeStacked(Ctrl c, float w) => 2 * RangeHalfNeed(c) + RangeGap > w + 0.5f;

    public bool OwnRow(Ctrl c, float width) => LabelNeed(c) > Column + 0.5f || ControlNeed(c) > width - Column + 0.5f;

    public bool Visible(Ctrl c) => DpsSections.Has(slappy.SlappyVersion, c.Since) && (!c.Gone || c.Field is { } f && slappy.HasSetting(P(f))) && (!c.Adult || Windows.MainWindow.AdultOn);

    private string P(string path)
    {
        var p = path.Replace("{h}", Hand.ToString(CultureInfo.InvariantCulture));
        return p.Contains("{f}") ? p.Replace("{f}", slappy.PenisMode == 1 ? "F" : "") : p;
    }

    private bool M(Ctrl c) => c.Main || AllMain;
    private float GetF(string path, bool main) => slappy.GetSetting(P(path), main) is { } v ? Convert.ToSingle(v, CultureInfo.InvariantCulture) : 0f;
    private int GetI(string path, bool main) => slappy.GetSetting(P(path), main) is { } v ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : 0;
    private bool GetB(string path, bool main) => slappy.GetSetting(P(path), main) is true;
    private void Set(string path, object value, bool main)
    {
        if (!DryRun) slappy.SetSetting(P(path), value, main);
    }

    private bool Ticked(Ctrl c) => c.GetBool != null ? c.GetBool(slappy) : GetB(c.Field!, M(c)) != c.Invert;

    private void Tick(Ctrl c, bool on)
    {
        if (DryRun) return;
        if (c.SetBool != null) c.SetBool(slappy, on);
        else Set(c.Field!, on != c.Invert, M(c));
    }

    /// <summary>null if it can be used</summary>
    public string? Why(Ctrl c)
    {
        if (c.GetBool == null && c.GetChoice == null)
            foreach (var f in new[] { c.Field, c.Field2, c.Field3 })
                if (f != null && !slappy.HasSetting(P(f))) return Words.MissingSetting;
        if (c.When?.Invoke(slappy) is { } why) return why;
        if (c.EnabledBy != null && slappy.HasSetting(c.EnabledBy) && !GetB(c.EnabledBy, c.EnabledByMain || M(c))) return Words.TurnOnFirst(c.EnabledByLabel ?? c.EnabledBy);
        return null;
    }

    private (float Min, float Max) Range(Ctrl c) =>
        c.Wider is { } w && DpsSections.Has(slappy.SlappyVersion, w.Since) ? (w.Min, w.Max) : (c.Min, c.Max);

    private static readonly Regex Number = new(@"%(\+?)\.(\d)f", RegexOptions.Compiled);

    /// <summary>formats like imgui does</summary>
    public static string Show(string format, float value) =>
        Number.Replace(format, m =>
        {
            var text = value.ToString("F" + m.Groups[2].Value, CultureInfo.InvariantCulture);
            return m.Groups[1].Value == "+" && value >= 0 ? "+" + text : text;
        }).Replace("%%", "%");

    /// <summary>
    /// right click goes back to this, in slappy's units: the control's own, else slappy's default (a fresh copy of
    /// its settings), so no slider goes without
    /// </summary>
    private float? ResetOf(Ctrl c, string? field)
    {
        if (c.Reset is { } r) return r;
        if (c.GetFloat != null || field == null) return null;
        return slappy.DefaultSetting(P(field)) is { } v and (float or int or double) ? Convert.ToSingle(v, CultureInfo.InvariantCulture) : null;
    }

    /// <summary>the slider's field: a tick's amount is its second</summary>
    private static string? SliderField(Ctrl c) => c.Kind is CtrlKind.Tick or CtrlKind.TickCombo ? c.Field2 : c.Kind == CtrlKind.Slider ? c.Field : null;

    /// <summary>a tick or a list with slappy's default to go back to</summary>
    private bool HasResetItem(Ctrl c) =>
        c.Field != null && c.GetBool == null && c.SetBool == null && c.GetChoice == null && c.SetChoice == null &&
        (IsCheck(c) || c.Kind is CtrlKind.Combo or CtrlKind.Choice) && slappy.DefaultSetting(P(c.Field)) is bool or int;

    /// <summary>right-click menu on a tick or a list, back to slappy's default. call after its tooltip</summary>
    private void ResetItem(Ctrl c, string? why, string[]? names = null)
    {
        if (why != null || !HasResetItem(c)) return;
        var def = slappy.DefaultSetting(P(c.Field!));
        var now = slappy.GetSetting(P(c.Field!), M(c));
        string Shown(object? v) => v switch
        {
            bool b when names is { Length: 2 } => names[b ? 1 : 0],
            bool b => b != c.Invert ? Words.StatusOn : Words.StatusOff,
            int i when names != null && i >= 0 && i < names.Length => names[i],
            _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "",
        };
        if (ResetMenu.Draw(P(c.Field!), Shown(now), Shown(def)) && !DryRun) Set(c.Field!, def!, M(c));
    }

    private string Tip(Ctrl c, string? why, Func<Ctrl, bool>? isNew)
    {
        if (why != null) return why;
        var lines = new List<string>();
        if (c.Tip != null) lines.Add(c.Tip);
        if (ResetOf(c, SliderField(c)) is { } r) lines.Add(Words.RightClickBack(Show(c.Format, r * c.Scale)));
        else if (HasResetItem(c)) lines.Add(Words.RightClickReset);
        if (isNew?.Invoke(c) == true && c.Since != null) lines.Add(Words.NewInVersion(c.Since));
        return string.Join("\n", lines);
    }

    private static int Rank(Ctrl c) => c.Rank ?? c.Kind switch
    {
        CtrlKind.Note => 0,
        CtrlKind.Check => 1,
        CtrlKind.Unknown when c.UnknownType == typeof(bool) => 1,
        CtrlKind.Tick or CtrlKind.TickCombo => 2,
        CtrlKind.HandPick or CtrlKind.Choice or CtrlKind.Combo or CtrlKind.MoanVoice or CtrlKind.Colour => 3,
        CtrlKind.Button => 5,
        _ => 4,
    };

    private static bool IsCheck(Ctrl c) => c.Kind == CtrlKind.Check || (c.Kind == CtrlKind.Unknown && c.UnknownType == typeof(bool));

    /// <summary>groups stay, the controls in them go by kind</summary>
    public static List<Ctrl> Ordered(IReadOnlyList<Ctrl> list)
    {
        var result = new List<Ctrl>();
        var run = new List<Ctrl>();
        void Flush()
        {
            result.AddRange(run.Select((c, i) => (c, i)).OrderBy(x => Rank(x.c)).ThenBy(x => x.i).Select(x => x.c));
            run.Clear();
        }
        foreach (var c in list)
        {
            if (c.Kind == CtrlKind.Group) { Flush(); result.Add(c); }
            else run.Add(c);
        }
        Flush();
        return result;
    }

    /// <summary>in units</summary>
    public float HeadingAbove { get; set; } = 6;
    public float HeadingBelow { get; set; } = 4;

    /// <summary>keeps the written order instead</summary>
    public bool KeepOrder { get; set; }

    /// <summary>settings that need another one move in under it</summary>
    public bool IndentDependants { get; set; }

    private bool Indented(Ctrl c) => IndentDependants && c.EnabledBy != null && !c.Flat;

    public void Draw(IReadOnlyList<Ctrl> source, float width, Func<Ctrl, bool>? isNew = null)
    {
        HandNow = Hand;
        var visible = source.Where(Visible).ToList();
        var list = KeepOrder ? visible : Ordered(visible);
        // skip headings with nothing under them
        list = list.Where((c, k) => c.Kind != CtrlKind.Group || (k + 1 < list.Count && list[k + 1].Kind != CtrlKind.Group)).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c.Kind == CtrlKind.Group)
            {
                using var gid = ImRaii.PushId(c.Key + "#" + c.Kind);
                GroupHeading(c, width, first: i == 0);
                continue;
            }
            if (c.MainSwitch && IsCheck(c))
            {
                using var mid = ImRaii.PushId(c.Key);
                var why = Why(c);
                var on = why != Words.MissingSetting && Ticked(c);
                using (ImRaii.Disabled(why != null))
                    if (Gui.MainSwitch("##main", c.Label, ref on, width, Tip(c, why, isNew), Accent)) Tick(c, on);
                continue;
            }
            var ind = Indented(c);
            var w = ind ? width - BoxWidth : width;
            // only the name moves, so the controls still line up
            var column = Column;
            if (ind) { ImGui.Indent(BoxWidth); Column = column - BoxWidth; }
            if (IsCheck(c) || c.Kind == CtrlKind.Button)
            {
                var button = c.Kind == CtrlKind.Button;
                var run = new List<Ctrl>();
                for (; i < list.Count && (button ? list[i].Kind == CtrlKind.Button : IsCheck(list[i]) && !list[i].MainSwitch) && Indented(list[i]) == ind; i++) run.Add(list[i]);
                i--;
                if (button) Buttons(run, w);
                else Checks(run, w, isNew);
            }
            else if (c.Kind == CtrlKind.Choice)
            {
                var run = new List<Ctrl>();
                for (; i < list.Count && list[i].Kind == CtrlKind.Choice && Indented(list[i]) == ind; i++) run.Add(list[i]);
                i--;
                Choices(run, w, isNew);
            }
            else if (c.Kind == CtrlKind.Colour && i + 1 < list.Count && list[i + 1].Kind == CtrlKind.Colour && Indented(list[i + 1]) == ind)
            {
                var run = new List<Ctrl>();
                for (; i < list.Count && list[i].Kind == CtrlKind.Colour && Indented(list[i]) == ind; i++) run.Add(list[i]);
                i--;
                Swatches(run, w, isNew);
            }
            else
            {
                using var id = ImRaii.PushId(c.Key + "#" + c.Kind);
                One(c, w, isNew);
            }
            if (ind) { ImGui.Unindent(BoxWidth); Column = column; }
        }
    }

    /// <summary>two to a row if the page is wide enough</summary>
    private void Choices(List<Ctrl> run, float width, Func<Ctrl, bool>? isNew)
    {
        var x0 = ImGui.GetCursorPosX();
        var half = (width - Gap * 4) / 2;
        var labelCol = run.Max(c => Fit.Width(c.Label)) + Gap * 2;
        if (run.Count < 2 || run.Any(c => labelCol + ChoiceNeed(c) > half))
        {
            foreach (var c in run)
            {
                using var id = ImRaii.PushId(c.Key + "#" + c.Kind);
                One(c, width, isNew);
            }
            return;
        }
        for (var k = 0; k < run.Count; k++)
        {
            var c = run[k];
            using var id = ImRaii.PushId(c.Key + "#" + c.Kind);
            var x = x0 + (k % 2) * (half + Gap * 4);
            if (k % 2 == 1) ImGui.SameLine(x);
            else ImGui.SetCursorPosX(x);
            var why = Why(c);
            var tip = Tip(c, why, isNew);
            Fit.Check(c.Label, labelCol - Gap * 2);
            ImGui.AlignTextToFramePadding();
            if (why != null) Gui.TxtDim(c.Label);
            else Gui.Txt(c.Label);
            Gui.Tip(tip);
            ImGui.SameLine(x + labelCol);
            using var disabled = ImRaii.Disabled(why != null);
            ImGui.SetNextItemWidth(half - labelCol);
            Choice(c, half - labelCol, tip);
        }
    }

    /// <summary>colours side by side like the checkboxes, the name after the swatch</summary>
    private void Swatches(List<Ctrl> run, float width, Func<Ctrl, bool>? isNew)
    {
        var x0 = ImGui.GetCursorPosX();
        var half = (width - Gap * 4) / 2;
        var two = run.All(c => BoxWidth + Fit.Width(c.Label) + Gap * 3 <= half);
        for (var k = 0; k < run.Count; k++)
        {
            var c = run[k];
            using var id = ImRaii.PushId(c.Key + "#" + c.Kind);
            if (two && k % 2 == 1) ImGui.SameLine(x0 + half + Gap * 4);
            else ImGui.SetCursorPosX(x0);
            var why = Why(c);
            var tip = Tip(c, why, isNew);
            using var disabled = ImRaii.Disabled(why != null);
            Colour(c, tip);
            ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
            Fit.Check(c.Label, (two ? half : width) - BoxWidth);
            ImGui.AlignTextToFramePadding();
            if (why != null) Gui.TxtDim(c.Label);
            else Gui.Txt(c.Label);
            Gui.Tip(tip);
        }
    }

    /// <summary>both words, or the longest in the dropdown</summary>
    private float ChoiceNeed(Ctrl c)
    {
        var names = ChoiceNames(c);
        var combo = ComboWidth(c.NoneText != null ? names.Append(c.NoneText) : names);
        return IsToggle(c) ? SegmentedWidth(names[0], names[1]) : combo;
    }

    private bool IsToggle(Ctrl c) => !c.Dropdown && ChoiceNames(c).Length == 2;

    /// <summary>the control's place after drawing the label. a label that's too long gets its own line</summary>
    private (float X, float W) LabelPart(Ctrl c, float x0, float width, string? why)
    {
        var own = OwnRow(c, width);
        Fit.Check(c.Label, own ? width : Column - (c.Kind is CtrlKind.Tick or CtrlKind.TickCombo ? BoxWidth : 0));
        if (c.Kind is CtrlKind.Tick or CtrlKind.TickCombo) return (x0 + Column, width - Column);   // drawn by Tick
        ImGui.AlignTextToFramePadding();
        if (why != null) Gui.TxtDim(c.Label);
        else Gui.Txt(c.Label);
        if (!own)
        {
            ImGui.SameLine(x0 + Column);
            return (x0 + Column, width - Column);
        }
        // under the label, the whole width
        ImGui.SetCursorPosX(x0);
        return (x0, width);
    }

    private void One(Ctrl c, float width, Func<Ctrl, bool>? isNew)
    {
        var x0 = ImGui.GetCursorPosX();
        switch (c.Kind)
        {
            case CtrlKind.Group:
                GroupHeading(c, width);
                return;
            case CtrlKind.Note:
                ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
                Gui.TxtDim(c.DynamicText?.Invoke(slappy) ?? c.Label);
                ImGui.PopTextWrapPos();
                return;
            case CtrlKind.Custom:
                c.Custom?.Invoke(this, width);
                return;
        }
        var why = Why(c);
        var tip = Tip(c, why, isNew);
        if (InBar(c))
        {
            Bars(c, x0, width, why, tip);
            return;
        }
        switch (c.Kind)
        {
            case CtrlKind.Tick:
                Tick(c, x0, width, why, tip, null);
                return;
            case CtrlKind.TickCombo:
                Tick(c, x0, width, why, tip, c.Field3);
                return;
        }
        var (_, w) = LabelPart(c, x0, width, why);
        using var disabled = ImRaii.Disabled(why != null);
        ImGui.SetNextItemWidth(w);
        switch (c.Kind)
        {
            case CtrlKind.Slider:
                Slider(c, w, "##v");
                Gui.Tip(tip);
                break;
            case CtrlKind.Range:
                RangeSliders(c, w, tip);
                break;
            case CtrlKind.Combo:
                Combo(c, w, slappy.Names(c.Options ?? "") ?? Array.Empty<string>(), c.Field!, tip);
                break;
            case CtrlKind.Choice:
                Choice(c, w, tip);
                break;
            case CtrlKind.Colour:
                Colour(c, tip);
                break;
            case CtrlKind.MoanVoice:
                // picking one, also the one picked already, plays a moan in it (slappy's Hear one, Moans.cs:192)
                if (slappy.MoanVoices() is { } voices) Combo(c, w, voices.Names, voices.Male ? c.Field2! : c.Field!, tip, slappy.HearMoan);
                else { Gui.TxtDim(Words.MissingSetting); }
                break;
            case CtrlKind.HandPick:
                var hand = Hand;
                if (Segmented("##hand", Words.HandLeft, Words.HandRight, ref hand, Accent)) Hand = hand;
                Gui.Tip(tip);
                Fit.CheckWidth("Hand: Left + Right", SegmentedWidth(Words.HandLeft, Words.HandRight), w);
                break;
            case CtrlKind.Unknown:
                Unknown(c, tip);
                break;
        }
    }

    public void Heading(string label, float width, bool first = false) => GroupHeading(new Ctrl { Kind = CtrlKind.Group, Label = label }, width, first);

    private void GroupHeading(Ctrl c, float width, bool first = false)
    {
        var b = Theme.Current.Cards;
        if (!first || !b) ImGui.Dummy(new Vector2(1, b ? MathF.Max(0, HeadingAbove * S - ImGui.GetStyle().ItemSpacing.Y) : Gap));
        var p = ImGui.GetCursorScreenPos();
        var label = c.DynamicText?.Invoke(slappy) ?? c.Label;
        if (b) Gui.TxtDim(label); else Gui.Txt(label);
        if (c.Tip != null) Gui.Tip(c.Tip);
        Fit.Check(label, width - Gap * 4);
        var right = ImGui.GetItemRectMax().X;
        if (c.InUse?.Invoke(slappy) == true)
        {
            ImGui.SameLine(0, Gap * 2);
            InUseDot();
            right = ImGui.GetItemRectMax().X;
        }
        var draw = ImGui.GetWindowDrawList();
        if (b)
        {
            var y = MathF.Round(p.Y + ImGui.GetTextLineHeight() / 2);
            if (right + Gap * 2 < p.X + width)
                Gui.HairLine(draw, new Vector2(right + Gap * 2, y), new Vector2(p.X + width, y), Theme.U32(Theme.Current.Separator));
            ImGui.Dummy(new Vector2(width, MathF.Max(0, HeadingBelow * S - ImGui.GetStyle().ItemSpacing.Y)));
            return;
        }
        var yy = p.Y + ImGui.GetTextLineHeight() + Gap;
        Gui.HairLine(draw, new Vector2(p.X, yy), new Vector2(p.X + width, yy), Theme.U32(Theme.Current.Separator));
        ImGui.Dummy(new Vector2(width, Gap));
    }

    public static void InUseDot(float slot = 0) => Dot(slot, Theme.Current.Marker, Words.InUseDotTip);

    public static void Dot(float slot, Vector4 colour, string tip)
    {
        var size = MathF.Max(slot, 8 * S);
        var p = ImGui.GetCursorScreenPos();
        var h = ImGui.GetTextLineHeight();
        ImGui.GetWindowDrawList().AddCircleFilled(new Vector2(p.X + size / 2, p.Y + h / 2), (Theme.Current.Cards ? 3f : 3.5f) * S, Theme.U32(colour));
        ImGui.Dummy(new Vector2(size, h));
        Gui.Tip(tip);
    }

    /// <summary>checkbox with its slider, and a dropdown for TickCombo</summary>
    private void Tick(Ctrl c, float x0, float width, string? why, string tip, string? comboField)
    {
        var greyed = why != null;
        var on = why != Words.MissingSetting && Ticked(c);
        LabelPart(c, x0, width, why);
        using (ImRaii.Disabled(greyed))
        {
            if (Gui.Check(c.Label + "##on", ref on, Accent)) Tick(c, on);
            Gui.Tip(tip);
        }
        ImGui.SameLine(x0 + Column);
        var w = width - Column;
        string[] names = Array.Empty<string>();
        var comboW = 0f;
        if (comboField != null)
        {
            names = slappy.Names(c.Options ?? "") ?? Array.Empty<string>();
            comboW = ComboWidth(names);
        }
        // the dropdown goes below if both don't fit
        var comboBelow = comboField != null && ComboBelow(c, w, comboW);
        var sliderW = comboField != null && !comboBelow ? w - comboW - Gap : w;
        using (ImRaii.Disabled(greyed || !on))
        {
            ImGui.SetNextItemWidth(sliderW);
            Slider(c, sliderW, "##amount", c.Field2!);
            Gui.Tip(greyed ? why : !on ? Words.TurnOnFirst(c.Label) : tip);
        }
        if (comboField == null) return;
        if (comboBelow) ImGui.SetCursorPosX(x0 + Column);
        else ImGui.SameLine(0, Gap);
        using (ImRaii.Disabled(greyed))
        {
            ImGui.SetNextItemWidth(comboW);
            var current = names.Length == 0 ? 0 : Math.Clamp(GetI(comboField, M(c)), 0, names.Length - 1);
            using (var combo = Gui.Combo("##style", names.Length == 0 ? "" : names[current]))
            {
                if (combo)
                    for (var n = 0; n < names.Length; n++)
                        if (ImGui.Selectable(names[n], n == current)) Set(comboField, n, M(c));
            }
            Gui.Tip(why ?? Words.StyleOf(c.Label));
        }
    }

    private bool ComboBelow(Ctrl c, float w, float comboW) => w - comboW - Gap < SliderNeed(c.Format, Range(c).Min, Range(c).Max) - 0.5f;

    public static float ComboWidth(IEnumerable<string> names) =>
        names.DefaultIfEmpty("").Max(Fit.Width) + ImGui.GetFrameHeight() + FramePadX * 2 + 2 * S;

    private void Slider(Ctrl c, float w, string id, string? field = null)
    {
        field ??= c.Field!;
        var (min, max) = Range(c);
        CheckSlider(c.Label, c.Format, min, max, w);
        var shown = (c.GetFloat != null ? c.GetFloat() : GetF(field, M(c))) * c.Scale;
        var sliderW = ResetsShown(c, field) ? w - ImGui.GetFrameHeight() - Gap : w;
        if (Gui.Slider(id, ref shown, min, max, c.Format, sliderW, Accent)) SetF(c, field, Math.Clamp(shown, min, max) / c.Scale);
        if (ResetOf(c, field) is { } r && ImGui.IsItemClicked(ImGuiMouseButton.Right)) SetF(c, field, r);
        ResetIcon(c, field, shown);
    }

    private void SetF(Ctrl c, string? field, float v)
    {
        if (c.SetFloat != null) c.SetFloat(v);
        else Set(field!, v, M(c));
    }

    private void Bars(Ctrl c, float x0, float width, string? why, string tip)
    {
        if (c.Kind == CtrlKind.Range)
        {
            if (why != null) Gui.TxtDim(c.Label);
            else Gui.Txt(c.Label);
            ImGui.SetCursorPosX(x0);
            using var off = ImRaii.Disabled(why != null);
            RangeBars(c, width, tip);
            return;
        }
        if (c.Kind == CtrlKind.Slider)
        {
            using var off = ImRaii.Disabled(why != null);
            NamedBar(c, "##v", c.Field!, width);
            Gui.Tip(tip);
            return;
        }
        var on = why != Words.MissingSetting && Ticked(c);
        using (ImRaii.Disabled(why != null))
        {
            if (Gui.Check("##on", ref on, Accent)) Tick(c, on);
            Gui.Tip(tip);
        }
        ImGui.SameLine(x0 + BoxWidth);
        using (ImRaii.Disabled(why != null || !on))
        {
            NamedBar(c, "##amount", c.Field2!, width - BoxWidth);
            Gui.Tip(why ?? (on ? tip : Words.TurnOnFirst(c.Label)));
        }
        if (c.Field3 is not { } style) return;
        ImGui.SetCursorPosX(x0 + BoxWidth);
        using (ImRaii.Disabled(why != null))
        {
            ImGui.SetNextItemWidth(width - BoxWidth);
            Combo(c, width - BoxWidth, slappy.Names(c.Options ?? "") ?? Array.Empty<string>(), style, why ?? Words.StyleOf(c.Label));
        }
    }

    /// <summary>a name that's too long goes above the bar</summary>
    private void NamedBar(Ctrl c, string id, string field, float w)
    {
        var (min, max) = Range(c);
        var label = c.Label;
        if (BarNeed(label, c.Format, min, max) > w + 0.5f)
        {
            var x = ImGui.GetCursorPosX();
            Gui.Txt(label);
            ImGui.SetCursorPosX(x);
            label = "";
        }
        var shown = (c.GetFloat != null ? c.GetFloat() : GetF(field, M(c))) * c.Scale;
        var barW = ResetsShown(c, field) ? w - ImGui.GetFrameHeight() - Gap : w;
        if (Bar(id, label, ref shown, min, max, c.Format, barW)) SetF(c, field, Math.Clamp(shown, min, max) / c.Scale);
        if (ResetOf(c, field) is { } r && ImGui.IsItemClicked(ImGuiMouseButton.Right)) SetF(c, field, r);
        ResetIcon(c, field, shown);
    }

    /// <summary>an icon at the end of sliders to reset them</summary>
    public bool ResetIcons { get; set; }

    private bool ResetsShown(Ctrl c, string? field) => ResetIcons && ResetOf(c, field) != null;

    private void ResetIcon(Ctrl c, string? field, float shown)
    {
        if (!ResetIcons || ResetOf(c, field) is not { } r) return;
        ImGui.SameLine(0, Gap);
        var at = MathF.Abs(shown - r * c.Scale) < 0.0005f * MathF.Max(1, MathF.Abs(c.Max - c.Min));
        var back = Show(c.Format, r * c.Scale);
        using var id = ImRaii.PushId("reset");
        // right click resets everywhere else, so here too
        var clicked = Gui.Icon("##reset", Dalamud.Interface.FontAwesomeIcon.Undo, at ? Words.AtDefault(back) : Words.BackTo(back), enabled: !at);
        if (!at && (clicked || ImGui.IsItemClicked(ImGuiMouseButton.Right))) SetF(c, field, r);
    }

    private static bool RangeSplit(Ctrl c, float w) =>
        2 * MathF.Max(BarNeed(Words.From, c.Format, c.Min, c.Max), BarNeed(Words.To, c.Format, c.Min, c.Max)) + Gap <= w + 0.5f;

    private void RangeBars(Ctrl c, float w, string tip)
    {
        var x = ImGui.GetCursorPosX();
        var split = RangeSplit(c, w);
        var each = split ? (w - Gap) / 2 : w;
        float lo = c.Min / c.Scale, hi = c.Max / c.Scale;
        var from = GetF(c.Field!, M(c));
        var to = GetF(c.Field2!, M(c));
        var shown = from * c.Scale;
        if (Bar("##from", Words.From, ref shown, c.Min, c.Max, c.Format, each))
        {
            from = Math.Clamp(shown / c.Scale, lo, hi - c.Gap);
            Set(c.Field!, from, M(c));
            if (to < from + c.Gap) Set(c.Field2!, MathF.Min(from + c.Gap, hi), M(c));
        }
        Gui.Tip(tip);
        if (split) ImGui.SameLine(0, Gap);
        else ImGui.SetCursorPosX(x);
        shown = to * c.Scale;
        if (Bar("##to", Words.To, ref shown, c.Min, c.Max, c.Format, each))
        {
            to = Math.Clamp(shown / c.Scale, lo + c.Gap, hi);
            Set(c.Field2!, to, M(c));
            if (from > to - c.Gap) Set(c.Field!, MathF.Max(to - c.Gap, lo), M(c));
        }
        Gui.Tip(tip);
    }

    private void RangeSliders(Ctrl c, float w, string tip)
    {
        var stacked = RangeStacked(c, w);
        var x = ImGui.GetCursorPosX();
        var half = stacked ? w : (w - RangeGap) / 2;
        var from = GetF(c.Field!, M(c));
        var to = GetF(c.Field2!, M(c));
        float lo = c.Min / c.Scale, hi = c.Max / c.Scale;
        var fromFormat = "from " + c.Format;
        var toFormat = "to " + c.Format;
        CheckSlider(c.Label + " from", fromFormat, c.Min, c.Max, half);
        CheckSlider(c.Label + " to", toFormat, c.Min, c.Max, half);
        var shownFrom = from * c.Scale;
        if (Gui.Slider("##from", ref shownFrom, c.Min, c.Max, fromFormat, half, Accent))
        {
            from = Math.Clamp(shownFrom / c.Scale, lo, hi - c.Gap);
            Set(c.Field!, from, M(c));
            if (to < from + c.Gap) Set(c.Field2!, MathF.Min(from + c.Gap, hi), M(c));   // slappy moves the other end along
        }
        Gui.Tip(tip);
        if (stacked) ImGui.SetCursorPosX(x);
        else ImGui.SameLine(0, RangeGap);
        var shownTo = to * c.Scale;
        if (Gui.Slider("##to", ref shownTo, c.Min, c.Max, toFormat, half, Accent))
        {
            to = Math.Clamp(shownTo / c.Scale, lo + c.Gap, hi);
            Set(c.Field2!, to, M(c));
            if (from > to - c.Gap) Set(c.Field!, MathF.Max(to - c.Gap, lo), M(c));
        }
        Gui.Tip(tip);
    }

    private void Combo(Ctrl c, float w, string[] names, string field, string tip, Action? picked = null)
    {
        var longest = names.Length == 0 ? "" : names.OrderByDescending(Fit.Width).First();
        Fit.CheckWidth("Dropdown " + c.Label + ": " + longest,
            Fit.Width(longest) + ImGui.GetFrameHeight() + FramePadX * 2, w);
        var current = names.Length == 0 ? 0 : Math.Clamp(GetI(field, M(c)), 0, names.Length - 1);
        using (var combo = Gui.Combo("##combo", names.Length == 0 ? "" : names[current]))
        {
            if (combo)
                for (var n = 0; n < names.Length; n++)
                    if (ImGui.Selectable(names[n], n == current))
                    {
                        Set(field, n, M(c));
                        if (!DryRun) picked?.Invoke();
                    }
        }
        Gui.Tip(tip);
        if (field == c.Field) ResetItem(c, null, names);
    }

    private string[] ChoiceNames(Ctrl c) => c.Choices ?? slappy.Names(c.Options ?? "") ?? Array.Empty<string>();

    private void Choice(Ctrl c, float w, string tip)
    {
        var names = ChoiceNames(c);
        int current;
        if (c.GetChoice != null) current = c.GetChoice(slappy);
        else if (slappy.GetSetting(P(c.Field!), M(c)) is bool b) current = b ? 1 : 0;
        else current = GetI(c.Field!, M(c));
        var mixed = current < 0 || current >= names.Length;
        if (names.Length == 2 && !mixed && !c.Dropdown && SegmentedWidth(names[0], names[1]) <= w + 0.5f)
        {
            // two options show both words
            var pick = current;
            if (Segmented("##choiceseg", names[0], names[1], ref pick, Accent) && pick != current && !DryRun)
            {
                if (c.SetChoice != null) c.SetChoice(slappy, pick);
                else if (slappy.GetSetting(P(c.Field!), M(c)) is bool) Set(c.Field!, pick == 1, M(c));
                else Set(c.Field!, pick, M(c));
            }
            Gui.Tip(tip);
            ResetItem(c, null, names);
            Fit.CheckWidth("choice " + c.Label + ": " + names[0] + " | " + names[1], SegmentedWidth(names[0], names[1]), w);
            return;
        }
        var preview = mixed ? c.NoneText ?? DpsSections.Mixed : names[current];
        using (var combo = Gui.Combo("##choice", preview, placeholder: mixed))
        {
            if (combo)
                for (var n = 0; n < names.Length; n++)
                {
                    if (!ImGui.Selectable(names[n], n == current) || n == current) continue;
                    if (DryRun) { }
                    else if (c.SetChoice != null) c.SetChoice(slappy, n);
                    else if (slappy.GetSetting(P(c.Field!), M(c)) is bool) Set(c.Field!, n == 1, M(c));
                    else Set(c.Field!, n, M(c));
                }
        }
        Gui.Tip(tip);
        ResetItem(c, null, names);
    }

    /// <summary>a swatch the size of a checkbox. click to pick, right click for the default</summary>
    private void Colour(Ctrl c, string tip)
    {
        var key = P(c.Field!);
        var colour = colourEdits.TryGetValue(key, out var e) ? e : slappy.GetSetting(key, M(c)) as Vector3? ?? Vector3.One;
        var def = slappy.DefaultSetting(key) as Vector3?;
        var side = Gui.BoxSide;
        var height = MathF.Max(ImGui.GetFrameHeight(), side);
        var p = ImGui.GetCursorScreenPos();
        if (ImGui.InvisibleButton("##colour", new Vector2(side, height))) ImGui.OpenPopup("##pick");
        if (def != null && ImGui.IsItemClicked(ImGuiMouseButton.Right) && !DryRun)
        {
            colourEdits.Remove(key);
            colour = def.Value;
            Set(c.Field!, colour, M(c));
        }
        var box = new Vector2(p.X, p.Y + MathF.Round((height - side) / 2));
        ImGui.GetWindowDrawList().AddRectFilled(box, box + new Vector2(side), Theme.U32(Theme.Dye(colour)), 4 * S);
        Gui.Tip(def == null ? tip : tip.Length == 0 ? Words.RightClickReset : tip + "\n" + Words.RightClickReset);
        using (var popup = ImRaii.Popup("##pick"))
            if (popup.Success && ImGui.ColorPicker3("##picker", ref colour, ImGuiColorEditFlags.NoSidePreview)) colourEdits[key] = colour;
        // written once you let go, every new colour is a new model
        if (colourEdits.TryGetValue(key, out var picked) && !ImGui.IsPopupOpen("##pick"))
        {
            Set(c.Field!, picked, M(c));
            colourEdits.Remove(key);
        }
    }

    private void Unknown(Ctrl c, string tip)
    {
        var t = c.UnknownType;
        var value = slappy.GetSetting(c.Field!, M(c));
        if (t == typeof(float))
        {
            var v = value is float f ? f : 0f;
            if (ImGui.DragFloat("##u", ref v, 0.01f)) Set(c.Field!, v, M(c));
        }
        else if (t == typeof(int))
        {
            var v = value is int n ? n : 0;
            if (ImGui.DragInt("##u", ref v)) Set(c.Field!, v, M(c));
        }
        else if (t is { IsEnum: true })
        {
            var names = Enum.GetNames(t);
            var current = value == null ? 0 : Array.IndexOf(names, value.ToString());
            using var combo = Gui.Combo("##u", current >= 0 ? names[current] : "");
            if (combo)
                for (var n = 0; n < names.Length; n++)
                    if (ImGui.Selectable(names[n], n == current)) Set(c.Field!, Enum.Parse(t, names[n]), M(c));
        }
        Gui.Tip(tip);
    }

    /// <summary>two to a row if their labels fit</summary>
    private void Checks(List<Ctrl> run, float width, Func<Ctrl, bool>? isNew)
    {
        var x0 = ImGui.GetCursorPosX();
        var fullRoom = width - BoxWidth;
        float Need(Ctrl c) => Fit.Width(c.Label) + BoxWidth + Gap * 3;
        var shortOnes = run.Select(Need).Where(n => n <= width / 2).ToList();
        // starts at the same line as the second choice
        var half = (width - Gap * 4) / 2;
        var cols = shortOnes.Count == 0 || shortOnes.Max() > half ? 1 : 2;
        var cell = cols == 1 ? width : half;
        var col = 0;
        foreach (var c in run)
        {
            if (cols > 1 && Need(c) <= cell)
            {
                if (col > 0) ImGui.SameLine(x0 + half + Gap * 4);
                else ImGui.SetCursorPosX(x0);
                Fit.Check(c.Label, cell - BoxWidth - Gap * 3);
                Check(c, isNew);
                col = (col + 1) % cols;
                continue;
            }
            col = 0;
            ImGui.SetCursorPosX(x0);
            if (Fit.Width(c.Label) > fullRoom) WrappedCheck(c, x0, width, isNew);
            else
            {
                Fit.Check(c.Label, fullRoom);
                Check(c, isNew);
            }
        }
    }

    /// <summary>goes on on the next line, still clickable</summary>
    private void WrappedCheck(Ctrl c, float x0, float width, Func<Ctrl, bool>? isNew)
    {
        using var id = ImRaii.PushId(c.Key);
        var why = Why(c);
        var on = why != Words.MissingSetting && Ticked(c);
        Fit.CheckWrapped(c.Label, width - BoxWidth, 2);
        using (ImRaii.Disabled(why != null))
        {
            if (Gui.Check("##wrapped", ref on, Accent)) Tick(c, on);
            Gui.Tip(Tip(c, why, isNew));
            ImGui.SameLine(x0 + BoxWidth);
            ImGui.AlignTextToFramePadding();
            ImGui.PushTextWrapPos(x0 + width);
            ImGui.TextUnformatted(c.Label);
            ImGui.PopTextWrapPos();
            if (ImGui.IsItemClicked() && why == null) Tick(c, !on);
            Gui.Tip(Tip(c, why, isNew));
        }
    }

    private void Check(Ctrl c, Func<Ctrl, bool>? isNew)
    {
        using var id = ImRaii.PushId(c.Key);
        var why = Why(c);
        var on = why != Words.MissingSetting && Ticked(c);
        using (ImRaii.Disabled(why != null))
        {
            if (Gui.Check(c.Label, ref on, Accent)) Tick(c, on);
        }
        Gui.Tip(Tip(c, why, isNew));
        ResetItem(c, why);
    }

    /// <summary>wraps when the row is full</summary>
    private void Buttons(List<Ctrl> run, float width)
    {
        float column = 0;
        var x0 = ImGui.GetCursorPosX();
        var x = column;
        var first = true;
        foreach (var c in run)
        {
            using var id = ImRaii.PushId(c.Key);
            var text = c.DynamicText?.Invoke(slappy) ?? c.Text ?? c.Label;
            var w = ButtonWidth(null, text);
            Fit.Check(text, width - column - Pad * 2);
            if (!first && x + w <= width) ImGui.SameLine(x0 + x);
            else { x = column; ImGui.SetCursorPosX(x0 + x); }
            var why = Why(c);
            if (Button("##b", null, text, new Vector2(w, H), enabled: why == null, danger: c.Danger) && !DryRun) c.Click?.Invoke(slappy);
            Gui.Tip(why ?? c.Tip);
            x += w + Gap;
            first = false;
        }
    }

    /// <summary>for pages that draw themselves</summary>
    public bool LabeledSlider(string id, string label, ref float value, float min, float max, string format, string? tip, float width, bool enabled = true)
    {
        bool moved;
        using (ImRaii.Disabled(!enabled)) moved = Bar(id, label, ref value, min, max, format, width);
        Gui.Tip(tip);
        return moved;
    }

    private static readonly string[] ToyAxes = { "Left / right", "Down / up", "Back / forward", "Tilt", "Turn", "Roll" };

    /// <summary>the toy's own place: three moves, three turns and a reset</summary>
    public void ToyPosition(float width)
    {
        var place = DpsSections.ToyPositionPlace(slappy);
        var (move, turn) = slappy.TestToyPosition(place);
        var reach = place == 3 ? 40f : 15f;
        var swing = place == 3 ? 180f : 60f;
        var v = new[] { move.X, move.Y, move.Z, turn.X, turn.Y, turn.Z };
        var changed = false;
        for (var i = 0; i < 6; i++)
        {
            var range = i < 3 ? reach : i == 5 ? 180f : swing;
            changed |= LabeledSlider($"##toypos{i}", ToyAxes[i], ref v[i], -range, range, i < 3 ? "%.1f cm" : "%.0f°", Words.CtrlClickTypes, width);
        }
        if (changed && !DryRun) slappy.SetTestToyPosition(place, new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]));
        if (Button("##toyreset", null, Words.ResetPosition, new Vector2(ButtonWidth(null, Words.ResetPosition), H)) && !DryRun)
            slappy.SetTestToyPosition(place, Vector3.Zero, Vector3.Zero);
    }

    public void MeasureToyPosition(float width)
    {
        for (var p = 0; p < 4; p++) Fit.Check(DpsSections.ToyPositionHeading(p), width - Gap * 4);
        foreach (var a in ToyAxes) Fit.CheckWidth("toy " + a, BarNeed(a, "%.1f cm", -40, 40), width);
    }

    /// <summary>without drawing: labels, both ends, longest option</summary>
    public void Measure(IEnumerable<Ctrl> list, float width)
    {
        HandNow = Hand;
        var frame = FramePadX * 2;
        foreach (var c in list.Where(Visible))
        {
            if (InBar(c))
            {
                // bars are checked when drawn, only a name above needs this
                Fit.Check(c.Label, width);
                continue;
            }
            if ((IsCheck(c) || c.Kind == CtrlKind.Button))
            {
                if (IsCheck(c)) Fit.CheckWrapped(c.Label, width - BoxWidth, 2);
                else foreach (var t in c.AllTexts) Fit.Check(t, width - Pad * 2);
                continue;
            }
            var own = c.Kind is not (CtrlKind.Tick or CtrlKind.TickCombo or CtrlKind.Check or CtrlKind.Button) && OwnRow(c, width);
            var controlW = own ? width : width - Column;
            switch (c.Kind)
            {
                case CtrlKind.Check:
                    Fit.Check(c.Label, Fit.Width(c.Label) <= Column - BoxWidth - Gap * 2 ? Column - BoxWidth - Gap * 2 : width - BoxWidth);
                    break;
                case CtrlKind.Group:
                    Fit.Check(c.Label, width - Gap * 4);
                    break;
                case CtrlKind.Tick or CtrlKind.TickCombo:
                    Fit.Check(c.Label, LabelNeed(c) > Column ? width : Column - BoxWidth);
                    break;
                case CtrlKind.Note:
                    Fit.CheckWrapped(c.Label, width, 3);
                    break;
                case CtrlKind.Button:
                    foreach (var t in c.AllTexts) Fit.Check(t, controlW - Pad * 2);
                    break;
                case CtrlKind.Custom:
                    c.MeasureCustom?.Invoke(this, width);
                    break;
                default:
                    Fit.Check(c.Label, own ? width : Column);
                    break;
            }
            var (min, max) = Range(c);
            if (c.Kind is CtrlKind.Slider or CtrlKind.Tick) CheckSlider(c.Label, c.Format, min, max, controlW);
            if (c.Kind == CtrlKind.TickCombo)
            {
                var names = slappy.Names(c.Options ?? "") ?? Array.Empty<string>();
                var sliderW = ComboBelow(c, controlW, ComboWidth(names)) ? controlW : controlW - ComboWidth(names) - Gap;
                CheckSlider(c.Label, c.Format, min, max, sliderW);
                foreach (var n in names) Fit.CheckWidth("Dropdown " + c.Label + " style: " + n, Fit.Width(n) + ImGui.GetFrameHeight() + frame, ComboWidth(names));
            }
            if (c.Kind == CtrlKind.Range)
            {
                var half = RangeStacked(c, controlW) ? controlW : (controlW - RangeGap) / 2;
                CheckSlider(c.Label + " from", "from " + c.Format, c.Min, c.Max, half);
                CheckSlider(c.Label + " to", "to " + c.Format, c.Min, c.Max, half);
            }
            if (c.Kind == CtrlKind.Choice)
                foreach (var n in ChoiceNames(c).Append(DpsSections.Mixed))
                    Fit.CheckWidth("Dropdown " + c.Label + ": " + n, Fit.Width(n) + ImGui.GetFrameHeight() + frame, controlW);
            if (c.Kind == CtrlKind.Combo && slappy.Names(c.Options ?? "") is { Length: > 0 } names2)
                foreach (var n in names2) Fit.CheckWidth("Dropdown " + c.Label + ": " + n, Fit.Width(n) + ImGui.GetFrameHeight() + frame, controlW);
            if (c.Kind == CtrlKind.MoanVoice && slappy.Names("MoanNames") is { } voices)
                foreach (var n in voices) Fit.CheckWidth("Dropdown " + c.Label + ": " + n, Fit.Width(n) + ImGui.GetFrameHeight() + frame, controlW);
            if (c.Kind == CtrlKind.HandPick)
                Fit.CheckWidth("Hand: Left + Right", SegmentedWidth(Words.HandLeft, Words.HandRight), controlW);
        }
    }

    /// <summary>"SndStrokeOn" to "Snd stroke on"</summary>
    public static string Humanize(string field)
    {
        var words = Regex.Replace(field, "(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ").ToLowerInvariant();
        return words.Length == 0 ? field : char.ToUpperInvariant(words[0]) + words[1..];
    }
}
