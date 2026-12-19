using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface;

namespace SlappyHook.Ui;

/// <summary>rows of buttons, and sizes that glide</summary>
public static class Layout
{
    /// <summary>for the self test, everything jumps to its end</summary>
    public static bool Still { get; set; }

    public static List<T[]> Spread<T>(IReadOnlyList<T> all, int most)
    {
        var rows = new List<T[]>();
        var count = (all.Count + most - 1) / most;
        var from = 0;
        for (var r = 0; r < count; r++)
        {
            var n = (all.Count - from + count - r - 1) / (count - r);
            var row = new T[n];
            for (var i = 0; i < n; i++) row[i] = all[from + i];
            rows.Add(row);
            from += n;
        }
        return rows;
    }
}

/// <summary>moves to its new value in 0.2 s. turned around halfway it goes back from there</summary>
public struct Glide
{
    private const float Seconds = 0.2f;
    private float from, to, t;
    private bool known;

    public float At { get; private set; }
    public readonly bool Moving => known && t < 1;

    /// <summary>snap skips the movement, for when the window just opened</summary>
    public float Step(float target, bool snap = false)
    {
        if (!known || snap || Layout.Still)
        {
            known = true;
            t = 1;
            return At = from = to = target;
        }
        if (MathF.Abs(target - to) > 0.5f)
        {
            from = At;
            to = target;
            t = 0;
        }
        if (t >= 1) return At = to = target;
        // a slow frame moves it a quarter at most
        t = MathF.Min(1, t + MathF.Min(ImGui.GetIO().DeltaTime, 0.05f) / Seconds);
        return At = t >= 1 ? to : from + (to - from) * t * t * (3 - 2 * t);
    }
}
