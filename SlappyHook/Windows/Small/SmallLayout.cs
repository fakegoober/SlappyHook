using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Windows;

/// <summary>
/// where the windows are shown. a pure function of the docks, the sizes, the screen and the last answer, so the
/// outline can ask it too. it never changes a dock: with room again everything is back where it was asked to be
/// </summary>
public sealed class SmallLayout
{
    public enum Side { Right, Left, Below }

    /// <summary>what was asked for. only opening, dropping and closing change it</summary>
    public sealed record Dock(object Parent, Side Side, int Align);

    public readonly record struct Box(Vector2 At, Vector2 Size)
    {
        public float X => At.X;
        public float Y => At.Y;
        public float Right => At.X + Size.X;
        public float Bottom => At.Y + Size.Y;
        public bool Overlaps(Box o, float room = 0) => X < o.Right - room && o.X < Right - room && Y < o.Bottom - room && o.Y < Bottom - room;
        public bool Within(Box o, float room = 0) => X >= o.X + room && Y >= o.Y + room && Right <= o.Right - room && Bottom <= o.Bottom - room;
    }

    /// <summary>dock null: it stands on its own at Home</summary>
    public readonly record struct Item(object Window, Vector2 Size, Dock? Dock, Vector2 Home);

    /// <summary>why a window isn't where its dock says</summary>
    public enum Why { Home, Slid, Stepped, Mirrored, Moved, Spot, NoRoom }

    public readonly record struct Stay(Why Why, Dock? Dock, Vector2 At);

    public sealed class Input
    {
        public Box Screen;
        public float Scale = 1;
        /// <summary>the main window and the dps settings, never moved</summary>
        public List<(object Window, Box Box)> Hosts = new();
        /// <summary>the dps settings' side tabs</summary>
        public Box? Tabs;
        public List<Item> Items = new();
        /// <summary>something was just opened, closed or dropped, or nothing changed for 0.3 s. otherwise whoever moved away stays there as long as that works</summary>
        public bool Fresh;
    }

    public sealed class Answer
    {
        public readonly Dictionary<object, Box> At = new();
        public readonly Dictionary<object, Stay> Stays = new();
        /// <summary>placed before the others, as they'd find no room otherwise</summary>
        public readonly List<object> First = new();
        public int NoRoom;
    }

    private const float Touch = 2;   // this much over each other still counts as flush

    private Input input = null!;
    private Answer last = new(), now = new();
    private bool quick;
    private object? stepped;
    private Input? seen;
    private Answer? given;
    private readonly List<(object Window, Box Box)> placed = new();
    private readonly List<Item> order = new(), later = new();
    private readonly Dictionary<object, Item> items = new();
    private readonly HashSet<object> left = new(), flipped = new();
    /// <summary>where they'd be on an endless screen, for one whose parent has no place yet</summary>
    private readonly Dictionary<object, Box> wished = new();

    public Answer Settle(Input i, Answer? before)
    {
        // nothing changed, so neither does the answer
        if (before != null && before == given && Same(i, seen)) return before;
        var answer = Work(i, before);
        (seen, given) = (i, answer);
        return answer;
    }

    private static bool Same(Input a, Input? b)
    {
        if (b == null || a.Screen != b.Screen || a.Scale != b.Scale || a.Fresh != b.Fresh || a.Tabs != b.Tabs || a.Hosts.Count != b.Hosts.Count || a.Items.Count != b.Items.Count) return false;
        for (var n = 0; n < a.Hosts.Count; n++) if (a.Hosts[n] != b.Hosts[n]) return false;
        for (var n = 0; n < a.Items.Count; n++) if (a.Items[n] != b.Items[n]) return false;
        return true;
    }

