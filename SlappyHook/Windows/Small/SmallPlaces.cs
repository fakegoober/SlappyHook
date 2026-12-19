using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace SlappyHook.Windows;

/// <summary>
/// where the small windows sit. a window hangs from the side or bottom of another one without a gap, one
/// per place. dragging takes it and everything hanging from it along, with an outline for where it'll land.
/// in the open it stays on its own. close one and the next takes its place. a new window avoids the game's
/// own windows, but only when it opens
/// </summary>
public sealed class SmallPlaces
{
    private const float Gap = 0;
    /// <summary>how close it has to be to hang there</summary>
    private static float Snap => 20 * Ui.Gui.S;

    public enum Side { Right, Left, Below }

    /// <summary>Align next to it: 0 top, 1 middle, 2 bottom. under it: left, middle, right</summary>
    private sealed record Dock(object Parent, Side Side, int Align);

    private readonly record struct Rect(Vector2 At, Vector2 Size)
    {
        public float Right => At.X + Size.X;
        public float Bottom => At.Y + Size.Y;
        public bool Overlaps(Rect o) => At.X < o.Right - 2 && o.At.X < Right - 2 && At.Y < o.Bottom - 2 && o.At.Y < Bottom - 2;
    }

    /// <summary>the dps settings' tabs and slabs, nothing goes behind them</summary>
    public Func<Vector2, Vector2, (Vector2 At, Vector2 Size)?>? Blocked { get; set; }

    /// <summary>the dps settings</summary>
    public object? UnderHost { get; set; }

    /// <summary>for the log, when a drag starts and ends</summary>
    public Action<string>? Log { get; set; }

    /// <summary>party list, hotbars, chat and so on</summary>
    public Func<IEnumerable<(Vector2 At, Vector2 Size)>>? GameUi { get; set; }

    public static bool Shown { get; set; } = true;

    /// <summary>the dps settings use the same one</summary>
    public static void Outline(Vector2 at, Vector2 size)
    {
        if (!Shown) return;
        var draw = ImGui.GetForegroundDrawList();
        var colour = Ui.Theme.Current.Settings.Colour;
        draw.AddRectFilled(at, at + size, Ui.Theme.U32(colour with { W = 0.19f }), 6 * Ui.Gui.S);
        draw.AddRect(at, at + size, Ui.Theme.U32(colour), 6 * Ui.Gui.S, ImDrawFlags.None, 2 * Ui.Gui.S);
    }

    private readonly Func<IEnumerable<(object Window, Vector2 At, Vector2 Size)>> open;
    private readonly Dictionary<SmallWindow, Dock> docks = new();
    /// <summary>how far it still has to slide, only for drawing</summary>
    private readonly Dictionary<SmallWindow, Vector2> offsets = new();
    /// <summary>slides from here</summary>
    private readonly Dictionary<SmallWindow, Vector2> slideFrom = new();
    private readonly HashSet<SmallWindow> wasOpen = new();
    /// <summary>how far a window is pushed down by the dps settings' tabs</summary>
    private readonly Dictionary<SmallWindow, float> lifts = new();
    private SmallWindow? moving;
    /// <summary>where it was when you grabbed it, so a plain click changes nothing</summary>
    private (Vector2 At, Dock? Dock) taken;
    private string? lastAim;

    /// <summary>open: what shows now, the main window first</summary>
    public SmallPlaces(Func<IEnumerable<(object Window, Vector2 At, Vector2 Size)>> open) => this.open = open;

    private List<(object Window, Rect R)> Open() => open().Where(o => o.Size.X > 0).Select(o => (o.Window, new Rect(o.At, o.Size))).ToList();

    /// <summary>something else of ours is there</summary>
    public bool Covered(SmallWindow w, Vector2 at, Vector2 size)
    {
        var r = new Rect(at, size);
        return Open().Any(o => o.Window != w && o.R.Overlaps(r));
    }

