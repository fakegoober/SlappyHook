using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static SlappyHook.Windows.SmallLayout;

namespace SlappyHook.Windows;

/// <summary>
/// where the small windows sit. a window hangs from the side or bottom of another one without a gap, one
/// per place. they pack like blocks: a wide one only takes room beside itself. dragging takes it and everything hanging from it along, with an outline for where it'll land.
/// in the open it stays on its own. close one and the next takes its place. a new window avoids the game's
/// own windows, but only when it opens
/// </summary>
public sealed class SmallPlaces
{
    private const float Gap = 0;
    /// <summary>how close it has to be to hang there</summary>
    private static float Snap => 20 * Ui.Gui.S;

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
    /// <summary>how far a window steps aside, for the screen's edge or another window. worked out again every frame, so it comes back</summary>
    private readonly Dictionary<SmallWindow, Vector2> asides = new();
    /// <summary>where you dropped the ones that hang from nothing</summary>
    private readonly Dictionary<SmallWindow, Vector2> homes = new();
    /// <summary>never drawn before, so placed by a guess. placed again once it has its size</summary>
    private readonly Dictionary<SmallWindow, int> guessed = new();
    private readonly SmallLayout layout = new(), trying = new();
    private Answer? answer;
    private Input? asked;
    private bool fresh;
    private float rest;
    private SmallWindow? moving;
    /// <summary>where it was when you grabbed it, so a plain click changes nothing</summary>
    private (Vector2 At, Dock? Dock, Vector2? Home) taken;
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

    /// <summary>what its stack hangs from in the end, how many columns right of that it is, and if any of it goes left</summary>
    private (object Root, int Columns, bool Left) Chain(SmallWindow w)
    {
        object at = w;
        var (columns, left) = (0, false);
        for (var i = 0; i < 32 && at is SmallWindow s && docks.TryGetValue(s, out var d); i++)
        {
            if (d.Side == Side.Right) columns++;
            left |= d.Side == Side.Left;
            at = d.Parent;
        }
        return (at, columns, left);
    }

    /// <summary>right until it covers none of them</summary>
    private static float Past(Rect r, IEnumerable<Rect> others)
    {
        var list = others.ToList();
        for (var i = 0; i < 32; i++)
        {
            var hit = list.Where(o => o.Overlaps(r)).ToList();
            if (hit.Count == 0) break;
            r = r with { At = r.At with { X = MathF.Round(hit.Max(o => o.Right)) } };
        }
        return r.At.X;
    }

    /// <summary>the screen to stay on, for the main window's place. null: the game's</summary>
    public Func<Vector2, Vector2, (Vector2 At, Vector2 Size)?>? ScreenOf { get; set; }

    private Rect Screen()
    {
        if (ScreenOf != null && Open().FirstOrDefault(o => o.Window is not SmallWindow) is { Window: not null } main && ScreenOf(main.R.At, main.R.Size) is { } s) return new Rect(s.At, s.Size);
        var v = ImGui.GetMainViewport();
        return new Rect(v.WorkPos, v.WorkSize);
    }

    private static bool Inside(Rect r, Rect screen) =>
        r.At.X >= screen.At.X - 1 && r.At.Y >= screen.At.Y - 1 && r.Right <= screen.Right + 1 && r.Bottom <= screen.Bottom + 1;

    /// <summary>too big for it: its top left corner wins</summary>
    private static Vector2 Within(Vector2 at, Vector2 size, Rect screen) => new(
        MathF.Max(screen.At.X, MathF.Min(at.X, screen.Right - size.X)), MathF.Max(screen.At.Y, MathF.Min(at.Y, screen.Bottom - size.Y)));