    private Answer Work(Input i, Answer? before)
    {
        input = i;
        quick = false;
        last = before ?? new();
        items.Clear();
        foreach (var item in i.Items) items[item.Window] = item;
        Sort();
        var nothing = new Answer();
        // a special order stays until the plain one works with room to spare
        if (last.First.Count > 0)
        {
            if (i.Fresh && Try(Array.Empty<object>(), nothing)) return now;
            if (Try(last.First, last)) return now;
        }
        if (last.First.Count == 0 && Try(Array.Empty<object>(), last)) return now;
        if (Try(Array.Empty<object>(), nothing)) return now;
        var best = now;
        // from here on only a full answer counts, so stop at the first one without room
        quick = true;
        // whoever found no room goes first, the others fold in around it
        var first = new List<object>();
        for (var n = 0; n < i.Items.Count; n++)
        {
            object? stuck = null;
            foreach (var (w, s) in now.Stays) if (s.Why == Why.NoRoom && !first.Contains(w)) { stuck = w; break; }
            if (stuck == null) break;
            first.Insert(0, stuck);
            if (Try(first, nothing)) return now;
        }
        // packed: largest first, then tallest, then widest, from the top left
        for (var k = 0; k < 3; k++)
        {
            first = new List<object>();
            foreach (var item in order) first.Add(item.Window);
            first.Sort((a, b) => Measure(b, k).CompareTo(Measure(a, k)));
            if (Try(first, nothing, pack: true)) return now;
        }
        now = best;
        // it can't work, so don't jump between bad answers either
        if (last.NoRoom > 0 && last.NoRoom <= best.NoRoom && StillGood()) now = last;
        return now;
    }

    private float Measure(object w, int by) => by switch { 0 => items[w].Size.X * items[w].Size.Y, 1 => items[w].Size.Y, _ => items[w].Size.X };

    /// <summary>same windows and sizes as last time, and all still on the screen</summary>
    private bool StillGood()
    {
        if (last.At.Count != items.Count) return false;
        foreach (var (w, item) in items)
            if (!last.Stays.ContainsKey(w) || !last.At.TryGetValue(w, out var b) || b.Size != item.Size || !b.Within(input.Screen)) return false;
        return true;
    }

    /// <summary>parents first, and the columns from the inside out. the ones on their own before all that</summary>
    private void Sort()
    {
        order.Clear();
        var keys = new Dictionary<object, int>();
        for (var n = 0; n < input.Items.Count; n++)
        {
            var (columns, depth) = (0, 0);
            var at = input.Items[n];
            for (var i = 0; i < 32 && at.Dock is { } d; i++)
            {
                if (d.Side != Side.Below) columns++;
                depth++;
                if (!items.TryGetValue(d.Parent, out at)) break;
            }
            keys[input.Items[n].Window] = columns * 100000 + depth * 1000 + (input.Items[n].Dock is { Side: not Side.Below } ? 500 : 0) + n;
            order.Add(input.Items[n]);
        }
        order.Sort((a, b) => keys[a.Window].CompareTo(keys[b.Window]));
        now = new Answer();
        flipped.Clear();
        left.Clear();
        wished.Clear();
        foreach (var item in order) wished[item.Window] = now.At[item.Window] = Home(item, out _) ?? new Box(item.Home, item.Size);
    }

    private bool Try(IReadOnlyList<object> first, Answer memory, bool pack = false)
    {
        now = new Answer();
        now.First.AddRange(first);
        placed.Clear();
        left.Clear();
        flipped.Clear();
        later.Clear();
        foreach (var h in input.Hosts) placed.Add(h);
        if (input.Tabs is { } t) placed.Add((this, t));
        // one you dropped in the open stays, also under the others. only just inside the screen
        foreach (var item in order)
            if (item.Dock == null) Put(item, Inside(new Box(item.Home, item.Size)), new Stay(Why.Home, null, default), Side.Right);
        foreach (var w in first)
            if (!now.At.ContainsKey(w) && items.TryGetValue(w, out var item) && !Fold(item, memory, pack) && quick) return false;
        // all that can be where they belong, then the rest around them
        foreach (var item in order)
        {
            if (now.At.ContainsKey(item.Window)) continue;
            if (item.Dock is { } d && items.ContainsKey(d.Parent) && !now.At.ContainsKey(d.Parent)) { later.Add(item); continue; }
            if (Home(item, out var side) is { } home && !Held(item, memory) && Free(home)) Put(item, home, new Stay(Why.Home, null, default), side);
            else later.Add(item);
        }
        foreach (var item in later) if (!Fold(item, memory, false) && quick) return false;
        return now.NoRoom == 0;
    }

