#if SELFTEST
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyHook.Ui;
using SlappyHook.Windows;

namespace SlappyHook;

public sealed partial class Plugin
{
    // a step is over once every window has held still for StackStill frames. StackFrames is the longest wait
    private const int StackFrames = 170, StackStill = 8;
    private int stackStep, stackAtFrame, stackStill;
    private Vector2 stackSum;
    private int stackFrame = -60, stackFaults;
    private bool stackMain;
    private Vector2 stackMainAt;
    private List<SmallWindow> stackWere = new();
    private readonly Dictionary<SmallWindow, Vector2> stackAt = new();

    /// <summary>
    /// opens every small window one after the other, in two orders, and lets two of them grow: each has to come
    /// to rest, on the screen, over none of the others
    /// </summary>
    private bool StackCheck()
    {
        var all = new SmallWindow[] { holdWindow, carryWindow, kissWindow, hugWindow, leashWindow, fightWindow, phoneWindow, dangleWindow, balloonWindow };
        var leashSecond = new SmallWindow[] { holdWindow, leashWindow, carryWindow, kissWindow, hugWindow, fightWindow, phoneWindow, dangleWindow, balloonWindow };
        void Shut() { foreach (var w in all) { w.ShowPart(null); w.IsOpen = false; } }
        var steps = new List<(string What, Action Do)>();
        steps.AddRange(all.Select(w => ("", (Action)(() => ToggleSmall(w)))));
        steps[^1] = ("all open", steps[^1].Do);
        steps.Add(("Dangle's parts open", () => dangleWindow.ShowPart(Words.PartsName)));
        steps.Add(("and closed", () => dangleWindow.ShowPart(null)));
        steps.Add(("Carry closed", () => carryWindow.IsOpen = false));
        steps.Add(("", Shut));
        steps.AddRange(leashSecond.Select(w => ("", (Action)(() => ToggleSmall(w)))));
        steps[^1] = ("all open, Leash second", steps[^1].Do);
        steps.Add(("", Shut));
        var column = new SmallWindow[] { holdWindow, carryWindow, kissWindow, hugWindow };
        steps.AddRange(column.Append(leashWindow).Select(w => ("", (Action)(() => ToggleSmall(w)))));
        steps.Add(("", () =>
        {
            void Aim(SmallWindow held, SmallWindow at, float y, int align, string what)
            {
                var aim = places.Aim(held, new Vector2(at.LastPos.X + at.LastSize.X + 6, y));
                var right = aim == $"Right {align} of {at.WindowName.Split('#')[0]}";
                if (!right) stackFaults++;
                Log.Information($"SelfTest stack {(right ? "OK" : "FAILED")}: {held.WindowName.Split('#')[0]} {what} {at.WindowName.Split('#')[0]}: {aim}");
            }
            // leash is taller than all of them, so it only lines up with their top, also when held higher
            foreach (var w in column)
            {
                Aim(leashWindow, w, w.LastPos.Y + 5, 0, "dragged to the top of");
                Aim(leashWindow, w, w.LastPos.Y - 40, 0, "dragged above the top of");
            }
            // fight is shorter than carry, so it has all three
            for (var align = 0; align < 3; align++)
                Aim(fightWindow, carryWindow, carryWindow.LastPos.Y + (carryWindow.LastSize.Y - fightWindow.LastSize.Y) * align / 2 + 3, align, $"dragged to spot {align} of");
        }));
        steps.Add(("", Shut));
        steps.AddRange(all.Select(w => ("", (Action)(() => ToggleSmall(w)))));
        steps.Add(("Phone dropped beside Hold hands", () => places.DropAt(phoneWindow, new Vector2(holdWindow.LastPos.X + holdWindow.LastSize.X + 5, holdWindow.LastPos.Y + 5))));
        steps.Add(("Balloon dropped under Hold hands", () => places.DropAt(balloonWindow, new Vector2(holdWindow.LastPos.X + 4, holdWindow.LastPos.Y + holdWindow.LastSize.Y + 6))));
        var view = ImGui.GetMainViewport();
        foreach (var (name, x, y) in new[] { ("bottom right", 1, 1), ("top right", 1, 0), ("bottom left", 0, 1), ("top left", 0, 0) })
        {
            steps.Add(("main window " + name, () => ImGui.SetWindowPos(mainWindow.WindowName, view.Pos + (view.Size - mainWindow.WindowSize) * new Vector2(x, y))));
            steps.Add(("main window " + name + ", Dangle's parts open", () => dangleWindow.ShowPart(Words.PartsName)));
            steps.Add(("", () => dangleWindow.ShowPart(null)));
        }
        steps.Add(("main window back", () => ImGui.SetWindowPos(mainWindow.WindowName, stackMainAt)));
        if (stackStep >= steps.Count) return true;
        stackFrame++;
        if (stackFrame < 0) return false;
        if (stackFrame == 0)
        {
            stackMain = mainWindow.IsOpen;
            mainWindow.IsOpen = true;
            stackWere = all.Where(w => w.IsOpen).ToList();
            Shut();
            return false;
        }
        // it has to be drawn once first
        if (stackFrame == 10) stackMainAt = mainWindow.WindowPos;
        var n = stackStep;
        if (++stackAtFrame == 2) steps[n].Do();
        var sum = all.Where(w => w.IsOpen).Aggregate(Vector2.Zero, (s, w) => s + w.LastPos + w.LastSize * 3);
        stackStill = Vector2.Distance(sum, stackSum) < 1 ? stackStill + 1 : 0;
        stackSum = sum;
        // stackFrame 10 has to have happened before the last step puts the main window back
        var rested = stackFrame > 10 && stackAtFrame > StackStill + 2 && stackStill >= StackStill;
        if (!rested && stackAtFrame < StackFrames)
        {
            foreach (var w in all) stackAt[w] = w.LastPos;
            return false;
        }
        (stackStep, stackAtFrame, stackStill) = (n + 1, 0, 0);
        var screen = ImGui.GetMainViewport();
        var open = all.Where(w => w.IsOpen).ToList();
        foreach (var w in open)
        {
            var (a, b) = (w.LastPos, w.LastPos + w.LastSize);
            var faults = new List<string>();
            if (Vector2.Distance(a, stackAt[w]) >= 1) faults.Add("DRIFTS");
            if (a.X < screen.Pos.X || a.Y < screen.Pos.Y || b.X > screen.Pos.X + screen.Size.X || b.Y > screen.Pos.Y + screen.Size.Y) faults.Add("OFF SCREEN");
            foreach (var o in open)
                if (o != w && a.X < o.LastPos.X + o.LastSize.X - 2 && o.LastPos.X < b.X - 2 && a.Y < o.LastPos.Y + o.LastSize.Y - 2 && o.LastPos.Y < b.Y - 2)
                    faults.Add("OVER " + o.WindowName.Split('#')[0]);
            stackFaults += faults.Count;
            if (faults.Count > 0 || steps[n].What.Length > 0)
                Log.Information($"SelfTest stack {(faults.Count > 0 ? "FAILED " + string.Join(", ", faults) : "OK")}: {steps[n].What}: {w.WindowName.Split('#')[0]} at {a.X:0},{a.Y:0} size {w.LastSize.X:0}x{w.LastSize.Y:0}, {open.Count} open");
        }
        if (n < steps.Count - 1) return false;
        Log.Information($"SelfTest stack: {steps.Count} steps, {stackFaults} faults, screen {screen.Size.X:0}x{screen.Size.Y:0}, main window at {mainWindow.WindowPos.X:0},{mainWindow.WindowPos.Y:0} size {mainWindow.WindowSize.X:0}x{mainWindow.WindowSize.Y:0}");
        Shut();
        foreach (var w in stackWere) w.IsOpen = true;
        mainWindow.IsOpen = stackMain;
        return true;
    }
}
#endif
