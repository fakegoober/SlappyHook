using System.Numerics;

namespace SlappyHook.Slappy;

// slappy's toys to hold (ToyBox.cs, 0.1.1775). their sliders go through GetSetting
public partial interface ISlappy
{
    bool ToyboxHere { get; }

    /// <summary>which toy the left (0) or right (1) hand holds, -1 none</summary>
    int ToyIn(int side);

    /// <summary>into a hand, or out if it's there. side -1: out of both</summary>
    void HoldToy(int kind, int side);

    Vector3? ToyColour(int kind, bool accent);
    void SetToyColour(int kind, Vector3 colour, bool accent);

    float ToySize(int kind, bool width);
    void SetToySize(int kind, float size, bool width);

    bool ToyMotion { get; }
    void ToggleToyMotion();

    /// <summary>saves what was changed with SetToySize and SetToyColour</summary>
    void SaveToys();

    bool SelfSmall { get; }
}