    /// <summary>it moved away and things are still moving, so not home yet</summary>
    private bool Held(Item item, Answer memory) => !input.Fresh && memory.Stays.TryGetValue(item.Window, out var s) && s.Why is not (Why.Home or Why.NoRoom);

    private bool Free(Box b)
    {
        if (!b.Within(input.Screen)) return false;
        foreach (var (_, o) in placed)
            if (b.Overlaps(o, Touch)) return false;
        return true;
    }

    /// <summary>too big for the screen: its top left corner wins</summary>
    private Box Inside(Box b)
    {
        var s = input.Screen;
        return b with { At = new(MathF.Max(s.X, MathF.Min(b.X, s.Right - b.Size.X)), MathF.Max(s.Y, MathF.Min(b.Y, s.Bottom - b.Size.Y))) };
    }

    private void Put(Item item, Box box, Stay stay, Side side)
    {
        now.At[item.Window] = box;
        now.Stays[item.Window] = stay;
        placed.Add((item.Window, box));
        if (side == Side.Left) left.Add(item.Window);
    }

    private static float Along(int align, float start, float length, float own) => MathF.Round(own >= length ? start : align switch
    {
        1 => start + (length - own) / 2,
        2 => start + length - own,
        _ => start,
    });

    private static Vector2 SpotOf(Side side, int align, Box p, Vector2 own) => side switch
    {
        Side.Right => new(MathF.Round(p.Right), Along(align, p.Y, p.Size.Y, own.Y)),
        Side.Left => new(MathF.Round(p.X - own.X), Along(align, p.Y, p.Size.Y, own.Y)),
        _ => new(Along(align, p.X, p.Size.X, own.X), MathF.Round(p.Bottom)),
    };

    /// <summary>the main window and the dps settings count as one: the outer one on that side</summary>
    private Box? Parent(object parent, Side side)
    {
        if (parent == this) return input.Tabs;
        if (now.At.TryGetValue(parent, out var box)) return box;
        if (items.ContainsKey(parent) || input.Hosts.Count == 0) return null;
        var found = -1;
        for (var i = 0; i < input.Hosts.Count; i++) if (input.Hosts[i].Window == parent) found = i;
        if (found < 0) found = 0;
        var at = input.Hosts[found].Box;
        if (side != Side.Below)
            foreach (var (_, h) in input.Hosts)
                if (side == Side.Right ? MathF.Abs(h.X - at.Right) < 8 : MathF.Abs(h.Right - at.X) < 8) return h;
        return at;
    }

    private Box? At(Dock d, Vector2 size)
    {
        if (Parent(d.Parent, d.Side) is not { } p) return null;
        var box = new Box(SpotOf(d.Side, d.Align, p, size), size);
        // next to the dps settings it stays below their tabs
        if (input.Tabs is { } t && !items.ContainsKey(d.Parent) && box.Overlaps(t)) box = box with { At = new(box.X, MathF.Round(t.Bottom)) };
        return box;
    }

    private Box? Home(Item item, out Side side)
    {
        side = Side.Right;
        if (item.Dock is not { } d) return new Box(item.Home, item.Size);
        // a pile that went to the left goes on to the left
        var dock = d.Side == Side.Right && flipped.Contains(d.Parent) ? d with { Side = Side.Left } : d;
        side = dock.Side == Side.Below ? left.Contains(d.Parent) ? Side.Left : Side.Right : dock.Side;
        if (flipped.Contains(d.Parent)) flipped.Add(item.Window);
        return At(dock, item.Size);
    }

