using System.Collections.Generic;

namespace SlappyHook.Slappy;

/// <summary>the three spots of one character, copied. slappy's own objects, so only slappy reads them</summary>
public sealed record HoleSnapshot(object?[] Holes);

// configure holes. a place is slappy's spot index: 0 pussy, 1 ass, 2 mouth. parts are DpsHole's fields, in its units
public partial interface ISlappy
{
    /// <summary>everything the section needs, else it shows the button to slappy's window</summary>
    bool HolesHere { get; }
    /// <summary>slappy has no spots for a lalafell outside gpose</summary>
    bool HoleLalafell { get; }
    nint HoleActor { get; }
    /// <summary>-1 when not picking</summary>
    int HolePicking { get; }
    /// <summary>-1 stops it</summary>
    void HolePick(int place);
    /// <summary>its markers this frame</summary>
    void HoleShow(int place);
    bool HoleInUse(int place);
    float HoleSeeThrough { get; set; }
    void HoleSeeThroughApply();
    void HoleSeeThroughOff();
    bool HoleSeeThroughOn { get; }
    float HoleValue(int place, string part, int axis);
    float? HoleDefault(int place, string part, int axis);
    void SetHoleValue(int place, string part, int axis, float value);
    bool HoleIsDefault(int place);
    void ResetHole(int place);
    HoleSnapshot? TakeHoles();
    void PutHoles(HoleSnapshot snapshot);
    IReadOnlyList<string>? HolePresets();
    int HolePresetPicked { get; }
    void LoadHolePreset(int index);
    void SaveHolePreset(string name);
    void DeleteHolePreset(int index);
}
