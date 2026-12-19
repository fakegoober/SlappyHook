using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace SlappyHook.Ui;

/// <summary>
/// icons the font doesn't have. passed around as a <see cref="FontAwesomeIcon"/> with a number no real icon
/// has, <see cref="Gui"/> sends them here
/// </summary>
public static class Glyph
{
    private const FontAwesomeIcon Balloon = (FontAwesomeIcon)1;
    private const FontAwesomeIcon TwoHearts = (FontAwesomeIcon)2;
    /// <summary>the font's house is so wide it touches a lit button's ring</summary>
    public const FontAwesomeIcon House = (FontAwesomeIcon)3;

    /// <summary>same shape on and off, so only the colours change</summary>
    public const FontAwesomeIcon MagnetOn = (FontAwesomeIcon)4, MagnetOff = (FontAwesomeIcon)5;

    public static FontAwesomeIcon ForBalloon => Balloon;

    public static FontAwesomeIcon ForClimaxTogether => TwoHearts;

    public static bool Own(FontAwesomeIcon icon) => icon is Balloon or TwoHearts or House or MagnetOn or MagnetOff;

    public static Vector2 Size(FontAwesomeIcon icon, float em) => icon == Balloon ? new Vector2(0.8f, 1) * em : new Vector2(1, 1) * em;

    // each is a mask made for the exact size it's drawn at, so edges stay sharp

    /// <summary>in pixels from the middle, em is the icon font's size</summary>
    private delegate bool Shape(float x, float y);

    private static readonly Dictionary<(string, int), ImTextureID?> Made = new();

    public static void Forget() => Made.Clear();

    public static void Draw(ImDrawListPtr draw, Vector2 centre, FontAwesomeIcon icon, uint colour, float em)
    {
        var size = (int)MathF.Round(em);
        switch (icon)
        {
            case TwoHearts:
                Put(draw, centre, "hearts", size, colour, Hearts);
                break;
            case House:
                Put(draw, centre, "house", size, colour, HouseShape);
                break;
            case MagnetOn or MagnetOff:
                Put(draw, centre, "magnet", size, icon == MagnetOn ? Theme.SameAlpha(Theme.MagnetRed, colour) : Theme.Dimmer(colour), n => Magnet(n, tips: false));
                Put(draw, centre, "magnettips", size, icon == MagnetOn ? Theme.SameAlpha(Theme.MagnetTip, colour) : colour, n => Magnet(n, tips: true));
                break;
            default:
                Put(draw, centre, "balloon", size, colour, BalloonShape);
                break;
        }
    }

    private static void Put(ImDrawListPtr draw, Vector2 centre, string name, int em, uint colour, Func<int, Shape> shape)
    {
        if (em >= 4) Put(draw, new Vector2(MathF.Round(centre.X), MathF.Round(centre.Y)), name, em, Side(em), colour, () => shape(em));
    }

    /// <summary>centre has to be on a whole pixel</summary>
    private static void Put(ImDrawListPtr draw, Vector2 centre, string name, int key, int side, uint colour, Func<Shape> shape)
    {
        if (!Made.TryGetValue((name, key), out var picture))
            Made[(name, key)] = picture = Logo.Make(Render(shape(), side), side, $"{name} {key}");
        if (picture is not { } tex) return;
        var half = side / 2;
        var at = centre - new Vector2(half, half);
        draw.AddImage(tex, at, at + new Vector2(half * 2, half * 2), Vector2.Zero, Vector2.One, colour);
    }

    /// <summary>even, so the middle is between two pixels</summary>
    private static int Side(int em) => ((int)MathF.Ceiling(em * 0.56f) + 1) * 2;

    /// <summary>how much of each pixel the shape covers</summary>
    private static byte[] Render(Shape inside, int side)
    {
        const int n = 16;
        var mask = new byte[side * side];
        for (var y = 0; y < side; y++)
            for (var x = 0; x < side; x++)
            {
                var hits = 0;
                for (var v = 0; v < n; v++)
                    for (var u = 0; u < n; u++)
                        if (inside(x + (u + 0.5f) / n - side / 2f, y + (v + 0.5f) / n - side / 2f)) hits++;
                mask[y * side + x] = (byte)(hits * 255 / (n * n));
            }
        return mask;
    }

