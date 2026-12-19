#if SELFTEST
using System;
using System.IO;
using System.Reflection;
using Dalamud.Plugin.Services;

namespace SlappyHook;

/// <summary>writes the log to selftest.log too. dalamud stops its own at 100 MB</summary>
public class SelfTestLog : DispatchProxy
{
    private IPluginLog inner = null!;
    private string file = "";

    public static IPluginLog Over(IPluginLog log, string folder)
    {
        var made = Create<IPluginLog, SelfTestLog>();
        var copy = (SelfTestLog)(object)made;
        copy.inner = log;
        copy.file = Path.Combine(folder, "selftest.log");
        File.WriteAllText(copy.file, "");
        return made;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (args is { Length: > 1 } && args[^1] is object[] values)
        {
            var text = args[0] is Exception e ? $"{args[1]} {e}" : $"{args[0]}";
            lock (inner) File.AppendAllText(file, $"[{method!.Name}] [SlappyHook] {text}{(values.Length > 0 ? " | " + string.Join(", ", values) : "")}\n");
        }
        return method!.Invoke(inner, args);
    }
}
#endif
