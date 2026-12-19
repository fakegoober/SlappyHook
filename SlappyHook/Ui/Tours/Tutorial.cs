using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace SlappyHook.Ui;

/// <summary>a tour through a window. asks first, then a few steps that each point at a part</summary>
public sealed class Tutorial
{
    /// <summary>
    /// Note is an extra line when it applies. InDps: the part is in the dps settings. Also is a second part
    /// to light. Demo is the part that shows made up content, if it isn't Part
    /// </summary>
    public sealed record Step(string Part, string Title, string Text, Func<bool>? Shown = null, Func<string?>? Note = null, bool InDps = false,
        string? Also = null, string? Demo = null);

    /// <summary>the window a step goes over. true is the dps settings. Shown false: wait</summary>
    public Func<bool, (Vector2 Pos, Vector2 Size, bool Shown)> Host { get; init; } = _ => (Vector2.Zero, Vector2.Zero, false);

    /// <summary>when a step needs the dps settings</summary>
    public Action? OpenDps { get; init; }

    /// <summary>also when it was skipped. true if it had dps steps</summary>
    public Action<bool>? Finished { get; init; }

    private readonly Configuration config;
    private readonly List<Step> steps;
    private readonly string id, ask, askText;
    private readonly Func<bool> asked;
    private readonly Action<bool> setAsked;
    /// <summary>where each part was last drawn</summary>
    private static readonly Dictionary<string, (Vector2 Min, Vector2 Max, int Frame)> parts = new();
    /// <summary>-1 off, 0 asking, then the steps</summary>
    private int at = -1;

    /// <summary>asked: it was offered before</summary>
    public Tutorial(Configuration config, string id, string ask, string askText, Func<bool> asked, Action<bool> setAsked, List<Step> steps)
    {
        this.config = config;
        this.id = id;
        this.ask = ask;
        this.askText = askText;
        this.asked = asked;
        this.setAsked = setAsked;
        this.steps = steps;
    }

    public bool Running => at >= 0;

    // a step can show made up content
    private static string? showing;
    private static int showingAt;

    /// <summary>is a step about this part showing? a frame behind</summary>
    public static bool Showing(string part) => showing == part && showingAt >= ImGui.GetFrameCount() - 2;

    /// <summary>a step in the main window shows</summary>
    public bool ShowsMain => at > 0 && Shown() is var list && at <= list.Count && !list[at - 1].InDps;

    /// <summary>everything a note can say, for the self test</summary>
    public string[] Notes { get; init; } = Array.Empty<string>();

    /// <summary>yes or no, can't be skipped</summary>
    public sealed record Question(string Title, string Text, Func<bool> When, Action<bool> Answer);

    /// <summary>asked after the last step</summary>
    public Question? EndQuestion { get; init; }

    private bool Ending(int count) => at == count + 1 && EndQuestion is { } q && q.When();

    public Action? OnBegin { get; set; }

#if SELFTEST
    /// <summary>the same as "Not now", for the self test</summary>
    public void EndNow() { if (at >= 0) Finish(); }
    public int Drawn;
#endif

    /// <summary>without the steps</summary>
    public void AskQuestion()
    {
        if (at < 0 && EndQuestion?.When() == true) at = Shown().Count + 1;
    }

    /// <summary>even if it was asked before</summary>
    public void Ask()
    {
        if (at < 0) at = 0;
    }

    /// <summary>null if it wasn't drawn in the last two frames</summary>
    internal static (Vector2 Min, Vector2 Max)? Part(string part) =>
        parts.TryGetValue(part, out var p) && p.Frame >= ImGui.GetFrameCount() - 2 ? (p.Min, p.Max) : null;

    /// <summary>call where the part is drawn</summary>
    public static void Mark(string part, Vector2 min, Vector2 max) => parts[part] = (min, max, ImGui.GetFrameCount());

    /// <summary>when the main window shows</summary>
    public void Offer()
    {
        if (!asked() && at < 0) at = 0;
    }

    /// <summary>asks again next time</summary>
    public void Reset()
    {
        setAsked(false);
        config.Save();
        at = -1;
    }

    private void Finish()
    {
        var hadDps = Shown().Any(s => s.InDps);
        at = -1;
        Finished?.Invoke(hadDps);
        setAsked(true);
        config.Save();
    }

    private List<Step> Shown()
    {
        var list = new List<Step>();
        foreach (var s in steps)
            if (s.Shown == null || s.Shown()) list.Add(s);
        return list;
    }

    private static float S => Gui.S;
    private static float BoxW => 300 * S;

