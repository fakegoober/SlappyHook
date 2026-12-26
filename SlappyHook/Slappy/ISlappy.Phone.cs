using System.Numerics;

namespace SlappyHook.Slappy;

/// <summary>where the phone looks from, in degrees. Yaw goes up to your left, Left to Up are how far it can go</summary>
public sealed record PhoneAngle(float Yaw, float Pitch, float Left, float Right, float Down, float Up);

// the phone (Phone.cs, PhoneFraming.cs, PhoneToolbar.cs, SelfieStick.cs). its plain settings go through GetSetting
public partial interface ISlappy
{
    /// <summary>0 selfie, 1 back, 2 me, -1 if this slappy can't tell</summary>
    int PhoneCam { get; }
    void SetPhoneCam(int cam);

    /// <summary>in metres</summary>
    (float Least, float Most) PhoneStickRange { get; }
    void SetPhoneStick(bool on);
    void SetPhoneStickLength(float metres);
    /// <summary>saves the stick once the slider is let go, as slappy's own does</summary>
    void SavePhoneStick();

    /// <summary>0 bent to 1 stretched, null if missing. on the stick it's 1</summary>
    float? PhoneArm { get; }
    void SetPhoneArm(float share);

    /// <summary>1 is the view it comes out with, null if missing</summary>
    float? PhoneZoom { get; }
    (float Least, float Most) PhoneZoomRange { get; }
    void SetPhoneZoom(float zoom);

    /// <summary>slappy couldn't make its light</summary>
    bool PhoneLightFailed { get; }

    /// <summary>null if missing</summary>
    PhoneAngle? PhoneAngle();
    void SetPhoneAngle(float yaw, float pitch);

    void SetPhoneRightHand(bool right);

    /// <summary>right and up in metres, null if missing</summary>
    Vector2? PhoneShift { get; }
    void SetPhoneShift(Vector2 shift);

    /// <summary>null if missing</summary>
    bool? PhoneKeepsDistance { get; }
    void SetPhoneKeepsDistance(bool on);

    /// <summary>the text on the shot, null if missing. on: you type it on the shot</summary>
    bool? PhoneText { get; }
    void SetPhoneText(bool on);

    /// <summary>slappy's list of people around, null if missing</summary>
    bool? PhoneCrowd { get; }
    void SetPhoneCrowd(bool open);

    bool CanTakePhonePhoto { get; }
    void TakePhonePhoto();

    bool CanResetPhoneFraming { get; }
    void ResetPhoneFraming();
}
