using System;
using Dalamud.Interface.Windowing;

namespace SlappyHook.Slappy;

/// <summary>
/// when one of slappy's windows opens, close it and open ours. slappy itself keeps running. <see
/// cref="Suspend"/> lets one through until it closes again
/// </summary>
public sealed class WindowCatcher
{
    private readonly SlappyBridge bridge;
    private readonly (string IdSuffix, Func<Window> Ours)[] rules;
    private string? suspended;
    private bool suspendedSeenOpen;
    private int suspendedFrames;

    public bool Enabled { get; set; }
    public int Caught { get; private set; }

    public WindowCatcher(SlappyBridge bridge, params (string IdSuffix, Func<Window> Ours)[] rules)
    {
        this.bridge = bridge;
        this.rules = rules;
    }

    public void Suspend(string idSuffix)
    {
        suspended = idSuffix;
        suspendedSeenOpen = false;
        suspendedFrames = 0;
    }

    public void Tick()
    {
        if (bridge.Instance == null) return;
        foreach (var (_, w) in bridge.Windows())
        {
            foreach (var (suffix, ours) in rules)
            {
                if (!w.WindowName.EndsWith(suffix, StringComparison.Ordinal)) continue;
                if (suspended == suffix)
                {
                    if (w.IsOpen) suspendedSeenOpen = true;
                    else if (suspendedSeenOpen || ++suspendedFrames > 120) suspended = null;   // closed again, or never opened
                    continue;
                }
                if (!Enabled || !w.IsOpen) continue;
                w.IsOpen = false;
                ours().IsOpen = true;
                Caught++;
            }
        }
    }
}
