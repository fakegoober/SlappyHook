using System;
using System.Collections.Generic;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace SlappyHook.Ui;

/// <summary>
/// makes the main window's buttons up to twice as tall. icons get a font built at that size, a stretched
/// one blurs
/// </summary>
public static class ButtonScale
{
    /// <summary>set from the settings every frame, 1 is normal</summary>
    public static float Together { get; set; } = 1;
    public static float Fun { get; set; } = 1;
    public static float Dps { get; set; } = 1;

    public static void From(Configuration c)
    {
        var f = 1 + Math.Clamp(c.ButtonScale, 0, 100) / 100f;
        Together = c.ScaleTogether ? f : 1;
        Fun = c.ScaleFun ? f : 1;
        Dps = c.ScaleDps ? f : 1;
    }

    private static IUiBuilder? ui;
    private static readonly Dictionary<int, IFontHandle> fonts = new();

    public static void Create(IUiBuilder builder) => ui = builder;

    /// <summary>for the self test, 0 is none yet</summary>
    public static int LastPushedPx { get; set; }

    /// <summary>null while it's being built, or at normal size. only a few sizes are kept</summary>
    public static IDisposable? PushIcons(float factor)
    {
        if (factor < 1.01f || ui == null) return null;
        float basePx;
        using (ImRaii.PushFont(UiBuilder.IconFont)) basePx = ImGui.GetFontSize();
        // even sizes only, so dragging the slider doesn't build a font for every pixel
        var px = (int)MathF.Round(basePx * factor / 2) * 2;
        return px <= (int)MathF.Round(basePx) ? null : Push(px);
    }

    /// <summary>for a small icon beside text. null while it's being built</summary>
    public static IDisposable? PushSmall()
    {
        if (ui == null) return null;
        float basePx;
        using (ImRaii.PushFont(UiBuilder.IconFont)) basePx = ImGui.GetFontSize();
        return Push((int)MathF.Round(basePx * 0.4f) * 2);
    }

    private static IDisposable? Push(int px)
    {
        if (!fonts.TryGetValue(px, out var handle))
        {
            if (fonts.Count >= 4) Dispose();
            var size = px / Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
            handle = ui!.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
                tk.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = size })));
            fonts[px] = handle;
        }
        if (!handle.Available) return null;
        LastPushedPx = px;
        return handle.Push();
    }

    public static void Dispose()
    {
        foreach (var f in fonts.Values) f.Dispose();
        fonts.Clear();
    }
}