    private bool InSubtree(object window, SmallWindow root)
    {
        if (window == root) return true;
        var at = window as SmallWindow;
        for (var i = 0; i < 32 && at != null && docks.TryGetValue(at, out var d); i++)
        {
            if (d.Parent == root) return true;
            at = d.Parent as SmallWindow;
        }
        return false;
    }

    private int Depth(SmallWindow w)
    {
        var depth = 0;
        for (var at = w; depth < 32 && docks.TryGetValue(at, out var d) && d.Parent is SmallWindow next; at = next) depth++;
        return depth;
    }

    private SmallWindow? Occupant(object parent, Side side, int align, SmallWindow? not = null) =>
        docks.FirstOrDefault(x => x.Key != not && x.Value.Parent == parent && x.Value.Side == side && x.Value.Align == align).Key;

    /// <summary>the last one hanging under it, or itself</summary>
    private SmallWindow Bottom(SmallWindow w)
    {
        var at = w;
        for (var i = 0; i < 32 && Occupant(at, Side.Below, 0) is { } next; i++) at = next;
        return at;
    }

    private static float Along(int align, float start, float length, float own) => MathF.Round(align switch
    {
        1 => start + (length - own) / 2,
        2 => start + length - own,
        _ => start,
    });

    private static int NearestAlong(float dropped, float start, float length, float own) =>
        Enumerable.Range(0, 3).OrderBy(a => MathF.Abs(Along(a, start, length, own) - dropped)).First();

    private static Vector2 SpotOf(Dock d, Rect parent, Vector2 own, float columnRight) => d.Side switch
    {
        Side.Right => new Vector2(MathF.Round(columnRight + Gap), Along(d.Align, parent.At.Y, parent.Size.Y, own.Y)),
        Side.Left => new Vector2(MathF.Round(parent.At.X - own.X - Gap), Along(d.Align, parent.At.Y, parent.Size.Y, own.Y)),
        _ => new Vector2(Along(d.Align, parent.At.X, parent.Size.X, own.X), MathF.Round(parent.Bottom + Gap)),
    };

    /// <summary>next to the dps settings it stays below their tabs. lift is how far that pushed it down</summary>
    private Vector2 SpotFor(object parent, Rect live, Dock d, Vector2 size, List<(object Window, Rect R)> all, out float lift)
    {
        lift = 0;
        if (parent == UnderHost)
        {
            var spot = SpotOf(d, live, size, live.Right);
            if (Blocked?.Invoke(live.At, live.Size) is { } b)
            {
                var tabs = new Rect(b.At, b.Size);
                var hit = d.Side switch
                {
                    Side.Right => tabs.At.X >= live.Right - 1,
                    Side.Left => tabs.Right <= live.At.X + 1,
                    _ => spot.X < tabs.Right && tabs.At.X < spot.X + size.X,
                };
                if (hit && spot.Y < tabs.Bottom) { lift = MathF.Round(tabs.Bottom) - spot.Y; spot.Y += lift; }
            }
            return spot;
        }
        return SpotOf(d, live, size, d.Side == Side.Right ? ColumnRight(parent, live, all) : 0);
    }

    /// <summary>the dps settings can be there already, so hang from those</summary>
    private object Beside(object parent, Side side, Dictionary<object, Rect> shown)
    {
        if (parent is SmallWindow || parent == UnderHost || UnderHost == null || side == Side.Below
            || !shown.TryGetValue(parent, out var main) || !shown.TryGetValue(UnderHost, out var dps)) return parent;
        if (side == Side.Right && MathF.Abs(dps.At.X - main.Right) < 8) return UnderHost;
        if (side == Side.Left && MathF.Abs(dps.Right - main.At.X) < 8) return UnderHost;
        return parent;
    }