    /// <summary>when this step started, for the glow</summary>
    private int shownStep = -1;
    private double stepAt;

    public void Draw()
    {
        if (at < 0) return;
        var list = Shown();
        var ending = Ending(list.Count);
        if (at > list.Count && !ending) { Finish(); return; }
        var inDps = at > 0 && at <= list.Count && list[at - 1].InDps;
        if (inDps) OpenDps?.Invoke();
        var (mainPos, mainSize, mainShown) = Host(inDps);
        if (!mainShown) return;   // wait for its window
        var frame = ImGui.GetFrameCount();
        Step? step = at == 0 || ending ? null : list[at - 1];
        if (shownStep != at) { shownStep = at; stepAt = ImGui.GetTime(); }
        var more = EndQuestion?.When() == true;   // the question comes next, so it says "Next"
        var (askTitle, askBody, askNo, askYes) = ending ? (EndQuestion!.Title, EndQuestion.Text, Words.No, Words.Yes) : (ask, askText, Words.NotNow, Words.Begin);
        if (step != null) (showing, showingAt) = (step.Demo ?? step.Part, frame);
        var target = step != null ? Part(step.Part) : null;
        var also = step?.Also != null ? Part(step.Also) : null;

        // a step next to the window, a question over it
        var pos = TourLook.Glide(id, step == null ? TourLook.Over(mainPos, mainSize, new Vector2(boxW, last.Y)) : TourLook.Near(new Vector2(boxW, last.Y), target, also));
        // everything but the lit parts
        var holes = new List<(Vector2, Vector2)>();
        if (target is { } t0) holes.Add(t0);
        if (also is { } a0) holes.Add(a0);
        TourLook.Dim(holes);
        var lastStep = at == list.Count;
        var nextWord = lastStep && !more ? Words.Done : Words.Next;
        if (TourLook.Begin("##slappyhooktutorial" + id, pos, boxW, step != null ? at / (float)list.Count : null))
        {
#if SELFTEST
            Drawn++;
#endif
            var most = BoxW - ImGui.GetStyle().WindowPadding.X * 2;
            var note0 = step?.Note?.Invoke();
            var w = step == null
                ? Need(askTitle, askBody, null, null, askNo, askYes, most)
                : MathF.Max(Need(step.Title, step.Text, note0, null, Words.Back, nextWord, most), MathF.Min(most, TourLook.FooterNeed($"{list.Count}/{list.Count}", nextWord)));
            boxW = w + ImGui.GetStyle().WindowPadding.X * 2;
            if (step == null)
            {
                TourLook.Header(askTitle, w, false);
                Wrapped(askBody, w, false);
                Buttons(w, null, askNo, askYes, out var no, out var yes);
                if (ending)
                {
                    if (no || yes) { EndQuestion!.Answer(yes); Finish(); }
                }
                else
                {
                    if (no) Finish();
                    if (yes) { at = 1; OnBegin?.Invoke(); }
                }
            }
            else
            {
                // the 18+ question still comes
                var close = TourLook.Header(step.Title, w, true);
                Wrapped(step.Text, w, false);
                Fit.CheckWrapped(step.Text, most, 4);
                if (note0 is { } note)
                {
                    ImGui.Dummy(new Vector2(1, 2 * S));
                    Wrapped(note, w, true);
                    Fit.CheckWrapped(note, most, 3);
                }
                TourLook.Footer(w, $"{at}/{list.Count}", at > 1, nextWord, out var back, out var next);
                if (close) { if (more) at = list.Count + 1; else Finish(); }
                else if (back) at--;
                else if (next) { if (lastStep && !more) Finish(); else at++; }
            }
            last = ImGui.GetWindowSize();
        }
        TourLook.End();
        if (step != null)
        {
            if (target is { } tt) TourLook.Light(tt.Min, tt.Max, stepAt);
            if (also is { } aa) TourLook.Light(aa.Min, aa.Max, stepAt);
        }
    }

    private Vector2 last;
    /// <summary>what it holds, up to <see cref="BoxW"/>. a frame behind</summary>
    private float boxW = 300 * Gui.S;

    /// <summary>the widest text, the title or the buttons</summary>
    private static float Need(string title, string text, string? note, string? count, string first, string second, float most)
    {
        var need = MathF.Max(Fit.Width(title.ToUpperInvariant()), Even(text, most).Width);
        if (note != null) need = MathF.Max(need, Even(note, most).Width);
        need = MathF.Max(need, (count != null ? Fit.Width(count) + Gui.Gap * 2 : 0) + Gui.ButtonWidth(null, first) + Gui.Gap + Gui.ButtonWidth(null, second));
        return MathF.Min(MathF.Ceiling(need), most);
    }

