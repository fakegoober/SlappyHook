using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;

namespace SlappyHook.Ui;

/// <summary>
/// goes through the actions one by one, and you can try them on a clone only you can see. next stops what's
/// going on, ending it sends the clone away. phone and dangle are on yourself
/// </summary>
public sealed class ActionTutorial
{
    /// <summary>
    /// OnClone targets the clone. Window is the action's own window and how to open it. Part is what to
    /// point at, as named in <see cref="Tutorial.Mark"/>. Note changes with what your clone can do, Notes
    /// is everything it can say
    /// </summary>
    public sealed record Step(string Title, string Text, KeyBlock.KeyLine[] Keys, string Command, bool OnClone = true,
        Func<bool>? Shown = null, string? NoKey = null, (Func<bool> Open, Action<bool> Set)? Window = null,
        string? Part = null, Func<string?>? Note = null, string[]? Notes = null, string? Hint = null, string? WindowName = null, string? Also = null);

    private readonly Configuration config;
    private readonly ISlappy slappy;
    private readonly Func<(Vector2 Pos, Vector2 Size, bool Shown)> host;
    /// <summary>the dps settings, the box keeps clear of them too</summary>
    public Func<(Vector2 Pos, Vector2 Size, bool Shown)>? Beside { get; init; }
    /// <summary>shows the slappy tab</summary>
    public Action? OnBegin { get; init; }
    /// <summary>the window this step opened, closed again after it</summary>
    private Step? opened;
    private readonly List<Step> steps;
    /// <summary>-1 off, 0 asking, then the steps</summary>
    private int at = -1;
    /// <summary>the clone, and who was there before it</summary>
    private nint clone;
    private HashSet<nint>? before;
    private int entered = -1;
    private string? cantStart;
    /// <summary>last frame's size, to stay on screen</summary>
    private Vector2 last;

    public ActionTutorial(Configuration config, ISlappy slappy, Func<(Vector2, Vector2, bool)> host, List<Step> steps)
    {
        this.config = config;
        this.slappy = slappy;
        this.host = host;
        this.steps = steps;
    }

    public bool Running => at >= 0;

    /// <summary>asks once</summary>
    public void Offer()
    {
        if (!config.ActionTutorialAsked && at < 0) at = 0;
    }

#if SELFTEST
    /// <summary>the same as "Not now", for the self test</summary>
    public void EndNow() { if (at >= 0) Finish(); }
    public int Drawn;
#endif

    /// <summary>from settings</summary>
    public void Ask()
    {
        if (at < 0) at = 0;
    }

    private List<Step> Shown() => steps.Where(s => s.Shown == null || s.Shown()).ToList();

    private static float S => Gui.S;
    private static float BoxW => 320 * S;
    private float Inner => BoxW - ImGui.GetStyle().WindowPadding.X * 2;

    private void Begin()
    {
        cantStart = !slappy.Enabled ? Words.ActionTourSlappyOff : !slappy.HasActors ? Words.ActionTourNoActors
            : slappy.Actors().Full ? Words.ActionTourFull : null;
        if (cantStart != null) return;
        before = slappy.Actors().All.Select(a => a.Address).ToHashSet();
        clone = 0;
        slappy.SpawnActor(null);
        at = 1;
        entered = -1;
        OnBegin?.Invoke();
    }

    private void CloseOpened()
    {
        if (opened?.Window is { } w && w.Open()) w.Set(false);
        opened = null;
    }

    /// <summary>stop all leaves a clipped on leash in your hand, so put that away too</summary>
    private void StopEverything()
    {
        slappy.StopAll();
        if (slappy.LeashInHand) slappy.Unequip();
    }

    private void Finish()
    {
        if (at > 0)
        {
            StopEverything();
            if (clone != 0) slappy.RemoveActor(clone);
        }
        CloseOpened();
        clone = 0;
        before = null;
        at = -1;
        cantStart = null;
        config.ActionTutorialAsked = true;
        config.Save();
        Finished?.Invoke();
    }

    /// <summary>also when it was skipped</summary>
    public Action? Finished { get; init; }

    /// <summary>null until it shows up, and again when it goes (changing zones)</summary>
    private Actor? Clone()
    {
        var all = slappy.Actors().All;
        if (clone == 0 && before != null && all.FirstOrDefault(a => !before.Contains(a.Address) && a.CopyOfYou) is { } fresh)
        {
            clone = fresh.Address;
            entered = -1;   // target it now
        }
        var found = clone != 0 ? all.FirstOrDefault(a => a.Address == clone) : null;
        if (clone != 0 && found == null) clone = 0;
        return found;
    }

    private void SpawnAgain()
    {
        before = slappy.Actors().All.Select(a => a.Address).ToHashSet();
        clone = 0;
        slappy.SpawnActor(null);
    }

    public void Draw()
    {
        if (at < 0) return;
        var (mainPos, mainSize, mainShown) = host();
        if (!mainShown) return;   // wait for the main window
        var list = Shown();
        if (at > list.Count) { Finish(); return; }
        var step = at == 0 ? null : list[at - 1];
        var mine = step != null ? Clone() : null;
        // once per step: stop what was going on, target the clone if needed
        if (step != null && entered != at && (mine?.LookReady == true || !step.OnClone))
        {
            if (step.OnClone && mine != null) slappy.PickActor(mine.Address);
            entered = at;
        }

        if (shownStep != at) { shownStep = at; stepAt = ImGui.GetTime(); }
        var target = step?.Part != null ? Tutorial.Part(step.Part) : null;
        var also = step?.Also != null ? Tutorial.Part(step.Also) : null;
        // next to slappy's windows, the question over the main one
        var size = new Vector2(BoxW, last.Y);
        var pos = TourLook.Glide("action", step == null ? TourLook.Over(mainPos, mainSize, size) : TourLook.Near(size, target, also));
        var holes = new List<(Vector2, Vector2)>();
        if (target is { } t0) holes.Add(t0);
        if (also is { } a0) holes.Add(a0);
        TourLook.Dim(holes);
        if (TourLook.Begin("##slappyhookactiontour", pos, BoxW, step != null ? at / (float)list.Count : null))
        {
#if SELFTEST
            Drawn++;
#endif
            var w = Inner;
            if (step == null) DrawAsk(w);
            else DrawStep(step, list.Count, mine, w);
            last = ImGui.GetWindowSize();
        }
        TourLook.End();
        if (step != null)
        {
            if (target is { } tt) TourLook.Light(tt.Min, tt.Max, stepAt);
            if (also is { } aa) TourLook.Light(aa.Min, aa.Max, stepAt);
        }
    }