    /// <summary>the main window, the dps settings and their tabs: those we can't move</summary>
    private List<Rect> Fixed(List<(object Window, Rect R)> all)
    {
        var list = all.Where(o => o.Window is not SmallWindow).Select(o => o.R).ToList();
        if (all.FirstOrDefault(o => o.Window == UnderHost) is { Window: not null } dps && Blocked?.Invoke(dps.R.At, dps.R.Size) is { } b) list.Add(new Rect(b.At, b.Size));
        return list;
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

    /// <summary>never before the start, so a longer one only lines up there</summary>
    private static float Along(int align, float start, float length, float own) => MathF.Round(own >= length ? start : align switch
    {
        1 => start + (length - own) / 2,
        2 => start + length - own,
        _ => start,
    });

    private static Vector2 SpotOf(Dock d, Rect parent, Vector2 own) => d.Side switch
    {
        Side.Right => new Vector2(MathF.Round(parent.Right + Gap), Along(d.Align, parent.At.Y, parent.Size.Y, own.Y)),
        Side.Left => new Vector2(MathF.Round(parent.At.X - own.X - Gap), Along(d.Align, parent.At.Y, parent.Size.Y, own.Y)),
        _ => new Vector2(Along(d.Align, parent.At.X, parent.Size.X, own.X), MathF.Round(parent.Bottom + Gap)),
    };

    /// <summary>next to the dps settings it stays below their tabs. lift is how far that pushed it down</summary>
    private Vector2 SpotFor(object parent, Rect live, Dock d, Vector2 size, out float lift)
    {
        lift = 0;
        if (parent == UnderHost)
        {
            var spot = SpotOf(d, live, size);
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
        return SpotOf(d, live, size);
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
        asides.Remove(w);
        homes.Remove(w);
        slideFrom.Remove(w);
        var all = Open().Where(o => o.Window != w).ToList();
        var host = all.FirstOrDefault(o => o.Window is not SmallWindow);
        if (host.Window == null) return;
        // the dps settings are there, so start right of them
        var dps = all.FirstOrDefault(o => o.Window == UnderHost);
        if (dps.Window != null && host.Window != UnderHost && MathF.Abs(dps.R.At.X - host.R.Right) < 8) host = dps;
        if (w.LastSize.X <= 0) guessed[w] = ImGui.GetFrameCount();
        var size = w.LastSize.X > 0 ? w.LastSize : new Vector2(240, 200) * Ui.Gui.S;
        var screen = Screen();
        var game = GameUi?.Invoke().Select(g => new Rect(g.At, g.Size)).ToList() ?? new List<Rect>();
        bool Fits(Rect r) => Inside(r, screen) && !game.Any(g => g.Overlaps(r));
        var ours = all.Where(o => o.Window is SmallWindow).Select(o => o.R).Concat(Fixed(all)).ToList();
        (object Parent, Side Side, Vector2 At)? first = null;
        // flush first. only if that's nowhere, next to whatever wide one is in the way
        foreach (var flush in new[] { true, false })
        {
            var left = host;
            for (var column = 0; column < 8; column++)
            {
                var top = Occupant(left.Window, Side.Right, 0);
                var (parent, side) = top == null ? (left.Window, Side.Right) : (Bottom(top), Side.Below);
                var by = all.FirstOrDefault(o => o.Window == parent);
                if (by.Window != null)
                {
                    var spot = new Rect(SpotFor(parent, by.R, new Dock(parent, side, 0), size, out _), size);
                    first ??= (parent, side, spot.At);
                    var past = Past(spot, ours);
                    if ((!flush || past == spot.At.X) && Fits(spot = spot with { At = spot.At with { X = past } }))
                    {
                        Hang(w, parent, side, 0, spot.At);
                        return;
                    }
                }
                if (top == null) break;
                left = all.FirstOrDefault(o => o.Window == top);
                if (left.Window == null) break;
            }
        }
        if (first is not { } f) return;
        // no column has room, so the layout finds it a place
        Hang(w, f.Parent, f.Side, 0, Within(f.At, size, screen));
    }

    private void Hang(SmallWindow w, object parent, Side side, int align, Vector2? at)
    {
        docks[w] = new Dock(parent, side, align);
        fresh = true;
        if (at is { } a) w.PlaceAt = a;
    }

    /// <summary>the one being dragged</summary>
    private unsafe SmallWindow? Moving(List<(object Window, Rect R)> all)
    {
        var now = ImGui.GetCurrentContext().MovingWindow;
        if (now.IsNull) return null;
        foreach (var (o, _) in all)
            if (o is SmallWindow s && ImGuiP.FindWindowByName(s.WindowName) is var p && !p.IsNull && ((nint)p.Handle == (nint)now.Handle || (nint)p.Handle == (nint)now.RootWindow.Handle)) return s;
        return null;
    }

    /// <summary>some window is being dragged, also the main one</summary>
    private static bool Holding() => !ImGui.GetCurrentContext().MovingWindow.IsNull;

    /// <summary>where it would land: next to or under something, or in another one's place</summary>
    private (object Parent, Side Side, int Align, float Far)? Target(SmallWindow w, Rect me, List<(object Window, Rect R)> all, float? reach = null)
    {
        var most = reach ?? Snap;
        (object Parent, Side Side, int Align, float Far)? best = null;
        var nearest = float.MaxValue;
        // far is to the edge. several can share that edge, so the one that moves it the least wins
        void Consider(object parent, Side side, int align, float far, float move)
        {
            if (far > most || move >= nearest || Covers(parent, side, align)) return;
            best = (parent, side, align, far);
            nearest = move;
        }
        void Hung(object target, Rect live, Side side, float far)
        {
            for (var align = 0; align < 3; align++)
                Consider(target, side, align, far, Vector2.Distance(me.At, SpotFor(target, live, new Dock(target, side, align), me.Size, out _)));
        }
        // never over another window. whatever hangs there now moves under it, so that doesn't count
        bool Covers(object parent, Side side, int align)
        {
            if (all.FirstOrDefault(o => o.Window == parent) is not { Window: not null } p) return false;
            var spot = SpotFor(parent, p.R, new Dock(parent, side, align), me.Size, out _);
            var rect = new Rect(spot, me.Size);
            // it shows where it lands, so a place off the screen is none
            if (!Inside(rect, Screen()) && me.Size.Y <= Screen().Size.Y && me.Size.X <= Screen().Size.X) return true;
            var there = Occupant(parent, side, align, w);
            return Fixed(all).Any(o => o.Overlaps(rect)) || all.Any(o => !InSubtree(o.Window, w) && (there == null || !InSubtree(o.Window, there)) && o.R.Overlaps(rect));
        }
        foreach (var (target, live) in all)
        {
            if (InSubtree(target, w)) continue;
            // looking further, anything goes
            var across = reach != null || me.At.X < live.Right && live.At.X < me.Right;
            var down = reach != null || me.At.Y < live.Bottom && live.At.Y < me.Bottom;
            if (across) Hung(target, live, Side.Below, MathF.Abs(me.At.Y - (live.Bottom + Gap)));
            if (down) Hung(target, live, Side.Right, MathF.Abs(me.At.X - (live.Right + Gap)));
            if (down) Hung(target, live, Side.Left, MathF.Abs(me.Right + Gap - live.At.X));
            // on its top edge: takes its place
            if (across && target is SmallWindow hung && docks.TryGetValue(hung, out var d))
            {
                var far = MathF.Abs(me.Bottom + Gap - live.At.Y);
                Consider(d.Parent, d.Side, d.Align, far, far);
            }
        }
        return best;
    }

#if SELFTEST
    public void DropAt(SmallWindow w, Vector2 at)
    {
        docks.Remove(w);
        homes.Remove(w);
        Drop(w, new Rect(at, w.LastSize), Open());
    }

    /// <summary>where w would land, dropped at that spot</summary>
    public string Aim(SmallWindow w, Vector2 at) =>
        Target(w, new Rect(at, w.LastSize), Open()) is { } t ? $"{t.Side} {t.Align} of {(t.Parent as Dalamud.Interface.Windowing.Window)?.WindowName.Split('#')[0]}" : "nothing";
#endif

    /// <summary>it can't stay on top of one of ours, so there it's the nearest place. drop and outline both ask this</summary>
    private (object Parent, Side Side, int Align, float Far)? Landing(SmallWindow w, Rect me, List<(object Window, Rect R)> all) =>
        Target(w, me, all) ?? (all.Any(o => !InSubtree(o.Window, w) && o.R.Overlaps(me with { At = Within(me.At, me.Size, Screen()) })) ? Target(w, me, all, float.MaxValue) : null);

    private void Drop(SmallWindow w, Rect me, List<(object Window, Rect R)> all)
    {
        var found = Landing(w, me, all);
        Log?.Invoke($"drop {w.WindowName}: {(found is { } f ? $"{f.Side} {f.Align} of {(f.Parent as Dalamud.Interface.Windowing.Window)?.WindowName}, {f.Far:0} px" : "free")}");
        slideFrom[w] = me.At;
        if (found is { } t) Hook(w, new Dock(t.Parent, t.Side, t.Align), all);
        else homes[w] = Within(me.At, me.Size, Screen());
        fresh = true;
    }

    /// <summary>the window that was there goes under its stack. returns that one</summary>
    private static SmallWindow? Insert(Dictionary<SmallWindow, Dock> docks, SmallWindow w, Dock d)
    {
        var there = docks.FirstOrDefault(x => x.Key != w && x.Value.Parent == d.Parent && x.Value.Side == d.Side && x.Value.Align == d.Align).Key;
        docks[w] = d;
        if (there == null) return null;
        var under = w;
        for (var i = 0; i < 32 && docks.FirstOrDefault(x => x.Key != there && x.Value is { Side: Side.Below, Align: 0 } b && b.Parent == under).Key is { } next; i++) under = next;
        docks[there] = new Dock(under, Side.Below, 0);
        return there;
    }

    /// <summary>what the layout needs to know, without what you hold and its stack</summary>
    private Input Ask(List<(object Window, Rect R)> all, Dictionary<SmallWindow, Dock> docks, bool fresh)
    {
        var s = Screen();
        var ask = new Input { Screen = new Box(s.At, s.Size), Scale = Ui.Gui.S, Fresh = fresh };
        foreach (var (o, r) in all)
            if (o is not SmallWindow) ask.Hosts.Add((o, new Box(r.At, r.Size)));
            else if (o is SmallWindow w && (docks.ContainsKey(w) || homes.ContainsKey(w)))
                ask.Items.Add(new Item(w, w.RestSize, docks.GetValueOrDefault(w), homes.TryGetValue(w, out var home) ? home : r.At));
        if (all.FirstOrDefault(o => o.Window == UnderHost) is { Window: not null } dps && Blocked?.Invoke(dps.R.At, dps.R.Size) is { } b) ask.Tabs = new Box(b.At, b.Size);
        return ask;
    }

    /// <summary>true right after something opened, closed or was dropped, and once nothing changed for 0.3 s</summary>
    private bool Quiet(Input ask)
    {
        rest += ImGui.GetIO().DeltaTime;
        var same = asked != null && asked.Screen == ask.Screen && asked.Hosts.SequenceEqual(ask.Hosts) && asked.Tabs == ask.Tabs
                   && asked.Items.Count == ask.Items.Count && asked.Items.Zip(ask.Items).All(x => x.First.Window == x.Second.Window && x.First.Size == x.Second.Size);
        // the main window or the screen changed, so where they stood last says nothing
        if (asked == null || asked.Screen != ask.Screen || !asked.Hosts.SequenceEqual(ask.Hosts)) (answer, fresh) = (null, true);
        if (asked == null || asked.Items.Count != ask.Items.Count) fresh = true;
        if (!same) rest = 0;
        asked = ask;
        var now = fresh || rest >= 0.3f;
        fresh = false;
        return now;
    }

    /// <summary>the window that was there goes under it</summary>
    private void Hook(SmallWindow w, Dock d, List<(object Window, Rect R)> all)
    {
        homes.Remove(w);
        if (Insert(docks, w, d) is not { } there) return;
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
        asides.Remove(gone);
        slideFrom.Remove(gone);
        var home = homes.Remove(gone, out var spot) ? spot : (Vector2?)null;
        if (children.Count == 0) return;
        var heir = children[0];
        if (had != null) docks[heir] = had;
        else
        {
            docks.Remove(heir);
            if (home is { } h) homes[heir] = h;
        }
        // one per place
        foreach (var c in children.Skip(1))
            docks[c] = Occupant(heir, docks[c].Side, docks[c].Align) == null ? docks[c] with { Parent = heir } : new Dock(Bottom(heir), Side.Below, 0);
        // the one you hold goes back there on a plain click
        if (taken.Dock?.Parent == gone) taken.Dock = taken.Dock with { Parent = heir };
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
        foreach (var w in guessed.Where(x => ImGui.GetFrameCount() - x.Value >= 4).Select(x => x.Key).ToList())
        {
            guessed.Remove(w);
            if (w.IsOpen && w.LastSize.X > 0 && w != now && docks.ContainsKey(w) && !docks.Any(x => x.Value.Parent == w)) Place(w);
        }
        if (now != moving)
        {
            if (moving != null && all.FirstOrDefault(o => o.Window == moving) is { Window: not null } dropped)
            {
                if (Vector2.Distance(dropped.R.At, taken.At) < 2)
                {
                    if (taken.Dock is { } back && all.Any(o => o.Window == back.Parent)) Hook(moving, back, all);
                    else homes[moving] = taken.Home ?? dropped.R.At;
                }
                else Drop(moving, dropped.R, all);
            }
            if (now != null)
            {
                Log?.Invoke($"drag {now.WindowName}");
                taken = (all.First(o => o.Window == now).R.At, docks.TryGetValue(now, out var had) ? had : null, homes.TryGetValue(now, out var home) ? home : null);
                docks.Remove(now);
                offsets.Remove(now);
                slideFrom.Remove(now);
                asides.Remove(now);
                homes.Remove(now);
            }
            moving = now;
        }

        var aim = moving != null && all.FirstOrDefault(o => o.Window == moving) is { Window: not null } h && Vector2.Distance(h.R.At, taken.At) >= 2
            ? Landing(moving, h.R, all) : null;
        var aimText = aim is { } a ? $"{a.Side} {a.Align} of {(a.Parent as Dalamud.Interface.Windowing.Window)?.WindowName}" : null;
        if (moving != null && aimText != lastAim) Log?.Invoke($"aim {moving.WindowName}: {aimText ?? "nothing"}");
        lastAim = aimText;
        if (moving != null && all.FirstOrDefault(o => o.Window == moving) is { Window: not null } held
            && aim is { } t && all.FirstOrDefault(o => o.Window == t.Parent) is { Window: not null } p)
        {
            // the same question as the drop asks, so it lands there
            var tried = docks.ToDictionary(x => x.Key, x => x.Value);
            Insert(tried, moving, new Dock(t.Parent, t.Side, t.Align));
            var there = trying.Settle(Ask(all, tried, true), answer);
            if (there.At.TryGetValue(moving, out var spot)) Outline(spot.At, held.R.Size);
        }
        // in the open it only moves if it's partly off the screen
        else if (moving != null && all.FirstOrDefault(o => o.Window == moving) is { Window: not null } loose && Vector2.Distance(loose.R.At, taken.At) >= 2
            && Within(loose.R.At, loose.R.Size, Screen()) is var lands && lands != loose.R.At) Outline(lands, loose.R.Size);

        // the dps settings closed, so what hung there goes to the main window
        if (UnderHost != null && all.All(o => o.Window != UnderHost) && all.FirstOrDefault(o => o.Window is not SmallWindow) is { Window: not null } main)
            foreach (var (w, d) in docks.Where(x => x.Value.Parent == UnderHost).ToList())
            {
                docks[w] = Occupant(main.Window, d.Side, d.Align) is { } top ? new Dock(Bottom(top), Side.Below, 0) : d with { Parent = main.Window };
                if (all.FirstOrDefault(o => o.Window == w) is { Window: not null } own) slideFrom[w] = own.R.At;
            }
        foreach (var (o, r) in all)
            if (o is SmallWindow s && s != moving && !docks.ContainsKey(s)) homes.TryAdd(s, r.At);

        // where everything belongs, parents and the columns further left first. the slide comes on top, so a stack moves as one
        var shown = all.ToDictionary(o => o.Window, o => o.R);
        // while something is held, everything else keeps its place. it sorts itself out once you let go
        var still = Holding();
        if (!still)
        {
            var ask = Ask(all, docks, false);
            ask.Fresh = Quiet(ask);
            answer = layout.Settle(ask, answer);
        }
        // the layout works with the size they'll have, so a window that's still growing takes the ones under it along
        var resting = all.ToDictionary(o => o.Window, o => o.Window is SmallWindow s ? o.R with { Size = s.RestSize } : o.R);
        Vector2 Away(SmallWindow w, Vector2 home)
        {
            if (still || answer == null || !answer.At.TryGetValue(w, out var box)) return asides.TryGetValue(w, out var before) ? before : Vector2.Zero;
            resting[w] = new Rect(box.At, box.Size);
            return box.At - home;
        }
        var slides = new Dictionary<object, Vector2>();
        var dt = ImGui.GetIO().DeltaTime;
        foreach (var w in homes.Keys.ToList())
            if (shown.TryGetValue(w, out var own)) Settle(w, own, homes[w], Away(w, homes[w]), Vector2.Zero);
        foreach (var (w, d, chain) in docks.Select(x => (x.Key, x.Value, Chain: Chain(x.Key))).OrderBy(x => x.Chain.Columns).ThenBy(x => Depth(x.Key)).ToArray())
        {
            if (!shown.TryGetValue(w, out var own)) continue;
            // the dps settings can be in between
            var by = Beside(d.Parent, d.Side, shown);
            if (!shown.TryGetValue(by, out var parent)) continue;
            var spot = SpotFor(by, parent, d, own.Size, out var lift);
            var away = Away(w, SpotFor(by, resting[by], d, w.RestSize, out _));
            // the tabs came or left, so slide
            var lifted = lifts.TryGetValue(w, out var was) && MathF.Abs(was - lift) >= 1 ? was - lift : 0;
            lifts[w] = lift;
            Settle(w, own, spot, away, slides.TryGetValue(by, out var c) ? c : Vector2.Zero, lifted);
        }

        void Settle(SmallWindow w, Rect own, Vector2 spot, Vector2 away, Vector2 carried, float lifted = 0)
        {
            spot += away;
            shown[w] = new Rect(spot, own.Size);
            if (slideFrom.Remove(w, out var from))
            {
                offsets[w] = from - spot - carried;
                asides.Remove(w);
            }
            var offset = offsets.TryGetValue(w, out var o) ? o : Vector2.Zero;
            if (asides.TryGetValue(w, out var was) && Vector2.Distance(was, away) >= 1) offset += was - away;
            asides[w] = away;
            offset.Y += lifted;
            if (offset != Vector2.Zero)
            {
                // about 0.15 s
                offset *= MathF.Max(0, 1 - dt * 14);
                if (offset.Length() < 0.5f) offset = Vector2.Zero;
                if (offset == Vector2.Zero) offsets.Remove(w);
                else offsets[w] = offset;
            }
            slides[w] = carried + offset;
            var at = new Vector2(MathF.Round(spot.X + slides[w].X), MathF.Round(spot.Y + slides[w].Y));
            // every frame: imgui pulls a window back onto the screen in any frame that doesn't say where it goes
            w.PlaceAt = at;
        }
    }
}
