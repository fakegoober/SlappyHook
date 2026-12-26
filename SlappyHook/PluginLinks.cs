using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using Dalamud.Plugin;

namespace SlappyHook;

/// <summary>the other plugins slappy works with: is it here, and open it (PluginLinks.cs, 0.1.1885)</summary>
internal static class PluginLinks
{
    public const string Plappy = "Plappy";
    private const int AskedEvery = 1000;

    public enum State { Missing, Off, Outdated, Running }

    private static readonly Dictionary<string, (State State, string Version, bool Opens)> seen = new();
    private static long askedAt = -AskedEvery;

    private static IExposedPlugin? Find(string id) =>
        Plugin.PluginInterface.InstalledPlugins.Where(p => p.InternalName == id).OrderByDescending(p => p.IsLoaded).FirstOrDefault();

    /// <summary>asked at most once a second</summary>
    public static (State State, string Version, bool Opens) Here(string id)
    {
        var now = Environment.TickCount64;
        if (now - askedAt >= AskedEvery)
        {
            askedAt = now;
            seen.Clear();
            foreach (var (known, _, _) in Ui.Words.LinkedPlugins)
                if (Find(known) is { } p)
                    seen[known] = (p.IsLoaded ? State.Running : p.IsOutdated ? State.Outdated : State.Off, p.Version.ToString(), p.IsLoaded && (p.HasMainUi || p.HasConfigUi));
        }
        return seen.TryGetValue(id, out var here) ? here : (State.Missing, "", false);
    }

    public static bool Opens(string id) => Here(id).Opens;

    public static void Open(string id)
    {
        try
        {
            if (Find(id) is not { IsLoaded: true } p) return;
            if (p.HasMainUi) p.OpenMainUi();
            else if (p.HasConfigUi) p.OpenConfigUi();
        }
        catch (Exception e) { Plugin.Log.Warning(e, $"{id} couldn't be opened"); }
    }

    public static void InInstaller(string id, string name) => Plugin.PluginInterface.OpenPluginInstallerTo(
        Here(id).State == State.Missing ? PluginInstallerOpenKind.AllPlugins : PluginInstallerOpenKind.InstalledPlugins, name);
}