    /// <summary>call before it opens. takes the first free place next to the main window</summary>
    public void Place(SmallWindow w)
    {
        docks.Remove(w);
        offsets.Remove(w);
        var all = Open().Where(o => o.Window != w).ToList();
        var host = all.FirstOrDefault(o => o.Window is not SmallWindow);
        if (host.Window == null) return;
        // the dps settings are there, so start right of them
        var dps = all.FirstOrDefault(o => o.Window == UnderHost);
        if (dps.Window != null && host.Window != UnderHost && MathF.Abs(dps.R.At.X - host.R.Right) < 8) host = dps;
        var size = w.LastSize.X > 0 ? w.LastSize : new Vector2(240, 200) * Ui.Gui.S;
        var screen = ImGui.GetMainViewport();
        var game = GameUi?.Invoke().Select(g => new Rect(g.At, g.Size)).ToList() ?? new List<Rect>();
        bool Fits(Rect r) => r.Bottom <= screen.Pos.Y + screen.Size.Y && r.Right <= screen.Pos.X + screen.Size.X && !game.Any(g => g.Overlaps(r))
                             && !all.Any(o => o.Window is SmallWindow s && !docks.ContainsKey(s) && o.R.Overlaps(r));
        (object Parent, Side Side)? first = null;
        var left = host.Window;
        var leftRect = host.R;
        for (var column = 0; column < 8; column++)
        {
            var top = Occupant(left, Side.Right, 0);
            if (top == null)
            {
                var spot = new Rect(new Vector2(leftRect.Right + Gap, leftRect.At.Y), size);
                first ??= (left, Side.Right);
                if (Fits(spot)) { Hang(w, left, Side.Right, 0, spot.At); return; }
                break;
            }
            var bottom = Bottom(top);
            var under = all.FirstOrDefault(o => o.Window == bottom);
            if (under.Window != null)
            {
                var spot = new Rect(new Vector2(under.R.At.X, under.R.Bottom + Gap), size);
                first ??= (bottom, Side.Below);
                if (Fits(spot)) { Hang(w, bottom, Side.Below, 0, spot.At); return; }
            }
            var column0 = all.Where(o => InSubtree(o.Window, top) && (o.Window == top || docks[(SmallWindow)o.Window].Side == Side.Below)).ToList();
            leftRect = column0.Count == 0 ? leftRect : new Rect(new Vector2(column0.Min(c => c.R.At.X), column0.Min(c => c.R.At.Y)),
                new Vector2(column0.Max(c => c.R.Right) - column0.Min(c => c.R.At.X), column0.Max(c => c.R.Bottom) - column0.Min(c => c.R.At.Y)));
            left = top;
        }
        // nothing is free, so the first place there is
        if (first is { } f) Hang(w, f.Parent, f.Side, 0, null);
    }

    private void Hang(SmallWindow w, object parent, Side side, int align, Vector2? at)
    {
        docks[w] = new Dock(parent, side, align);
        if (at is { } a) w.PlaceAt = a;
    }

    /// <summary>the one being dragged</summary>
    private unsafe SmallWindow? Moving(List<(object Window, Rect R)> all)
    {
        var now = ImGui.GetCurrentContext().MovingWindow;
        if (now.IsNull) return null;
        foreach (var (o, _) in all)
            if (o is SmallWindow s && ImGuiP.FindWindowByName(s.WindowName) is var p && !p.IsNull && (nint)p.Handle == (nint)now.Handle) return s;
        return null;
    }

