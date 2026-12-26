using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Slappy;

// everything the windows know about slappy. no slappy types in here: ReflectionSlappy does it by reflection, direct
// calls would fit behind it too

public sealed record Person(nint Actor, string FullName)
{
    public string First => FullName.Split(' ', 2)[0];
}

public enum SlappyAction { HoldHands, Carry, Kiss, Hug, Leash, Fight, Phone, Dangle, Balloon, Face, Signs, Props, Status }

/// <summary>in the order they're drawn</summary>
public enum DpsLetter { P, A, M, T, L, R }

/// <summary>slappy's windows we can open</summary>
public enum SlappyWindow { Dps, Carry, HoldHands, Leash, Balloons, Dangle, Settings, Main, ConfigureHoles, Signs, Props }

public enum NowKind
{
    Hold, HeldBy, Grab, Kiss, KissMode, Hug, Carry, CarriedBy, Leash, LeashInHand, OnLeash, Balloon, Floating,
    Fight, Phone, Dangle, Grouped, Dps, TestToy, GrabTits,
    /// <summary>your toy remote on someone's toys, or your own</summary>
    RemoteToy,
    /// <summary>a pair's toy remote on your toys</summary>
    RemoteToyOnMe,
    TailDrag,
    /// <summary>props in your hands or put down, toys in your hands</summary>
    Props, HeldToy,
    /// <summary>the line over your name</summary>
    NameStatus,
    /// <summary>a partner animation from the plappy plugin, and someone asking for one</summary>
    Anim, AnimAsk,
}

/// <summary>who the toy remote would go on now</summary>
public sealed record RemoteTarget(Person Who, bool Self, bool TestCopy);

/// <summary>Kind: 0 vibrator, 1 butt plug, 2 penis ring, 3 nipple clamps. Spot: the vibrator's, 0 pussy, 1 butthole</summary>
public sealed record RemoteToyWorn(int Kind, int Spot, bool Own);

/// <summary>your remote that's on</summary>
public sealed record RemoteToyNow(Person? Who, bool Self, bool TestCopy, bool Connected, IReadOnlyList<RemoteToyWorn> Toys);

/// <summary>the remote's pattern, speed (1 = 100 %) and levels (0 to 1)</summary>
public sealed record RemoteKnobs(int Pattern, float Speed, bool Linked, float Master, float[] Levels);

/// <summary>Giving: you do the act. Pat: a hand tapping a soft penis instead of stroking it</summary>
public sealed record DpsRun(DpsLetter Letter, bool Giving, bool OnYourself, bool Licks, bool Fingers, bool Ass, bool Pat = false);

/// <summary>one row of right now</summary>
public sealed class NowRow
{
    public required NowKind Kind { get; init; }
    public Person? Who { get; init; }
    /// <summary>0 left, 1 right, -1 none</summary>
    public int Side { get; init; } = -1;
    /// <summary>from 0, -1 none</summary>
    public int Slot { get; init; } = -1;
    public bool BothHands { get; init; }
    /// <summary>they haven't said yes yet</summary>
    public bool Asking { get; init; }
    /// <summary>body part for grabs, what dangles, or the toy's place</summary>
    public string? Part { get; init; }
    /// <summary>words from slappy, cut like a name when they don't fit</summary>
    public string? Text { get; init; }
    /// <summary>what can be cut in this row</summary>
    public string Name => Text ?? Who?.First ?? "";
    public DpsRun? Dps { get; init; }
    /// <summary>what's needed to end this row, not for the windows</summary>
    internal object? Handle { get; init; }
    /// <summary>slappy's owner and kind, for the live speed</summary>
    internal (nint Owner, int Kind)? RateHandle { get; init; }
}

/// <summary>null: not read yet. Shaft: the bones slappy checks before a dps</summary>
public readonly record struct BodyRead(bool Read, bool? Penis, bool Licks, bool Fingered, bool? Shaft = null, bool Lalafell = false);

public enum SyncState { SlappyOff, Off, Connecting, SigningIn, Connected, CantConnect }

public sealed record SyncInfo(SyncState State, string? Online, int PairsNear, int RetrySeconds, string Raw);

/// <summary>either partner can change it, both see it. Tapping: the hand's own tap speed, only its owner changes it</summary>
public sealed record LiveRate(float Value, float Min, float Max, bool Mine, bool Tapping = false);

/// <summary>a slappy setting we have no control for yet</summary>
public sealed record UnknownSetting(string Field, Type Type);

public partial interface ISlappy
{
    bool Available { get; }
    string? Version { get; }

    bool Enabled { get; }
    void SetEnabled(bool on);

    Person? Self { get; }
    /// <summary>null if it's you or not a character</summary>
    Person? Target { get; }
    /// <summary>null if it isn't a player</summary>
    Person? PlayerTarget { get; }
    bool TargetsSelf { get; }
    bool SelfLalafell { get; }

