using System.Numerics;

namespace SlappyHook.Slappy;

// each call does what slappy's Toys window does (ToyBox.cs, 0.1.1775)
public sealed partial class ReflectionSlappy
{
    public bool ToyboxHere => Has("Plugin.toyInHand") && Has("Plugin.HoldToy");

    public int ToyIn(int side) => Get("Plugin.toyInHand") is int[] { Length: 2 } hands ? hands[side] : -1;

    public void HoldToy(int kind, int side) => Call("Plugin.HoldToy", kind, side);

    public Vector3? ToyColour(int kind, bool accent) => Call(accent ? "Plugin.ToyAccent" : "Plugin.ToyColor", kind) as Vector3?;

    public void SetToyColour(int kind, Vector3 colour, bool accent) => Call("Plugin.SetToyColor", kind, colour, accent);

    public float ToySize(int kind, bool width) => Call(width ? "Plugin.ToyWidth" : "Plugin.ToyLength", kind) as float? ?? 1f;

    public void SetToySize(int kind, float size, bool width) => Call("Plugin.SetToyScale", kind, size, width);

    public bool ToyMotion => Get("Plugin.ToyMotionOn") is true;

    public void ToggleToyMotion() => Call("Plugin.ToggleToyMotion");

    public void SaveToys() => Call("Plugin.Save");

    public bool SelfSmall => Get("Plugin.SelfLalafell") is true;

    // the phone's shot, its text and the people around (PhoneSnap.cs, PhoneCaption.cs, PhoneCrowdUi.cs)
    public bool? PhoneText => Get("Plugin.phoneTextOn") as bool?;

    public void SetPhoneText(bool on)
    {
        Set("Plugin.phoneTextOn", on);
        if (on) Call("Plugin.TypePhoneText");
        else Set("Plugin.phoneTextTyping", false);
    }

    public bool? PhoneCrowd => Get("Plugin.crowdOpen") as bool?;

    public void SetPhoneCrowd(bool open) => Set("Plugin.crowdOpen", open);

    public bool CanTakePhonePhoto => Has("Plugin.TakePhonePhoto");

    public void TakePhonePhoto() => Call("Plugin.TakePhonePhoto");
}