    private int shownStep = -1;
    private double stepAt;

    private void DrawAsk(float w)
    {
        TourLook.Header(Words.ActionTourAsk, w, false);
        Tutorial.WrappedText(Words.ActionTourAskText, w, false);
        if (cantStart != null)
        {
            ImGui.Dummy(new Vector2(1, 2 * S));
            Tutorial.WrappedText(cantStart, w, true);
        }
        Tutorial.BottomRow(w, null, Words.NotNow, Words.Begin, out var no, out var yes);
        if (no) Finish();
        if (yes) Begin();
    }

    private void DrawStep(Step step, int count, Actor? mine, float w)
    {
        var close = TourLook.Header(step.Title, w, true);
        Tutorial.WrappedText(Words.Renamed(step.Text), w, false);
        if (step.Hint is { } hint)
        {
            ImGui.Dummy(new Vector2(1, 2 * S));
            Tutorial.WrappedText(hint, w, true);
        }
        if (step.Note?.Invoke() is { } note)
        {
            ImGui.Dummy(new Vector2(1, 2 * S));
            Tutorial.WrappedText(note, w, true);
        }
        if (step.OnClone && mine?.LookReady != true)
        {
            ImGui.Dummy(new Vector2(1, 2 * S));
            if (clone == 0 && before != null && entered == at)
            {
                // changing zones, or removed by hand
                Tutorial.WrappedText(Words.ActionTourCloneGone, w, true);
                if (Gui.Button("##again", null, Words.ActionTourSpawnAgain, new Vector2(Gui.ButtonWidth(null, Words.ActionTourSpawnAgain), Gui.H))) SpawnAgain();
            }
            else Tutorial.WrappedText(Words.ActionTourComing, w, true);
        }
        if (step.Keys.Length > 0 || step.Command.Length > 0 || step.NoKey != null)
        {
            ImGui.Dummy(new Vector2(1, 4 * S));
            var x0 = ImGui.GetCursorPosX();
            if (step.Keys.Length > 0 || step.Command.Length > 0)
                KeyBlock.Draw(slappy, step.Keys, step.Command, x0, w, false, step.NoKey, tour: true);
            else Tutorial.WrappedText(step.NoKey!, w, true);
        }
        if (step.Window is { } win)
        {
            ImGui.Dummy(new Vector2(1, 2 * S));
            var shows = win.Open();
            var name = step.WindowName ?? step.Title;
            var label = shows ? Words.CloseWindowOf(name) : Words.OpenWindowOf(name);
            if (Gui.Button("##itswindow", null, label, new Vector2(Gui.ButtonWidth(null, label), Gui.H)))
            {
                win.Set(!shows);
                opened = !shows ? step : null;
            }
        }
        var lastStep = at == count;
        TourLook.Footer(w, $"{at}/{count}", at > 1, lastStep ? Words.Done : Words.Next, out var back, out var next);
        if (close || (next && lastStep)) Finish();
        else if (next || back)
        {
            // the next step starts clean
            StopEverything();
            CloseOpened();
            at += next ? 1 : -1;
        }
    }

    public void Measure()
    {
        var w = Inner;
        Fit.Check(Words.ActionTourAsk.ToUpperInvariant(), w);
        Tutorial.CheckLines(Words.ActionTourAskText, w, 4);
        foreach (var t in new[] { Words.ActionTourSlappyOff, Words.ActionTourNoActors, Words.ActionTourFull, Words.ActionTourCloneGone, Words.ActionTourComing })
            Tutorial.CheckLines(t, w, 3);
        Fit.Check(Words.ActionTourSpawnAgain, w - 12 * S);
        foreach (var s in steps)
        {
            Fit.Check(s.Title.ToUpperInvariant(), w);
            Tutorial.CheckLines(s.Text, w, 5);
            foreach (var n in s.Notes ?? Array.Empty<string>()) Tutorial.CheckLines(n, w, 3);
            if (s.Hint != null) Tutorial.CheckLines(s.Hint, w, 3);
            if (s.Window != null)
            {
                Fit.Check(Words.OpenWindowOf(s.WindowName ?? s.Title), w - 12 * S);
                Fit.Check(Words.CloseWindowOf(s.WindowName ?? s.Title), w - 12 * S);
            }
            if (s.Keys.Length > 0 || s.Command.Length > 0) KeyBlock.Measure(s.Keys, s.Command, w, s.NoKey, tour: true);
            else if (s.NoKey != null) Tutorial.CheckLines(s.NoKey, w, 3);
        }
        foreach (var (a, b) in new[] { (Words.NotNow, Words.Begin), (Words.Back, Words.Next), (Words.Back, Words.Done) })
            Fit.CheckWidth($"action tour: 12/12 [{a}] [{b}]", Fit.Width("12/12") + Gui.Gap * 2 + Gui.ButtonWidth(null, a) + Gui.Gap + Gui.ButtonWidth(null, b), w);
    }
}
