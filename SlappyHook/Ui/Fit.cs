using System.Linq;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace SlappyHook.Ui;

/// <summary>
/// checks that text fits. only names may be cut, with the whole name on hover. during the self test every
/// check is logged
/// </summary>
public static class Fit
{
    public const string Ellipsis = "…";

    public static bool Measuring { get; set; }
    public static int Measured { get; private set; }
    public static int TooLong { get; private set; }
    private static readonly HashSet<string> Seen = new();

    public static void Reset()
    {
        Measured = 0;
        TooLong = 0;
        Seen.Clear();
    }

    public static float Width(string text) => ImGui.CalcTextSize(text).X;

    public static bool Check(string text, float room)
    {
        if (!Measuring || text.Length == 0) return true;
        var needs = Width(text);
        return Log(text, needs, room);
    }

    /// <summary>takes at most that many lines</summary>
    public static bool CheckWrapped(string text, float room, int lines)
    {
        if (!Measuring || text.Length == 0) return true;
        var count = 1;
        var line = "";
        foreach (var word in text.Split(' '))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (Width(next) <= room || line.Length == 0) line = next;
            else { count++; line = word; }
        }
        // one word that's too long is a problem too
        var widest = text.Split(' ').Max(Width);
        return Log($"{text} ({count} of {lines} lines)", count <= lines && widest <= room ? 0 : room + 1, room);
    }

    /// <summary>for things that aren't one text, like a row of buttons</summary>
    public static bool CheckWidth(string what, float needs, float room)
    {
        if (!Measuring) return true;
        return Log(what, needs, room);
    }

    private static bool Log(string text, float needs, float room)
    {
        var fits = needs <= room + 0.5f;
        if (!Seen.Add($"{Theme.Current.Name}|{text}|{room:F0}")) return fits;
        Measured++;
        Plugin.Log.Debug($"Text {needs:F0} of {room:F0} px: {text}");
        if (!fits)
        {
            TooLong++;
            Plugin.Log.Warning($"Text does not fit, {needs:F0} of {room:F0} px: {text}");
        }
        return fits;
    }

    /// <summary>
    /// call after drawing an item. its right edge has to stay inside the window, whatever was measured
    /// before
    /// </summary>
    public static void Drawn(string what)
    {
        if (!Measuring) return;
        var min = ImGui.GetItemRectMin().X;
        var max = ImGui.GetItemRectMax().X;
        var limit = System.MathF.Min(ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X, ImGui.GetWindowDrawList().GetClipRectMax().X);
        Log("drawn: " + what, max - min, limit - min);
    }

    /// <summary>text in a box, like a button or a dropdown</summary>
    public static void Inside(string what, string text, float room)
    {
        if (!Measuring || text.Length == 0) return;
        Log("inside " + what + ": " + text, Width(text), room);
    }

    /// <summary>names are never cut shorter than this</summary>
    public const string ShortestName = "Alexan" + Ellipsis;

    /// <summary>before + name + after. only the name gets cut</summary>
    public static string Phrase(string before, string name, string after, float room, out bool cut)
    {
        cut = false;
        var full = before + name + after;
        if (Measuring) Check(before + (name.Length > 0 ? ShortestName : "") + after, room);
        if (name.Length == 0 || Width(full) <= room) return full;
        cut = true;
        var fixedWidth = Width(before + Ellipsis + after);
        var keep = name.Length - 1;
        while (keep > 1 && fixedWidth + Width(name[..keep]) > room) keep--;
        return before + name[..keep].TrimEnd() + Ellipsis + after;
    }
}
