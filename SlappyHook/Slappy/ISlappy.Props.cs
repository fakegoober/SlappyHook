using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Slappy;

/// <summary>Vessel: an open glass or cup, held empty or filled</summary>
public sealed record PropKind(string Type, string Name, bool Vessel)
{
    /// <summary>stands by itself, nobody holds it: a hoop, a dart board</summary>
    public bool Stands { get; init; }
}

public sealed record PropShelf(string Tab, string Title, IReadOnlyList<PropKind> Props);

public sealed record PropUse(string Use, string Name, string Tip);

public sealed record PropTop(int Bit, string Name, bool On);

/// <summary>a drink slappy can make. Shelf: cocktails, coffee and so on</summary>
public sealed record PropDrink(string Id, string Name, string Shelf);

/// <summary>a drink you kept. Wakes: mg of caffeine in a ml</summary>
public sealed record PropMix(string Name, Vector3 Colour, float Strength, float Wakes = 0);

/// <summary>a way to hold a prop, and slappy's number for it</summary>
public sealed record PropPose(int Pose, string Name, string Tip);

/// <summary>a prop's own colours, up to four. Now, Usual and the sets are slappy's: six hex digits a colour, all four in one text</summary>
public sealed record PropPaint(IReadOnlyList<string> Parts, string Now, string Usual, IReadOnlyList<(string Name, string Dyes)> Sets)
{
    public static Vector3 At(string dyes, int part) => part * 6 + 6 <= dyes.Length &&
        int.TryParse(dyes.AsSpan(part * 6, 6), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var c)
            ? new Vector3(c >> 16 & 255, c >> 8 & 255, c & 255) / 255f : Vector3.One;

    public static string With(string dyes, int part, Vector3 colour)
    {
        static int B(float v) => (int)MathF.Round(Math.Clamp(v, 0, 1) * 255);
        return part * 6 + 6 > dyes.Length ? dyes : dyes[..(part * 6)] + $"{B(colour.X):x2}{B(colour.Y):x2}{B(colour.Z):x2}" + dyes[(part * 6 + 6)..];
    }
}

/// <summary>something to do with it for a pair near you. Hold: for as long as the mouse button is down</summary>
public sealed record PropForThem(string Name, string Tip, bool Hold, Action Do);

/// <summary>a prop in a hand, between your lips or put down, as it is now</summary>
public sealed record HeldProp(long Id, string Type, string Name)
{
    public string Kind { get; init; } = "";
    public IReadOnlyList<PropUse> Uses { get; init; } = System.Array.Empty<PropUse>();
    /// <summary>at something now, or a drink being made in it</summary>
    public bool Doing { get; init; }
    public bool Making { get; init; }
    public bool Lit { get; init; }
    /// <summary>1 and 2: over a shoulder, 3: round your neck, 0: not worn</summary>
    public int Worn { get; init; }
    public bool Mouth { get; init; }
    public bool Auto { get; init; }
    public int Pose { get; init; }
    /// <summary>empty if there's only one way</summary>
    public IReadOnlyList<PropPose> Poses { get; init; } = Array.Empty<PropPose>();
    /// <summary>there's a straw in it, so it's held just one way</summary>
    public bool ByStraw { get; init; }
    public PropPaint? Paint { get; init; }
    /// <summary>a smoke that gets shorter, and can be tossed</summary>
    public bool Burns { get; init; }
    /// <summary>fits between your lips</summary>
    public bool Lipping { get; init; }
    /// <summary>glass that can break</summary>
    public bool Breakable { get; init; }
    /// <summary>-1 to 1, right to left</summary>
    public float Lips { get; init; }
    public bool CanPutDown { get; init; }
    public bool Can { get; init; }
    public float Fill { get; init; }
    /// <summary>in ml, 0: holds nothing</summary>
    public float Capacity { get; init; }
    public float Strength { get; init; }
    /// <summary>slappy's word for it, like "Strong"</summary>
    public string StrengthName { get; init; } = "";
    /// <summary>mg of caffeine in a ml</summary>
    public float Wakes { get; init; }
    public float Caffeine => Wakes * Capacity * Fill;
    /// <summary>as you see it</summary>
    public Vector3 Colour { get; init; }
    public bool Fizzy { get; init; }
    /// <summary>a bottle or pot: pours out, and can be filled up</summary>
    public bool PoursOut { get; init; }
    /// <summary>an open glass or cup, for adding and stirring</summary>
    public bool Open { get; init; }
    public IReadOnlyList<PropTop> Tops { get; init; } = System.Array.Empty<PropTop>();
    /// <summary>what a lighter in this hand could light, null if nothing</summary>
    public string? Lights { get; init; }