    public void Measure()
    {
        var w = BoxW - ImGui.GetStyle().WindowPadding.X * 2;
        Fit.Check(ask.ToUpperInvariant(), w);
        Lines(askText, w, 3);
        foreach (var s in steps)
        {
            Fit.Check(s.Title.ToUpperInvariant(), w);
            Lines(s.Text, w, 4);
        }
        foreach (var note in Notes) Lines(note, w, 3);
        if (EndQuestion is { } q)
        {
            Fit.Check(q.Title.ToUpperInvariant(), w);
            Lines(q.Text, w, 5);
            Fit.CheckWidth($"tutorial: [{Words.No}] [{Words.Yes}]", Gui.ButtonWidth(null, Words.No) + Gui.Gap + Gui.ButtonWidth(null, Words.Yes), w);
        }
        foreach (var (a, b) in new[] { (Words.NotNow, Words.Begin), (Words.Back, Words.Next), (Words.Back, Words.Done) })
            Fit.CheckWidth($"tutorial: 8/8 [{a}] [{b}]", Fit.Width("8/8") + Gui.Gap * 2 + Gui.ButtonWidth(null, a) + Gui.ButtonWidth(null, b), w);
    }

    private static void Lines(string text, float w, int most)
    {
        var (lines, width) = Even(text, w);
        Fit.CheckWidth($"{text} (widest of {lines.Count} lines)", width, w);
        if (lines.Count > most) Fit.CheckWidth($"{text} ({lines.Count} lines, room for {most})", w + 1, w);
    }

    // the action tutorial uses it too
    internal static void WrappedText(string text, float w, bool dim) => Wrapped(text, w, dim);
    internal static void BottomRow(float w, string? count, string first, string second, out bool a, out bool b) => Buttons(w, count, first, second, out a, out b);
    internal static void CheckLines(string text, float w, int most) => Lines(text, w, most);

    /// <summary>the count, then the buttons</summary>
    private static void Buttons(float w, string? count, string first, string second, out bool a, out bool b)
    {
        ImGui.Dummy(new Vector2(1, 4 * S));
        var y = ImGui.GetCursorPosY();
        if (count != null)
        {
            ImGui.AlignTextToFramePadding();
            Gui.TxtDim(count);
        }
        var w1 = Gui.ButtonWidth(null, first);
        var w2 = Gui.ButtonWidth(null, second);
        ImGui.SetCursorPos(new Vector2(ImGui.GetCursorStartPos().X + w - w1 - w2 - Gui.Gap, y));
        a = Gui.Button("##tutfirst", null, first, new Vector2(w1, Gui.H));
        ImGui.SameLine(0, Gui.Gap);
        b = Gui.Button("##tutsecond", null, second, new Vector2(w2, Gui.H), lit: true, accent: Theme.Guide);
        Fit.CheckWidth("tutorial: n/x [first] [second]", Fit.Width("8/8") + Gui.Gap * 2 + w1 + w2, BoxW - ImGui.GetStyle().WindowPadding.X * 2);
    }

    /// <summary>never breaks a menu path like "Settings > Interface"</summary>
    private static void Wrapped(string text, float w, bool dim)
    {
        // full lines, even ones left the right side empty
        foreach (var line in Lay(Glued(text), w))
            if (dim) Gui.TxtDim(line); else Gui.Txt(line);
    }

    /// <summary>a menu path stays one word</summary>
    private static List<string> Glued(string text)
    {
        var words = new List<string>();
        var glue = false;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (words.Count > 0 && (glue || word == ">")) words[^1] += " " + word;
            else words.Add(word);
            glue = word == ">";
        }
        return words;
    }

    /// <summary>fills line by line</summary>
    private static List<string> Lay(List<string> words, float w)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in words)
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Fit.Width(next) > w) { lines.Add(line); line = word; }
            else line = next;
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }

    /// <summary>the fewest lines, at the narrowest width that keeps them</summary>
    private static (List<string> Lines, float Width) Even(string text, float w)
    {
        var words = Glued(text);
        var want = Lay(words, w).Count;
        var (lo, hi) = (0f, w);
        for (var i = 0; i < 12 && want > 1; i++)
        {
            var mid = (lo + hi) / 2;
            if (Lay(words, mid).Count <= want) hi = mid; else lo = mid;
        }
        var lines = Lay(words, want > 1 ? hi : w);
        return (lines, lines.Count == 0 ? 0 : lines.Max(Fit.Width));
    }
}
