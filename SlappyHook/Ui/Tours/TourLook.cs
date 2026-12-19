using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace SlappyHook.Ui;

/// <summary>
/// how every tutorial looks: a box next to the windows, the part it's about lit up, and slappy's windows
/// dimmed. nothing is blocked, and the game never dims
/// </summary>
public static class TourLook
{
    private static float S => Gui.S;

    /// <summary>the windows that dim and that the box goes next to</summary>
    public static Func<IEnumerable<(Vector2 Min, Vector2 Max)>>? Group { get; set; }

    private const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings |
                                           ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.NoFocusOnAppearing |
                                           ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNav;

    /// <summary>left if there's room, else right, else wherever there's most. level with what it's about</summary>
    public static Vector2 Beside(Vector2 box, (Vector2 Min, Vector2 Max)? target)
    {
        var vp = ImGui.GetMainViewport();
        var rects = Group?.Invoke().ToList() ?? new();
        if (rects.Count == 0) return vp.Pos + (vp.Size - box) / 2;
        var lo = rects.Min(r => r.Min.X);
        var hi = rects.Max(r => r.Max.X);
        var top = rects.Min(r => r.Min.Y);
        var gap = 12 * S;
        var left = lo - gap - box.X;
        var right = hi + gap;
        var x = left >= vp.Pos.X ? left
            : right + box.X <= vp.Pos.X + vp.Size.X ? right
            : lo - vp.Pos.X >= vp.Pos.X + vp.Size.X - hi ? vp.Pos.X : vp.Pos.X + vp.Size.X - box.X;
        var y = target is { } t && box.Y > 0 ? (t.Min.Y + t.Max.Y) / 2 - box.Y / 2 : top;
        return OnScreen(new Vector2(x, y), box);
    }

    /// <summary>next to the part it's about. covering other parts is fine, covering a lit one isn't</summary>
    public static Vector2 Near(Vector2 box, (Vector2 Min, Vector2 Max)? target, (Vector2 Min, Vector2 Max)? also)
    {
        if (target is not { } t || box.Y <= 0) return Beside(box, target);
        var vp = ImGui.GetMainViewport();
        var gap = 14 * S;
        var mid = (t.Min + t.Max) / 2;
        var spots = new[]
        {
            new Vector2(mid.X - box.X / 2, t.Max.Y + gap),
            new Vector2(t.Max.X + gap, mid.Y - box.Y / 2),
            new Vector2(t.Min.X - gap - box.X, mid.Y - box.Y / 2),
            new Vector2(mid.X - box.X / 2, t.Min.Y - gap - box.Y),
        };
        var rects = Group?.Invoke().ToList() ?? new();
        var lit = new List<(Vector2 Min, Vector2 Max)> { (t.Min - new Vector2(4 * S), t.Max + new Vector2(4 * S)) };
        if (also is { } a) lit.Add((a.Min - new Vector2(4 * S), a.Max + new Vector2(4 * S)));
        Vector2? best = null;
        var least = float.MaxValue;
        foreach (var raw in spots)
        {
            // moved along the edge to stay on screen, unless that covers a lit part
            var at = OnScreen(raw, box);
            if (lit.Any(l => Overlap((at, at + box), l) > 0)) continue;
            var covered = rects.Sum(r => Overlap((at, at + box), r));
            if (covered < least - 1) { least = covered; best = at; }
        }
        return best ?? Beside(box, target);
    }

    private static float Overlap((Vector2 Min, Vector2 Max) a, (Vector2 Min, Vector2 Max) b) =>
        MathF.Max(0, MathF.Min(a.Max.X, b.Max.X) - MathF.Max(a.Min.X, b.Min.X)) * MathF.Max(0, MathF.Min(a.Max.Y, b.Max.Y) - MathF.Max(a.Min.Y, b.Min.Y));

    private static readonly Dictionary<string, (Vector2 At, int Frame)> shownAt = new();

    /// <summary>glides to its next place</summary>
    public static Vector2 Glide(string id, Vector2 want)
    {
        var frame = ImGui.GetFrameCount();
        var known = shownAt.TryGetValue(id, out var was) && was.Frame >= frame - 1;
        var k = 1 - MathF.Exp(-ImGui.GetIO().DeltaTime * 12);
        var at = !known || Vector2.Distance(was.At, want) < 0.5f ? want : Vector2.Lerp(was.At, want, k);
        shownAt[id] = (at, frame);
        return at;
    }

