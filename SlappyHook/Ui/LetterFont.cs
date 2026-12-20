using System;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace SlappyHook.Ui;

/// <summary>
/// the dps letters' font, built at the size it's drawn at since scaling blurs. until it's ready <see
/// cref="Push"/> keeps the normal one
/// </summary>
public static class LetterFont
{
    /// <summary>of the default size, about 24 px at 100 %</summary>
    public const float Times = 1.4f;

    private static IFontHandle? handle;

    public static void Create(IUiBuilder ui)
    {
        // only plain letters
        handle = ui.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk => tk.AddDalamudDefaultFont(-Times, new ushort[] { 0x20, 0x7E, 0 })));
    }

    public static bool Available => handle?.Available == true;

    public static IDisposable? Push() => handle is { Available: true } h ? h.Push() : null;

    public static void Dispose()
    {
        handle?.Dispose();
        handle = null;
    }
}

/// <summary>the same for the heart icon</summary>
public static class HeartFont
{
    public const float SizePx = 28;

    /// <summary>smaller discs use the normal icon font</summary>
    public static float MinDisc => 48 * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;

    private static IFontHandle? handle;

    public static void Create(IUiBuilder ui)
    {
        builder = ui;
        var heart = (ushort)FontAwesomeIcon.Heart;
        handle = ui.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
            tk.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = SizePx, GlyphRanges = new ushort[] { heart, heart, 0 } })));
    }

    public static bool Available => handle?.Available == true;

    public static IDisposable? Push() => handle is { Available: true } h ? h.Push() : null;

    private static IUiBuilder? builder;
    private static readonly System.Collections.Generic.Dictionary<int, IFontHandle> sized = new();

    /// <summary>the climax heart's icons at its own size, built once per size. null while being built</summary>
    public static IDisposable? PushIcons(int px)
    {
        if (builder == null || px < 8) return null;
        if (!sized.TryGetValue(px, out var h))
        {
            // the heart uses two sizes, more only when its size setting moves
            if (sized.Count >= 4) DisposeSized();
            var size = px / Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
            h = builder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk => tk.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = size })));
            sized[px] = h;
        }
        return h.Available ? h.Push() : null;
    }

    private static void DisposeSized()
    {
        foreach (var f in sized.Values) f.Dispose();
        sized.Clear();
    }

    public static void Dispose()
    {
        handle?.Dispose();
        handle = null;
        DisposeSized();
        builder = null;
    }
}
