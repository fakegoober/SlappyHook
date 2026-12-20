using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Slappy;

// gpose: what two characters can do besides a dps, and slappy's own section resets

/// <summary>posed between two characters in gpose</summary>
public enum SceneKind { Carry, Hold, Balloon }

/// <summary>From carries, holds the hand or holds the string. Style: carry style or hold style, -1 none</summary>
public sealed record SceneLink(SceneKind Kind, nint From, nint To, int Style);

public partial interface ISlappy
{
    /// <summary>false if this slappy can't pose it</summary>
    bool CanScene(SceneKind kind);
    IReadOnlyList<SceneLink> SceneLinks(SceneKind kind);
    /// <summary>from carries, holds or holds the string of to</summary>
    void AddScene(SceneKind kind, nint from, nint to);
    void RemoveScene(SceneLink link);
    void SetSceneStyle(SceneLink link, int style);
    /// <summary>carry only: metres and degrees, null if it can't be read</summary>
    (Vector3 Move, Vector3 Turn)? ScenePosition(SceneLink link);
    void SetScenePosition(SceneLink link, Vector3 move, Vector3 turn);

    /// <summary>fingers and rimjobs can be posed</summary>
    bool CanPoseKinds { get; }
    /// <summary>handOwner's hand on other. side 0 left, kind 0 a stroke, 1 in the pussy, 2 in the ass</summary>
    void AddPoseHand(nint handOwner, nint other, int side, int kind);
    /// <summary>mouth licks other's ass</summary>
    void AddPoseRim(nint mouth, nint other);

    /// <summary>slappy's own section number. false if this slappy has no reset for it</summary>
    bool SectionResets(int index);
    bool SectionIsDefault(int index);
    /// <summary>everything in it back to slappy's defaults, then saved</summary>
    void ResetSection(int index);
}