    /// <summary>its place is taken or off the screen: the nearest one that's free</summary>
    private bool Fold(Item item, Answer memory, bool pack)
    {
        var size = item.Size;
        var found = Home(item, out var side);
        var home = found ?? wished[item.Window];
        if (!pack)
        {
            var held = Held(item, memory);
            if (!held && found != null && Free(home)) { Put(item, home, new Stay(Why.Home, null, default), side); return true; }
            // where it went last time, while that works
            if (memory.Stays.TryGetValue(item.Window, out var stay) && stay.Why is not (Why.Home or Why.NoRoom)
                && Again(stay) is { } same && Free(same)) { Put(item, same, stay, SideOf(stay, side)); return true; }
            if (held && found != null && Free(home)) { Put(item, home, new Stay(Why.Home, null, default), side); return true; }
            // left of the main window only once nothing is free on the right, unless it was put on the left
            foreach (var why in side == Side.Left ? new[] { Why.Slid, Why.Stepped, Why.Mirrored, Why.Moved } : new[] { Why.Slid, Why.Stepped, Why.Moved, Why.Mirrored })
            {
                if (why == Why.Moved)
                {
                    if (side != Side.Left && Next(home, size, rightOnly: true) is { } near)
                    {
                        Put(item, near.Box, new Stay(Why.Moved, near.Dock, default), Side.Right);
                        return true;
                    }
                    continue;
                }
                if (found != null && Again(new Stay(why, null, default)) is { } b && Free(b))
                {
                    if (why == Why.Mirrored) flipped.Add(item.Window);
                    Put(item, b, new Stay(why, why == Why.Stepped ? new Dock(stepped!, side, 0) : null, default), why == Why.Mirrored ? Other(side) : side);
                    return true;
                }
            }
            if (item.Dock != null && Next(home, size) is { } next)
            {
                if (next.Dock.Side == Side.Left || left.Contains(next.Dock.Parent)) flipped.Add(item.Window);
                Put(item, next.Box, new Stay(Why.Moved, next.Dock, default), flipped.Contains(item.Window) ? Side.Left : Side.Right);
                return true;
            }
        }
        var spot = Corner(home, size, pack, out var free);
        if (!free) now.NoRoom++;
        Put(item, spot, new Stay(free ? Why.Spot : Why.NoRoom, null, spot.At), Side.Right);
        return free;

        Box? Again(Stay s) => s.Why switch
        {
            Why.Slid => Slide(item, home),
            // past the same one as before, also once it's no longer in the way
            Why.Stepped when s.Dock is { } d => Parent(d.Parent, d.Side) is { } p ? home with { At = new(SpotOf(d.Side, 0, p, size).X, home.Y) } : null,
            Why.Stepped => Step(home, side),
            Why.Mirrored => item.Dock is { Side: not Side.Below } d && Parent(d.Parent, Other(side)) != null ? At(new Dock(d.Parent, Other(side), d.Align), size) : null,
            Why.Moved => At(s.Dock!, size),
            _ => new Box(s.At, size),
        };
        Side SideOf(Stay s, Side was)
        {
            var now = s.Why switch
            {
                Why.Mirrored => Other(was),
                Why.Moved => s.Dock!.Side == Side.Left || left.Contains(s.Dock.Parent) ? Side.Left : Side.Right,
                _ => was,
            };
            if (now == Side.Left && now != was || s.Why == Why.Mirrored) flipped.Add(item.Window);
            return now;
        }
    }

    private static Side Other(Side s) => s == Side.Left ? Side.Right : Side.Left;

    /// <summary>along the edge it hangs from, as long as it still touches it. one on its own goes just onto the screen</summary>
    private Box? Slide(Item item, Box home)
    {
        var (s, at) = (input.Screen, home.At);
        var x = MathF.Max(s.X, MathF.Min(at.X, s.Right - home.Size.X));
        var y = MathF.Max(s.Y, MathF.Min(at.Y, s.Bottom - home.Size.Y));
        if (item.Dock is not { } d) return new Box(new(x, y), home.Size);
        if (Parent(d.Parent, d.Side) is not { } p) return null;
        if (d.Side == Side.Below) return x + home.Size.X > p.X && x < p.Right ? new Box(new(x, at.Y), home.Size) : null;
        return y + home.Size.Y > p.Y && y < p.Bottom ? new Box(new(at.X, y), home.Size) : null;
    }