    internal object? Item { get; init; }
}

// props to hold: drinks, cups, smokes (RpWindow.cs, 0.1.1885). snacks, games, bags and things you wear: 0.1.1933
public partial interface ISlappy
{
    bool HasProps { get; }
    /// <summary>asking loads them. false while they load, null if they couldn't be loaded</summary>
    bool? PropsReady();
    IReadOnlyList<string> PropTabs { get; }
    IReadOnlyList<PropShelf> PropShelves { get; }

    /// <summary>this slappy has things to wear over a shoulder or round your neck</summary>
    bool HasWornProps { get; }

    /// <summary>0 left hand, 1 right hand, 2 lips, 3 worn. null if empty</summary>
    HeldProp? PropIn(int spot);
    string? PropNameIn(int spot);
    IReadOnlyList<HeldProp> PropsPlaced();
    /// <summary>the hand your phone is in, -1 if it's away</summary>
    int PhoneSide { get; }
    /// <summary>what slappy says about the last try, "" if nothing</summary>
    string PropSays { get; }
    bool AnyProp { get; }

    void TakeProp(string type, int side, bool full);
    void LetGoProp(HeldProp prop);
    void RemoveProp(HeldProp prop);
    void PickUpProp(HeldProp prop, int side);
    void PutPropsAway();
    /// <summary>gives the hand it's in after</summary>
    int UseProp(HeldProp prop, string use, int hand);
    /// <summary>drink or pour for as long as the mouse button is held</summary>
    void HoldProp(HeldProp prop, string use, long into, bool fast);
    void SipProp(HeldProp prop);
    void StopProp(HeldProp prop);
    IReadOnlyList<HeldProp> PourInto(HeldProp prop);
    void SayProp(string text);
    void LightWith(HeldProp prop);
    void SetPropAuto(HeldProp prop, bool on);
    void PutOutProp(HeldProp prop);
    void SetPropPose(HeldProp prop, int pose);
    void SetPropLips(HeldProp prop, float lips, bool save);
    /// <summary>the next click in the game puts it down there</summary>
    bool PlacingProp(HeldProp prop);
    void PlaceProp(HeldProp prop, bool on);
    void DressProp(HeldProp prop, int top, bool on);
    void FillProp(HeldProp prop);
    void StirProp(HeldProp prop);
    void FizzProp(HeldProp prop, bool on);
    void ColourProp(HeldProp prop, Vector3 colour, float? strength = null, float wakes = 0);
    IReadOnlyList<(string Name, Vector3 Colour)> PropColours { get; }
    IReadOnlyList<PropMix> PropMixes();
    void KeepMix(string name, Vector3 colour, float strength, float wakes);
    void DropMix(string name);

    /// <summary>a puff for as long as the mouse button is held</summary>
    void PuffProp(HeldProp prop, int hand);
    /// <summary>the next click in the game tosses it there</summary>
    bool TossingProp(HeldProp prop);
    void TossProp(HeldProp prop);
    IReadOnlyList<PropForThem> PropForOthers(HeldProp prop);
    void PaintProp(HeldProp prop, string dyes);
    /// <summary>what too much coffee does to your screen, a bit for each</summary>
    IReadOnlyList<(int Bit, string Name, string Tip)> CaffeineLooks { get; }

    IReadOnlyList<PropDrink> PropDrinks { get; }
    /// <summary>how: InHand, Placed, Ready</summary>
    void MakeDrink(PropDrink drink, int hand, string how);
    /// <summary>what can be poured in, a shelf at a time</summary>
    IReadOnlyList<(string Shelf, IReadOnlyList<(string Id, string Name)> Things)> PropThings { get; }
    void AddToProp(HeldProp prop, string thing, bool slowly);

    void ResetPropPose(HeldProp prop, int side);
    /// <summary>like "Tipsy, a little high"</summary>
    string PropFeels { get; }
    /// <summary>water into a free hand. gives that hand, or the one you had</summary>
    int SoberUp(int hand);
    /// <summary>the hand slappy's own window was opened for</summary>
    int PropWindowHand { get; }

    /// <summary>the plappy plugin has a partner animation on, or someone asks for one</summary>
    bool AnimBusy { get; }
}