    /// <summary>a third of the way down its window</summary>
    public static Vector2 Over(Vector2 pos, Vector2 size, Vector2 box)
    {
        var title = ImGui.GetFrameHeight() + 8 * S;
        var y = pos.Y + MathF.Max(title, (size.Y - box.Y) / 3);
        return OnScreen(new Vector2(pos.X + MathF.Max(0, (size.X - box.X) / 2), y), box);
    }

    private static Vector2 OnScreen(Vector2 at, Vector2 box)
    {
        var vp = ImGui.GetMainViewport();
        return Vector2.Clamp(at, vp.Pos, Vector2.Max(vp.Pos, vp.Pos + vp.Size - box));
    }

    private static (int Colours, int Vars) pushed;
    private static Vector2 boxMin, boxMax;
    private static float progress;

    /// <summary>always pair with <see cref="End"/></summary>
    public static bool Begin(string id, Vector2 pos, float width, float? done)
    {
        ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(width, 0), ImGuiCond.Always);
        pushed = Theme.Current.PushWindow("Tutorial");
        var t = Theme.Current;
        t.PushGuideBox();
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, MathF.Max(1, MathF.Round(S)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 8 * S);
        var open = ImGui.Begin(id, Flags);
        // in front without taking the keyboard, so chat keeps working
        if (!ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel))
            ImGuiP.BringWindowToDisplayFront(ImGuiP.GetCurrentWindow());
        boxMin = ImGui.GetWindowPos();
        boxMax = boxMin + ImGui.GetWindowSize();
        progress = done ?? -1;
        return open;
    }

    public static void End()
    {
        ImGui.End();
        ImGui.PopStyleVar(2);
        Theme.PopGuideBox();
        Theme.PopWindowStyle(pushed);
        Shadow(boxMin, boxMax);
    }

    /// <summary>behind the windows, over the game</summary>
    private static void Shadow(Vector2 min, Vector2 max)
    {
        var draw = ImGui.GetBackgroundDrawList();
        var drop = new Vector2(0, 4 * S);
        const int layers = 6;
        for (var i = layers; i >= 1; i--)
        {
            var grow = new Vector2(i * 1.5f * S);
            var alpha = 0.075f * (1 - (i - 1) / (float)layers);
            draw.AddRectFilled(min - grow + drop, max + grow + drop, Theme.U32(Theme.GuideShadow with { W = alpha }), 8 * S + grow.X);
        }
    }

    /// <summary>true when the x was clicked</summary>
    public static bool Header(string title, float width, bool closable)
    {
        var y = ImGui.GetCursorPosY();
        var x0 = ImGui.GetCursorPosX();
        Gui.Heading(title.ToUpperInvariant(), Theme.Guide);
        Fit.Check(title.ToUpperInvariant(), width - (closable ? ImGui.GetFrameHeight() + Gui.Gap : 0));
        if (!closable) return false;
        var after = ImGui.GetCursorPos();
        ImGui.SetCursorPos(new Vector2(x0 + width - ImGui.GetFrameHeight(), y));
        var close = Gui.Icon("##tourclose", FontAwesomeIcon.Times, Words.EndTourTip);
        ImGui.SetCursorPos(after);
        return close;
    }

    /// <summary>the count, back and next</summary>
    public static void Footer(float width, string count, bool canBack, string next, out bool back, out bool go)
    {
        ImGui.Dummy(new Vector2(1, 4 * S));
        var y = ImGui.GetCursorPosY();
        var x0 = ImGui.GetCursorPosX();
        ImGui.AlignTextToFramePadding();
        Gui.TxtDim(count);
        var wb = Gui.ButtonWidth(null, Words.Back);
        var wn = Gui.ButtonWidth(null, next);
        ImGui.SetCursorPos(new Vector2(x0 + width - wb - wn - Gui.Gap, y));
        back = Gui.Button("##tourback", null, Words.Back, new Vector2(wb, Gui.H), enabled: canBack) && canBack;
        ImGui.SameLine(0, Gui.Gap);
        go = Gui.Button("##tournext", null, next, new Vector2(wn, Gui.H), lit: true, accent: Theme.Guide);
    }

    /// <summary>the least it needs</summary>
    public static float FooterNeed(string count, string next) =>
        Fit.Width(count) + Gui.Gap * 2 + Gui.ButtonWidth(null, Words.Back) + Gui.Gap + Gui.ButtonWidth(null, next);

    /// <summary>a steady ring plus a glow, so it's clear without colour too</summary>
    public static void Light(Vector2 min, Vector2 max, double since)
    {
        var draw = ImGui.GetForegroundDrawList();
        Gui.Smooth(draw);
        var colour = Theme.Guide.Colour;
        var age = (float)(ImGui.GetTime() - since);
        var breath = (MathF.Sin(age * MathF.Tau / 1.3f - MathF.PI / 2) + 1) / 2;   // 0 to 1, from 0
        var round = MathF.Max(ImGui.GetStyle().FrameRounding, 4 * S);
        const int rings = 8;
        var reach = (6 + 7 * breath) * S;
        for (var i = rings; i >= 1; i--)
        {
            var t = i / (float)rings;
            var grow = new Vector2(t * reach);
            var alpha = (0.16f + 0.26f * breath) * (1 - t) * (1 - t) * 2.2f;
            draw.AddRect(min - grow, max + grow, Theme.U32(colour with { W = MathF.Min(1, alpha) }), round + t * reach, ImDrawFlags.None, reach / rings + 1);
        }
        draw.AddRectFilled(min, max, Theme.U32(colour with { W = 0.06f + 0.12f * breath }), round);
        var thick = Gui.Stroke(2 * S);
        draw.AddRect(Gui.Snap(min - new Vector2(2 * S), thick), Gui.Snap(max + new Vector2(2 * S), thick),
            Theme.U32(colour with { W = 0.75f + 0.25f * breath }), round + 2 * S, ImDrawFlags.None, thick);
    }

    /// <summary>around the lit parts. clicks still go through</summary>
    public static void Dim(IEnumerable<(Vector2 Min, Vector2 Max)> holes)
    {
        var rects = Group?.Invoke().ToList();
        if (rects is not { Count: > 0 }) return;
        var pad = new Vector2(6 * S);
        var cut = holes.Select(h => (h.Min - pad, h.Max + pad)).ToList();
        // its own layer, under the box
        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(vp.Pos, ImGuiCond.Always);
        ImGui.SetNextWindowSize(vp.Size, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var open = ImGui.Begin("##slappyhooktourdim", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoBackground |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNav);
        ImGui.PopStyleVar(2);
        if (open)
        {
            if (!ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel))
                ImGuiP.BringWindowToDisplayFront(ImGuiP.GetCurrentWindow());
            var draw = ImGui.GetWindowDrawList();
            draw.PushClipRect(vp.Pos, vp.Pos + vp.Size);
            var colour = Theme.U32(Theme.GuideDim);
            foreach (var r in rects)
                foreach (var piece in Subtract(r, cut))
                    draw.AddRectFilled(piece.Min, piece.Max, colour);
            draw.PopClipRect();
        }
        ImGui.End();
    }

    /// <summary>
    /// for a question that has to be answered. only its window dims and takes the clicks, imgui's modal
    /// whitened the whole screen
    /// </summary>
    public static void Cover(string id, Vector2 min, Vector2 max)
    {
        ImGui.SetNextWindowPos(min, ImGuiCond.Always);
        ImGui.SetNextWindowSize(max - min, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        if (ImGui.Begin(id, ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoSavedSettings |
                            ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoFocusOnAppearing))
        {
            ImGuiP.BringWindowToDisplayFront(ImGuiP.GetCurrentWindow());
            var round = ImGui.GetStyle().WindowRounding;
            ImGui.GetWindowDrawList().AddRectFilled(min, max, Theme.U32(Theme.GuideDim), round);
            ImGui.InvisibleButton("##cover", max - min);   // clicks stop here
        }
        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    /// <summary>a rectangle minus the holes</summary>
    private static List<(Vector2 Min, Vector2 Max)> Subtract((Vector2 Min, Vector2 Max) rect, List<(Vector2 Min, Vector2 Max)> holes)
    {
        var pieces = new List<(Vector2 Min, Vector2 Max)> { rect };
        foreach (var h in holes)
        {
            var next = new List<(Vector2 Min, Vector2 Max)>();
            foreach (var p in pieces)
            {
                if (h.Max.X <= p.Min.X || h.Min.X >= p.Max.X || h.Max.Y <= p.Min.Y || h.Min.Y >= p.Max.Y) { next.Add(p); continue; }
                var top = MathF.Max(p.Min.Y, h.Min.Y);
                var bottom = MathF.Min(p.Max.Y, h.Max.Y);
                if (h.Min.Y > p.Min.Y) next.Add((p.Min, new Vector2(p.Max.X, top)));
                if (h.Max.Y < p.Max.Y) next.Add((new Vector2(p.Min.X, bottom), p.Max));
                if (h.Min.X > p.Min.X) next.Add((new Vector2(p.Min.X, top), new Vector2(h.Min.X, bottom)));
                if (h.Max.X < p.Max.X) next.Add((new Vector2(h.Max.X, top), new Vector2(p.Max.X, bottom)));
            }
            pieces = next;
        }
        return pieces;
    }
}
