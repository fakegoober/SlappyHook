using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace SlappyHook.Ui;

/// <summary>
/// logos and pictures, scaled down to the exact size they're drawn at. letting the gpu scale them looked
/// jagged. one texture per size, kept until unload, since freeing one that's still drawn would crash.
/// discord: Font Awesome Free brands (CC BY 4.0), made by scripts/render-discord.py. ko-fi: drawn after
/// their mark, made by scripts/render-kofi.py
/// </summary>
public sealed class Logo
{
    public static readonly Logo Discord = new("discord");
    public static readonly Logo KoFi = new("kofi");
    /// <summary>by file name in Data/dps. made by scripts/render-dps-icons.py, credits in README.md</summary>
    private static readonly Dictionary<string, Logo> DpsIcons =
        new[] { "cat", "eggplant", "peach", "lips", "melons", "hand-left", "hand-right" }.ToDictionary(n => n, n => new Logo("dps-" + n));
    private static readonly List<Logo> All = new(DpsIcons.Values) { Discord, KoFi };

    public static Logo Dps(string picture) => DpsIcons[picture];

    private const int MaskSize = 256;
    private readonly string name;
    private byte[]? mask;
    private readonly Dictionary<int, IDalamudTextureWrap> Sizes = new();

    private Logo(string name) => this.name = name;

    /// <summary>white, null if it can't be made</summary>
    public ImTextureID? Get(int size)
    {
        if (size < 4) return null;
        if (Sizes.TryGetValue(size, out var have)) return have.Handle;
        try
        {
            mask ??= Load();
            var alpha = Downscale(mask, MaskSize, size);
            var wrap = Upload(alpha, size, name);
            Sizes[size] = wrap;
            return wrap.Handle;
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, $"{name} logo could not be made");
            return null;
        }
    }

    private static IDalamudTextureWrap Upload(byte[] alpha, int size, string name)
    {
        var rgba = new byte[size * size * 4];
        for (var i = 0; i < alpha.Length; i++)
        {
            rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = 255;
            rgba[i * 4 + 3] = alpha[i];
        }
        return Plugin.Textures.CreateFromRaw(RawImageSpecification.Rgba32(size, size), rgba, $"SlappyHook {name} {size}");
    }

    private static readonly List<IDalamudTextureWrap> Own = new();

    /// <summary>from a finished mask, null if it can't be made</summary>
    public static ImTextureID? Make(byte[] mask, int size, string name)
    {
        try
        {
            var wrap = Upload(mask, size, name);
            Own.Add(wrap);
            return wrap.Handle;
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, $"{name} icon could not be made");
            return null;
        }
    }

    public static void Dispose()
    {
        foreach (var w in Own) w.Dispose();
        Own.Clear();
        Glyph.Forget();
        foreach (var logo in All)
        {
            foreach (var w in logo.Sizes.Values) w.Dispose();
            logo.Sizes.Clear();
        }
    }

    private byte[] Load()
    {
        var file = $"SlappyHook.{name}.a8.gz";
        using var raw = typeof(Logo).Assembly.GetManifestResourceStream(file) ?? throw new FileNotFoundException(file);
        using var gz = new GZipStream(raw, CompressionMode.Decompress);
        var data = new byte[MaskSize * MaskSize];
        gz.ReadExactly(data);
        return data;
    }

    /// <summary>every pixel is the average of what it covers</summary>
    private static byte[] Downscale(byte[] src, int from, int to)
    {
        var w = Weights(from, to);
        var rows = new float[from * to];
        for (var y = 0; y < from; y++)
            for (var x = 0; x < to; x++)
            {
                float sum = 0;
                foreach (var (i, f) in w[x]) sum += src[y * from + i] * f;
                rows[y * to + x] = sum;
            }
        var dst = new byte[to * to];
        for (var y = 0; y < to; y++)
            for (var x = 0; x < to; x++)
            {
                float sum = 0;
                foreach (var (i, f) in w[y]) sum += rows[i * to + x] * f;
                dst[y * to + x] = (byte)Math.Clamp(MathF.Round(sum), 0, 255);
            }
        return dst;
    }

    /// <summary>which source pixels each one covers, and how much</summary>
    private static List<(int, float)>[] Weights(int from, int to)
    {
        var scale = (float)from / to;
        var w = new List<(int, float)>[to];
        for (var o = 0; o < to; o++)
        {
            var (a, b) = (o * scale, (o + 1) * scale);
            w[o] = new List<(int, float)>();
            for (var i = (int)MathF.Floor(a); i < MathF.Ceiling(b) && i < from; i++)
            {
                var cover = MathF.Min(b, i + 1) - MathF.Max(a, i);
                if (cover > 0) w[o].Add((i, cover / scale));
            }
        }
        return w;
    }
}
