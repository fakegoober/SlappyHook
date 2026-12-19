using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace SlappyHook.Slappy;

/// <summary>
/// which sync plugin each player around you comes through. slappy merges them into one list, so ask each
/// plugin. kept by name for the session, so someone who walked away still has theirs
/// </summary>
public static class SyncSources
{
    // the same plugins slappy asks
    private static readonly (string Name, string Gate)[] Gates =
    {
        ("Lightless", "LightlessSync.GetHandledAddresses"),
        ("Snowcloak", "Snowcloak.GetHandledAddresses"),
        ("PlayerSync", "MareSynchronos.GetHandledAddresses"),
        ("PlayerSync", "MareSempiterne.GetHandledAddresses"),
        ("PlayerSync", "PlayerSync.GetHandledAddresses"),
    };

    private static readonly Dictionary<string, string> byName = new(StringComparer.OrdinalIgnoreCase);
    private static DateTime askedAt;

    public static string? Of(string name) => byName.TryGetValue(name, out var p) ? p : null;

    /// <summary>needs the game's thread</summary>
    public static void Tick(IDalamudPluginInterface pi, IObjectTable objects)
    {
        if ((DateTime.UtcNow - askedAt).TotalSeconds < 2) return;
        askedAt = DateTime.UtcNow;
        var plugin = new Dictionary<nint, string>();
        foreach (var (name, gate) in Gates)
        {
            try
            {
                if (pi.GetIpcSubscriber<List<nint>>(gate).InvokeFunc() is { } addresses)
                    foreach (var a in addresses) if (a != 0) plugin.TryAdd(a, name);
            }
            catch (Exception) { }   // not installed, not ready or too old
        }
        if (plugin.Count == 0) return;
        foreach (var o in objects)
            if (o is IPlayerCharacter pc && plugin.TryGetValue(o.Address, out var p)) byName[pc.Name.TextValue] = p;
    }
}