    IReadOnlyList<NowRow> Now();
    /// <summary>why is the tooltip when it can't</summary>
    bool CanEnd(NowRow row, out string? why);
    void End(NowRow row);
    void StopAll();

    bool IsLit(SlappyAction action);
    void Run(SlappyAction action);

    // cached per frame
    BodyRead Body(nint actor);
    bool DpsLit(DpsLetter letter, bool receive);
    void DpsStart(DpsLetter letter, bool receive);
    bool HeartShown { get; }
    void ToggleHeart();

    void Open(SlappyWindow window);
    SyncInfo Sync();

    Version? SlappyVersion { get; }
    bool InGpose { get; }
    /// <summary>anyone's, not only yours</summary>
    bool AnyDpsNear { get; }
    /// <summary>also puts the test toy away</summary>
    void DpsStopAll();
    /// <summary>slappy 0.1.1385 and up</summary>
    bool HasAssVariant { get; }
    void DpsStart(DpsLetter letter, bool receive, bool ass);
    /// <summary>slappy 0.1.1490 and up. your target's, or your own with nobody targeted</summary>
    bool HasGrabTits { get; }
    bool GrabbingTits { get; }
    void ToggleGrabTits();
    /// <summary>speed 1 is as it comes, 0.25 to 3</summary>
    IReadOnlyList<string> GrabTitsModes { get; }
    int GrabTitsMode { get; set; }
    float GrabTitsSpeed { get; set; }
    bool DpsUsing(DpsLetter letter, bool giving);
    bool Licking { get; }
    bool IsPair(nint actor);
    bool InClimaxGroup(nint actor);
    void ToggleClimaxGroup();
    /// <summary>the pairs you added yourself, the ones a clear takes out</summary>
    int ClimaxGroupAdded { get; }
    void ClearClimaxGroup();
    bool CanHearMoan { get; }
    /// <summary>one of your moans in the voice picked now, as slappy's Hear one</summary>
    void HearMoan();
    /// <summary>how deep a running dps is now, null where slappy doesn't know</summary>
    float? DepthCm(NowRow row);
    float DpsSpeed { get; }
    void SetDpsSpeed(float speed);
    void RestartAnimations();
    bool AdjustReady { get; }
    /// <summary>X left, Y up, Z forward in cm, W the turn in degrees</summary>
    Vector4 Adjust { get; }
    void SetAdjust(Vector4 value);
    LiveRate? Rate(NowRow row);
    void SetRate(NowRow row, float value);
    void ResetRate(NowRow row);
    bool TestToyShown { get; }
    void ShowTestToy(bool on);

    // null if this slappy's presets can't be reached
    IReadOnlyList<string>? Presets();
    int PresetPicked { get; }
    void LoadPreset(int index);
    void SavePreset(string name);
    void DeletePreset(int index);

    // settings by path: "OralBob", "JiggleOn[3]", "HandStrokes[1].Speed". main is always your own, otherwise the ones
    // being edited (gpose)
    bool HasSetting(string path);
    object? GetSetting(string path, bool main = false);
    /// <summary>per slot: 3 head to 14 left ring, 100 facewear</summary>
    Wardrobe? Wardrobe();
    /// <summary>default means nothing there</summary>
    ClothesPiece ClothesPiece(bool underwear, int slot);
    void SetClothesPiece(bool underwear, int slot, ClothesPiece piece);
    /// <summary>the slot it comes off with, 0 if it stays on</summary>
    int ComesOffWith(bool underwear, int slot);
    void SetComesOffWith(bool underwear, int slot, int with);
    void SetSetting(string path, object value, bool main = false);
    /// <summary>the value in a fresh copy of slappy's settings, or null</summary>
    object? DefaultSetting(string path);
    /// <summary>one of slappy's lists of names, or null</summary>
    string[]? Names(string member);
    /// <summary>for the voice set in use</summary>
    (string[] Names, bool Male)? MoanVoices();
    /// <summary>slappy's settings we don't know, as long as we can draw them</summary>
    IReadOnlyList<UnknownSetting> UnknownSettings(IReadOnlySet<string> known);
}

/// <summary>Item 0 is nothing, a dye of 0 is none</summary>
public readonly record struct ClothesPiece(uint Item, byte Dye1, byte Dye2);

/// <summary>slappy's lists, "Smallclothes (NPC)" comes first</summary>
public sealed class Wardrobe
{
    public required IReadOnlyDictionary<int, IReadOnlyList<(uint Id, string Name)>> Items { get; init; }
    public required IReadOnlyDictionary<int, IReadOnlyDictionary<uint, string>> Names { get; init; }
    public required IReadOnlyList<(byte Id, string Name, Vector4 Colour)> Dyes { get; init; }

    public string? Name(int slot, uint id) => Names.TryGetValue(slot, out var n) && n.TryGetValue(id, out var name) ? name : null;
}
