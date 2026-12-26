using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Slappy;

// the tip on a measured body (MeasuredTipAsSet, 0.1.1885). a tip left alone follows the body's shape and the stored
// numbers aren't where it is, so reads give the real place and the first change writes all of it down, as slappy does
public sealed partial class ReflectionSlappy
{
    /// <summary>which vector, which axis, and is it the soft one's</summary>
    private static readonly Dictionary<string, (bool Drip, int Axis, bool? Soft)> TipFields = new()
    {
        ["DripTipAlong"] = (true, 0, null), ["DripTipUp"] = (true, 1, null), ["DripTipSide"] = (true, 2, null),
        ["CumTipAlong"] = (false, 0, false), ["CumTipUp"] = (false, 1, false), ["CumTipSide"] = (false, 2, false),
        ["CumTipAlongF"] = (false, 0, true), ["CumTipUpF"] = (false, 1, true), ["CumTipSideF"] = (false, 2, true),
    };

    private (int Frame, (Vector3 Tip, Vector3 Drip, Vector3 Cum)? Seen) tipSeen = (-1, null);

    private (Vector3 Tip, Vector3 Drip, Vector3 Cum)? MeasuredTip()
    {
        if (!Has("Plugin.MeasuredTipAsSet")) return null;
        var frame = Dalamud.Bindings.ImGui.ImGui.GetFrameCount();
        if (tipSeen.Frame == frame) return tipSeen.Seen;
        var all = Call("Plugin.MeasuredTipAsSet", HoleActor, SettingsObject(false));
        tipSeen = (frame, Field(all, "Tuple.Item1") is Vector3 tip && Field(all, "Tuple.Item2") is Vector3 drip && Field(all, "Tuple.Item3") is Vector3 cum
            ? (tip, drip, cum) : null);
        return tipSeen.Seen;
    }

    private float? TipShown(string path, bool main)
    {
        if (main || !TipFields.TryGetValue(path, out var f) || f.Soft is { } soft && soft != (PenisMode == 1) || MeasuredTip() is not { } now) return null;
        return Part(f.Drip ? now.Drip : now.Cum, f.Axis);
    }

    /// <summary>before one of them changes. a reset to slappy's own number leaves the tip following the body</summary>
    private void PinTip(string path, object value, bool main)
    {
        if (TipShown(path, main) == null || MeasuredTip() is not { } now) return;
        if (value is float to && DefaultSetting(path) is float usual && MathF.Abs(to - usual) < 1e-4f) return;
        tipSeen.Frame = -1;
        var f = PenisMode == 1 ? "F" : "";
        WriteTo("PenisTip" + f, now.Tip);
        WriteTo("PenisTipSet" + f, true);
        WriteTo("DripTipAlong", now.Drip.X); WriteTo("DripTipUp", now.Drip.Y); WriteTo("DripTipSide", now.Drip.Z);
        WriteTo("CumTipAlong" + f, now.Cum.X); WriteTo("CumTipUp" + f, now.Cum.Y); WriteTo("CumTipSide" + f, now.Cum.Z);
    }

    private void WriteTo(string field, object value)
    {
        if (ResolvePath(field) is { } at) at.Field.SetValue(SettingsObject(false), value);
    }
}
