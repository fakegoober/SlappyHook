using System;
using System.Numerics;
using System.Reflection;

namespace SlappyHook.Slappy;

// the phone: each call does what slappy's bar, zoom strip and frame popup do (0.1.1700)
public sealed partial class ReflectionSlappy
{
    private const float Degree = MathF.PI / 180;

    public int PhoneCam => Get("Plugin.phoneCam") as int? ?? -1;

    public void SetPhoneCam(int cam) => Set("Plugin.phoneCam", Math.Clamp(cam, 0, 2));

    public (float Least, float Most) PhoneStickRange => (Get("Plugin.SelfieStickLeast", 0.2f), Get("Plugin.SelfieStickMost", 1.2f));

    /// <summary>0 to 1 is the arm, above 1 the stick (SelfieStick.cs)</summary>
    private void SetSelfieDistance(float value)
    {
        if (inst == null || Member("Plugin.SelfieDistance") is not PropertyInfo p) return;
        try { p.SetValue(inst, value); }
        catch (Exception e) { Fail("Plugin.SelfieDistance", e); }
    }

    public void SetPhoneStick(bool on)
    {
        if (on) SetPhoneStickLength(ConfigValue("Settings.PhoneStickLength") as float? ?? 0.55f);
        else SetSelfieDistance(1);   // the arm stretched, as scrolling in from the shortest stick
        SavePhoneStick();
    }

    public void SetPhoneStickLength(float metres)
    {
        var (least, most) = PhoneStickRange;
        // exactly 1 would be the arm again
        SetSelfieDistance(MathF.Max(1.0001f, 1 + (Math.Clamp(metres, least, most) - least) / (most - least)));
    }

    public void SavePhoneStick()
    {
        if (Get("Plugin.selfieStickDirty") is not true) return;
        Set("Plugin.selfieStickDirty", false);
        Call("Plugin.Save");
    }

    public float? PhoneArm => Get("Plugin.SelfieDistance") is float v ? Math.Clamp(v, 0, 1) : null;

    public void SetPhoneArm(float share) => SetSelfieDistance(Math.Clamp(share, 0, 1));

    public (float Least, float Most) PhoneZoomRange => (Get("Plugin.PhoneZoomLeast", 0.5f), Get("Plugin.PhoneZoomMost", 10f));

    public float? PhoneZoom
    {
        get
        {
            if (!Has("Plugin.PhoneZoomFov") || Get("Plugin.phoneFovNow") is not float fov || ConfigValue("Settings.PhoneFovStart") is not float start) return null;
            var (least, most) = PhoneZoomRange;
            return Math.Clamp(MathF.Tan(0.5f * Math.Clamp(start, 0.05f, 2.5f)) / MathF.Max(0.001f, MathF.Tan(0.5f * fov)), least, most);
        }
    }

    public void SetPhoneZoom(float zoom)
    {
        if (Call("Plugin.PhoneZoomFov", zoom) is not float fov || Get("Plugin.PhoneFovLow") is not float low || Get("Plugin.PhoneFovHigh") is not float high) return;
        Set("Plugin.phoneFovNow", Math.Clamp(fov, low, MathF.Max(low, high)));
    }

    public bool PhoneLightFailed => Get("Plugin.phoneLightFailed") is true;

    public PhoneAngle? PhoneAngle()
    {
        if (!Has("Plugin.phoneFrameRequest") || Call("Plugin.PhoneAngles") is not Vector2 now) return null;
        // the back lens has a fixed range (PhoneFraming.cs, DrawPhoneFraming)
        if (PhoneCam != 0) return new PhoneAngle(now.X / Degree, now.Y / Degree, 0, 0, 75, 75);
        if (Get("Plugin.SelfieMostLeft") is not float held || Get("Plugin.SelfieMostRight") is not float across ||
            Get("Plugin.SelfieMostDown") is not float down || Get("Plugin.SelfieMostUp") is not float up) return null;
        // left is the phone hand's side, so the right hand swaps them
        var right = ConfigValue("Settings.PhoneRightHand") is true;
        return new PhoneAngle(now.X / Degree, now.Y / Degree, (right ? across : held) / Degree, (right ? held : across) / Degree, down / Degree, up / Degree);
    }

    /// <summary>slappy 0.1.1885 also moves what the other hand holds out of the way</summary>
    public void SetPhoneRightHand(bool right)
    {
        if (ConfigValue("Settings.PhoneRightHand") is bool now && now == right) return;
        if (Has("Plugin.SwapPhoneHand")) Call("Plugin.SwapPhoneHand");
        else WriteSetting("Settings.PhoneRightHand", right);
    }

    public void SetPhoneAngle(float yaw, float pitch) => Set("Plugin.phoneFrameRequest", new Vector2(yaw, pitch) * Degree);

    public Vector2? PhoneShift => Get("Plugin.phoneFramePan") as Vector2?;

    public void SetPhoneShift(Vector2 shift) => Set("Plugin.phoneFramePan", shift);

    public bool? PhoneKeepsDistance => Get("Plugin.phoneLockDistance") as bool?;

    public void SetPhoneKeepsDistance(bool on) => Set("Plugin.phoneLockDistance", on);

    public bool CanResetPhoneFraming => Has("Plugin.ResetPhoneFraming");

    public void ResetPhoneFraming() => Call("Plugin.ResetPhoneFraming");
}
