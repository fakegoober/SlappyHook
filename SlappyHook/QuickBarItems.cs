using System;
using System.Collections.Generic;
using System.Linq;
using SlappyHook.Slappy;
using SlappyHook.Windows;

namespace SlappyHook;

/// <summary>what can be on the quick bar. saved by name: an action's own, or one of these</summary>
public static class QuickBarItems
{
    public const string Main = "main", Dps = "dps", Toys = "toys", Stop = "stop";

    /// <summary>in the main window's order, then windows, stop last</summary>
    private static readonly string[] All = new[]
        {
            SlappyAction.HoldHands, SlappyAction.Carry, SlappyAction.Kiss, SlappyAction.Hug, SlappyAction.Leash, SlappyAction.Fight, SlappyAction.Phone,
            SlappyAction.Dangle, SlappyAction.Balloon, SlappyAction.Face, SlappyAction.Signs, SlappyAction.Props, SlappyAction.Status,
        }.Select(a => a.ToString()).Concat(new[] { Main, Dps, Toys, Stop }).ToArray();

    public static SlappyAction? Action(string id) => Enum.TryParse<SlappyAction>(id, out var a) && a.ToString() == id ? a : null;

    private static bool Allowed(string id) => MainWindow.AdultOn || id is not (Dps or Toys or nameof(SlappyAction.Leash));

    /// <summary>without the 18+ ones while that's off</summary>
    public static IEnumerable<string> Shown => All.Where(Allowed);

    /// <summary>what's on the bar now. the rest keeps its place for when 18+ is on again</summary>
    public static List<string> On(Configuration config) => config.QuickBarButtons.Where(id => All.Contains(id) && Allowed(id)).Distinct().ToList();

    public static void Toggle(Configuration config, string id)
    {
        config.QuickBarButtons = config.QuickBarButtons.Contains(id) ? config.QuickBarButtons.Where(x => x != id).ToArray() : config.QuickBarButtons.Append(id).ToArray();
        config.Save();
    }

    public static void Swap(Configuration config, string a, string b)
    {
        config.QuickBarButtons = config.QuickBarButtons.Select(x => x == a ? b : x == b ? a : x).ToArray();
        config.Save();
    }
}