    /// <summary>away from its parent until it covers nothing</summary>
    private Box? Step(Box b, Side side)
    {
        for (var i = 0; i < 32; i++)
        {
            float? to = null;
            foreach (var (w, o) in placed)
                if (b.Overlaps(o, Touch) && (to == null || (side == Side.Left ? o.X < to : o.Right > to)))
                    (to, stepped) = (side == Side.Left ? o.X : o.Right, w);
            if (to is not { } x) return i > 0 ? b : null;
            b = b with { At = new(MathF.Round(side == Side.Left ? x - b.Size.X : x), b.Y) };
        }
        return null;
    }

    /// <summary>the next column: beside or under another one, the nearest column first and in there the highest</summary>
    private (Dock Dock, Box Box)? Next(Box home, Vector2 size, bool rightOnly = false)
    {
        (Dock, Box)? best = null;
        var (column, high) = (float.MaxValue, float.MaxValue);
        for (var i = 0; i < placed.Count; i++)
        {
            if (placed[i].Window == this) continue;
            for (var side = Side.Right; side <= Side.Below; side++)
            {
                var dock = new Dock(placed[i].Window, side, 0);
                if (At(dock, size) is not { } b) continue;
                if (rightOnly && input.Hosts.Count > 0 && b.X < input.Hosts[0].Box.X) continue;
                // the left side is the second choice at the same distance
                var far = MathF.Abs(b.X - home.X) + (b.X < home.X ? 1 : 0);
                if (far > column || (far == column && b.Y >= high) || !Free(b)) continue;
                best = (dock, b);
                (column, high) = (far, b.Y);
            }
        }
        return best;
    }

    /// <summary>
    /// any free place can be moved left and up until it touches something, so trying every pair of edges finds one
    /// if there is one. without any: where it covers the least, and title bars count most
    /// </summary>
    private Box Corner(Box home, Vector2 size, bool pack, out bool free)
    {
        var s = input.Screen;
        var bar = 24 * input.Scale;
        Span<float> xs = stackalloc float[placed.Count * 3 + 3], ys = stackalloc float[placed.Count * 3 + 3];
        var n = 0;
        void Keep(Span<float> xs, Span<float> ys, float x, float y)
        {
            xs[n] = MathF.Round(MathF.Max(s.X, MathF.Min(x, s.Right - size.X)));
            ys[n++] = MathF.Round(MathF.Max(s.Y, MathF.Min(y, s.Bottom - size.Y)));
        }
        Keep(xs, ys, home.X, home.Y);
        Keep(xs, ys, s.X, s.Y);
        Keep(xs, ys, s.Right, s.Bottom);
        foreach (var (_, o) in placed)
        {
            Keep(xs, ys, o.Right, o.Bottom);
            Keep(xs, ys, o.X - size.X, o.Y - size.Y);
            Keep(xs, ys, o.X + bar, o.Y + bar);
        }
        var (best, bad) = (new Box(new(xs[0], ys[0]), size), new Box(new(xs[0], ys[0]), size));
        var (near, worst) = (float.MaxValue, float.MaxValue);
        foreach (var x in xs)
            foreach (var y in ys)
            {
                var b = new Box(new(x, y), size);
                var far = pack ? x + y * 4096 : Vector2.Distance(b.At, home.At);
                if (far < near && Free(b)) (best, near) = (b, far);
            }
        free = near < float.MaxValue;
        if (free || quick) return best;
        foreach (var x in xs)
            foreach (var y in ys)
            {
                var b = new Box(new(x, y), size);
                var cover = Vector2.Distance(b.At, home.At) * 0.01f;
                foreach (var (_, o) in placed)
                    cover += Cover(b, o) + 8 * (Cover(b, o with { Size = new(o.Size.X, bar) }) + Cover(b with { Size = new(size.X, bar) }, o));
                if (cover < worst) (bad, worst) = (b, cover);
            }
        return bad;
    }

    private static float Cover(Box a, Box b) =>
        MathF.Max(0, MathF.Min(a.Right, b.Right) - MathF.Max(a.X, b.X)) * MathF.Max(0, MathF.Min(a.Bottom, b.Bottom) - MathF.Max(a.Y, b.Y));
}