    public static void Power(ImDrawListPtr draw, Vector2 centre, float r, float t, uint colour)
    {
        var mid = new Vector2(MathF.Floor(centre.X), MathF.Floor(centre.Y));
        var off = centre - mid;
        var side = ((int)MathF.Ceiling(r + t / 2) + 2) * 2;
        Put(draw, mid, FormattableString.Invariant($"power {r:0.00} {t:0.00} {off.X:0.00} {off.Y:0.00}"), side, side, colour, () =>
        {
            var (gapSin, gapCos) = MathF.SinCos(0.70f);   // open about 40 degrees either side of the top
            var end = new Vector2(gapSin, -gapCos) * r;
            var half = t / 2;
            return (x, y) =>
            {
                (x, y) = (MathF.Abs(x - off.X), y - off.Y);
                var far = MathF.Sqrt(x * x + y * y);
                if (MathF.Abs(far - r) <= half && -y <= far * gapCos) return true;
                if ((new Vector2(x, y) - end).LengthSquared() <= half * half) return true;
                var along = Math.Clamp(y, -r, -r * 0.15f);
                return x * x + (y - along) * (y - along) <= half * half;
            };
        });
    }

    private static Shape Hearts(int em)
    {
        var big = Heart(-0.17f * em, 0.11f * em, 0.58f * em);
        var small = Heart(0.28f * em, -0.23f * em, 0.38f * em);
        return (x, y) => big(x, y) || small(x, y);
    }

    /// <summary>two circles, then straight down to the tip</summary>
    private static Shape Heart(float cx, float cy, float w)
    {
        var r = w * 0.2929f;
        var d = r * 0.7071f;
        var up = w * 0.14f;
        return (x, y) =>
        {
            (x, y) = (MathF.Abs(x - cx), y - cy + up);   // both halves are the same
            if ((x - d) * (x - d) + y * y <= r * r) return true;
            return y >= x - d && x + y <= 3 * d;
        };
    }

    private static Shape HouseShape(int em)
    {
        float P(float part) => MathF.Max(1, MathF.Round(part * em));
        var (roof, eaves, wall, floor, door, lintel) = (P(0.46f), P(0.48f), P(0.34f), P(0.42f), P(0.10f), P(0.12f));
        return (x, y) =>
        {
            x = MathF.Abs(x);
            if (y <= 0) return y >= -roof && x <= eaves * (y + roof) / roof;
            return y <= floor && x <= wall && (x >= door || y <= lintel);
        };
    }

    private static Shape Magnet(int em, bool tips)
    {
        var outer = MathF.Round(0.44f * em);
        var inner = outer - MathF.Max(2, MathF.Round(0.27f * em));
        var top = -outer;
        var end = top + MathF.Max(2, MathF.Round(0.2f * em));
        return (x, y) =>
        {
            x = MathF.Abs(x);
            if (y < 0) return x >= inner && x <= outer && (tips ? y >= top && y < end : y >= end);
            var r = x * x + y * y;
            return !tips && r >= inner * inner && r <= outer * outer;
        };
    }

    private static Shape BalloonShape(int em)
    {
        var (rx, ry, cy) = (0.34f * em, 0.40f * em, -0.14f * em);
        var tip = cy + ry - 0.02f * em;
        var knot = 0.10f * em;
        var (from, down) = (tip + knot, 0.18f * em);
        var half = MathF.Max(1, 0.07f * em) / 2;
        return (x, y) =>
        {
            var v = (y - cy) / ry;
            if (MathF.Abs(v) <= 1 && MathF.Abs(x) <= rx * MathF.Sqrt(1 - v * v) * (1 - 0.16f * v)) return true;
            if (y >= tip && y <= from && MathF.Abs(x) <= y - tip) return true;
            if (y < from || y > from + down) return false;
            return MathF.Abs(x - 0.035f * em * MathF.Sin((y - from) / down * MathF.Tau)) <= half;
        };
    }
}