    /// <summary>where it would land: next to or under something, or in another one's place</summary>
    private (object Parent, Side Side, int Align, float Far)? Target(SmallWindow w, Rect me, List<(object Window, Rect R)> all, float? reach = null)
    {
        var most = reach ?? Snap;
        (object Parent, Side Side, int Align, float Far)? best = null;
        void Consider(object parent, Side side, int align, float far)
        {
            if (far > most || (best != null && far >= best.Value.Far) || Covers(parent, side, align)) return;
            best = (parent, side, align, far);
        }
        // never over another window. whatever hangs there now moves under it, so that doesn't count
        bool Covers(object parent, Side side, int align)
        {
            if (all.FirstOrDefault(o => o.Window == parent) is not { Window: not null } p) return false;
            var spot = SpotFor(parent, p.R, new Dock(parent, side, align), me.Size, all, out _);
            var rect = new Rect(spot, me.Size);
            var there = Occupant(parent, side, align, w);
            return all.Any(o => !InSubtree(o.Window, w) && (there == null || !InSubtree(o.Window, there)) && o.R.Overlaps(rect));
        }
        foreach (var (target, live) in all)
        {
            if (InSubtree(target, w)) continue;
            var t = live;
            var side = live;
            var across = me.At.X < t.Right && t.At.X < me.Right;
            var down = me.At.Y < t.Bottom && t.At.Y < me.Bottom;
            if (across) Consider(target, Side.Below, NearestAlong(me.At.X, t.At.X, t.Size.X, me.Size.X), MathF.Abs(me.At.Y - (t.Bottom + Gap)));
            if (down) Consider(target, Side.Right, NearestAlong(me.At.Y, side.At.Y, side.Size.Y, me.Size.Y), MathF.Abs(me.At.X - (side.Right + Gap)));
            if (down) Consider(target, Side.Left, NearestAlong(me.At.Y, side.At.Y, side.Size.Y, me.Size.Y), MathF.Abs(me.Right + Gap - side.At.X));
            // on its top edge: takes its place
            if (across && target is SmallWindow hung && docks.TryGetValue(hung, out var d))
                Consider(d.Parent, d.Side, d.Align, MathF.Abs(me.Bottom + Gap - live.At.Y));
        }
        return best;
    }

    /// <summary>the window that was there goes under it</summary>
    private void Drop(SmallWindow w, Rect me, List<(object Window, Rect R)> all)
    {
        // it can't stay on top of one of ours, so take the nearest place
        var over = all.Any(o => !InSubtree(o.Window, w) && o.R.Overlaps(me));
        var found = Target(w, me, all) ?? (over ? Target(w, me, all, float.MaxValue) : null);
        Log?.Invoke($"drop {w.WindowName}: {(found is { } f ? $"{f.Side} {f.Align} of {(f.Parent as Dalamud.Interface.Windowing.Window)?.WindowName}, {f.Far:0} px" : "free")}{(over ? " (was over a window)" : "")}");
        if (found is not { } t) return;
        var there = Occupant(t.Parent, t.Side, t.Align, w);
        docks[w] = new Dock(t.Parent, t.Side, t.Align);
        slideFrom[w] = me.At;
        if (there == null) return;
        var under = Bottom(w);
        docks[there] = new Dock(under, Side.Below, 0);
        if (all.FirstOrDefault(o => o.Window == there) is { Window: not null } was) slideFrom[there] = was.R.At;
    }

    /// <summary>what hung under it takes its place, or else the first one next to it</summary>
    private void Closed(SmallWindow gone, List<(object Window, Rect R)> all)
    {
        var children = docks.Where(x => x.Value.Parent == gone).OrderBy(x => x.Value.Side == Side.Below ? 0 : 1).ThenBy(x => x.Value.Align).Select(x => x.Key).ToList();
        var had = docks.TryGetValue(gone, out var own) ? own : null;
        docks.Remove(gone);
        offsets.Remove(gone);
        lifts.Remove(gone);
        if (children.Count == 0) return;
        var heir = children[0];
        if (had != null) docks[heir] = had;
        else docks.Remove(heir);
        foreach (var c in children.Skip(1)) docks[c] = docks[c] with { Parent = heir };
        if (all.FirstOrDefault(o => o.Window == heir) is { Window: not null } at) slideFrom[heir] = at.R.At;
    }

