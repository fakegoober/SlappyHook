using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;

namespace SlappyHook.Slappy;

/// <summary>finds the running slappy. it has its own load context, so its types can't be used directly</summary>
public sealed class SlappyBridge
{
    public const string InternalName = "GrabbySlappy";
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public object? Instance { get; private set; }
    public string Status { get; private set; } = "Not looked for yet.";
    public string? Version { get; private set; }
    public bool IsDev { get; private set; }

    public bool Refresh()
    {
        Instance = null;
        Version = null;
        IsDev = false;
        try
        {
            var dalamud = typeof(IDalamudPluginInterface).Assembly;
            var managerType = dalamud.GetType("Dalamud.Plugin.Internal.PluginManager")
                              ?? throw new InvalidOperationException("PluginManager type not found.");
            var serviceType = dalamud.GetType("Dalamud.Service`1")?.MakeGenericType(managerType)
                              ?? throw new InvalidOperationException("Service<T> type not found.");
            var manager = serviceType.GetMethod("Get", BindingFlags.Static | BindingFlags.Public)?.Invoke(null, null)
                          ?? throw new InvalidOperationException("PluginManager service not available.");

            var installed = managerType.GetProperty("InstalledPlugins", All)?.GetValue(manager) as IEnumerable
                            ?? throw new InvalidOperationException("InstalledPlugins not found.");

            // released and dev builds share the internal name, take the loaded one
            var found = false;
            foreach (var local in installed)
            {
                var t = local.GetType();
                if (t.GetProperty("InternalName", All)?.GetValue(local) as string != InternalName)
                    continue;
                var instance = FindField(t, "instance")?.GetValue(local);
                if (found && instance == null) continue;
                found = true;
                Version = t.GetProperty("EffectiveVersion", All)?.GetValue(local)?.ToString();
                IsDev = t.GetProperty("IsDev", All)?.GetValue(local) is true || t.Name == "LocalDevPlugin";
                Instance = instance;
                if (Instance != null) break;
            }

            Status = !found ? "Slappy & Grabby is not installed."
                : Instance == null ? "Slappy is installed but not loaded (turned off, or still starting)."
                : $"Found Slappy{(IsDev ? " (dev build)" : "")} ({Instance.GetType().FullName}).";
            return Instance != null;
        }
        catch (Exception e)
        {
            Status = $"Lookup failed: {e.GetType().Name}: {e.Message}";
            Plugin.Log.Error(e, "SlappyBridge.Refresh failed");
            return false;
        }
    }

    /// <summary>what slappy saves, not the gpose copy</summary>
    public object? MainConfig => Instance == null ? null : FindField(Instance.GetType(), "mainConfig")?.GetValue(Instance);

    /// <summary>everything in slappy's window systems</summary>
    public IEnumerable<(string Field, IWindow Window)> Windows()
    {
        if (Instance == null) yield break;
        foreach (var f in Instance.GetType().GetFields(All))
        {
            if (f.GetValue(Instance) is not WindowSystem ws) continue;
            foreach (var w in ws.Windows)
                yield return (f.Name, w);
        }
    }

    private static FieldInfo? FindField(Type? t, string name)
    {
        for (; t != null; t = t.BaseType)
        {
            var f = t.GetField(name, All | BindingFlags.DeclaredOnly);
            if (f != null) return f;
        }
        return null;
    }
}
