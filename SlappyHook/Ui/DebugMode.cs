using System;
using Dalamud.Bindings.ImGui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

/// <summary>
/// with debug mode on, ctrl+alt+click opens a window with <see cref="Samples"/> and does nothing else.
/// closing it or opening it normally brings the real state back
/// </summary>
public static class DebugMode
{
    public static bool On { get; set; }

    public static bool Held => On && ImGui.GetIO().KeyCtrl && ImGui.GetIO().KeyAlt;

    /// <summary>greyed items too, they don't report clicks</summary>
    public static bool Clicked() =>
        Held && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) && ImGui.IsMouseClicked(ImGuiMouseButton.Left);

    /// <summary>says what ctrl+alt+click does while you hold it</summary>
    public static string? Tip(string? normal) => Held ? Words.DebugClickTip : normal;

    /// <summary>the line at the top of such a window, with a dropdown of the states. true when you picked another</summary>
    public static bool Line(float x, float room, string[] states, ref int pick)
    {
        ImGui.SetCursorPosX(x);
        RowText(Words.DebugSample, dim: true);
        Gui.Tip(Words.DebugSampleTip);
        if (states.Length < 2) return false;
        var w = Styles.ComboNeed(states);
        // too narrow, so the dropdown goes under it
        if (Fit.Width(Words.DebugSample) + Gap * 2 + w <= room) ImGui.SameLine(x + room - w);
        else
        {
            w = MathF.Min(w, room);
            ImGui.SetCursorPosX(x);
        }
        ImGui.SetNextItemWidth(w);
        pick = Math.Clamp(pick, 0, states.Length - 1);
        var changed = false;
        using (var combo = Gui.Combo("##debugstate", states[pick]))
        {
            if (combo)
                for (var i = 0; i < states.Length; i++)
                    if (ImGui.Selectable(states[i] + "##debug" + i, i == pick) && i != pick)
                    {
                        pick = i;
                        changed = true;
                    }
        }
        Gui.Tip(Words.DebugPickTip);
        return changed;
    }

    public static void Measure()
    {
        Fit.CheckWrapped(Words.DebugModeTip, 320 * S, 3);
        Fit.CheckWrapped(Words.DebugClickTip, 320 * S, 2);
        Fit.CheckWrapped(Words.DebugSampleTip, 320 * S, 3);
        Fit.CheckWrapped(Words.DebugPickTip, 320 * S, 1);
    }
}

public enum DebugTarget { Leash, Balloon, Carry, Hold, Dangle, Dps }