    /// <summary>every frame, before the windows draw</summary>
    public void Follow()
    {
        var all = Open();
        foreach (var w in wasOpen.Where(w => !w.IsOpen).ToList())
        {
            wasOpen.Remove(w);
            Closed(w, all);
        }
        foreach (var (o, _) in all)
            if (o is SmallWindow s) wasOpen.Add(s);

        var now = Moving(all);
        if (now != moving)
        {
            if (moving != null && all.FirstOrDefault(o => o.Window == moving) is { Window: not null } dropped)
            {
                if (Vector2.Distance(dropped.R.At, taken.At) < 2) { if (taken.Dock != null) docks[moving] = taken.Dock; }
                else Drop(moving, dropped.R, all);
            }
            if (now != null)
            {
                Log?.Invoke($"drag {now.WindowName}");
                taken = (all.First(o => o.Window == now).R.At, docks.TryGetValue(now, out var had) ? had : null);
                docks.Remove(now);
                offsets.Remove(now);
                slideFrom.Remove(now);
            }
            moving = now;
        }

        var aim = moving != null && all.FirstOrDefault(o => o.Window == moving) is { Window: not null } h && Vector2.Distance(h.R.At, taken.At) >= 2
            ? Target(moving, h.R, all) : null;
        var aimText = aim is { } a ? $"{a.Side} {a.Align} of {(a.Parent as Dalamud.Interface.Windowing.Window)?.WindowName}" : null;
        if (moving != null && aimText != lastAim) Log?.Invoke($"aim {moving.WindowName}: {aimText ?? "nothing"}");
        lastAim = aimText;
        if (moving != null && all.FirstOrDefault(o => o.Window == moving) is { Window: not null } held
            && aim is { } t && all.FirstOrDefault(o => o.Window == t.Parent) is { Window: not null } p)
        {
            var shownNow = all.ToDictionary(o => o.Window, o => o.R);
            var to = Beside(t.Parent, t.Side, shownNow);
            var spot = SpotFor(to, shownNow[to], new Dock(to, t.Side, t.Align), held.R.Size, all, out _);
            var draw = ImGui.GetForegroundDrawList();
            Outline(spot, held.R.Size);
        }

        if (docks.Count == 0) return;
        // parents first, so a stack moves as one
        var shown = all.ToDictionary(o => o.Window, o => o.R);
        var dt = ImGui.GetIO().DeltaTime;
        foreach (var (w, d) in docks.OrderBy(x => Depth(x.Key)).ThenBy(x => x.Value.Side == Side.Below ? 0 : 1).ToArray())
        {
            if (!shown.TryGetValue(w, out var own)) continue;
            // the dps settings can be in between
            var by = Beside(d.Parent, d.Side, shown);
            if (!shown.TryGetValue(by, out var parentLive)) continue;
            var spot = SpotFor(by, parentLive, d, own.Size, all, out var lift);
            if (slideFrom.Remove(w, out var from)) offsets[w] = from - spot;
            var offset = offsets.TryGetValue(w, out var o) ? o : Vector2.Zero;
            // the tabs came or left, so slide
            if (lifts.TryGetValue(w, out var was) && MathF.Abs(was - lift) >= 1) offset.Y += was - lift;
            lifts[w] = lift;
            if (offset != Vector2.Zero)
            {
                // about 0.15 s
                offset *= MathF.Max(0, 1 - dt * 14);
                if (offset.Length() < 0.5f) offset = Vector2.Zero;
                if (offset == Vector2.Zero) offsets.Remove(w);
                else offsets[w] = offset;
            }
            var at = new Vector2(MathF.Round(spot.X + offset.X), MathF.Round(spot.Y + offset.Y));
            shown[w] = new Rect(at, own.Size);
            if (Vector2.Distance(at, own.At) >= 1) w.PlaceAt = at;
        }
    }

    /// <summary>right of everything under it too, so a wider one isn't covered</summary>
    private float ColumnRight(object parent, Rect parentRect, List<(object Window, Rect R)> all)
    {
        var right = parentRect.Right;
        if (parent is not SmallWindow top) return right;
        foreach (var (w, r) in all)
            if (w is SmallWindow s && s != top && InSubtree(s, top) && docks.TryGetValue(s, out var d) && d.Side == Side.Below) right = MathF.Max(right, r.Right);
        return right;
    }
}
