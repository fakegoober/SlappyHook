using System.Collections.Generic;
using System.Numerics;
using Dalamud.Interface;

namespace SlappyHook.Slappy;

/// <summary>one of slappy's idle faces. lips: 0 closed, 1 shows teeth, 2 parted</summary>
public sealed record IdleFaceLook(int Id, string Name, FontAwesomeIcon Icon, int Lips, bool Everyday);

/// <summary>your raised hand sign. kind is slappy's id, 0 for none. sides: 1 left, 2 right, 3 both</summary>
public sealed record SignPose(int Kind, int Sides, bool Animate, float Height, float Width, float Reach, float Tilt, bool Face, bool Tongue);

// idle faces and hand signs (0.1.1660)
public partial interface ISlappy
{
    /// <summary>empty when this slappy has none</summary>
    IReadOnlyList<IdleFaceLook> IdleFaces();

    bool HasSigns { get; }
    /// <summary>false for signs slappy hasn't finished and only shows its developer</summary>
    bool SignShown(int kind);
    /// <summary>by id, empty for ones slappy retired</summary>
    string[] SignNames { get; }
    SignPose? Sign();
    void SetSign(SignPose pose);
    /// <summary>suggestive signs: only on a body slappy can pose them on</summary>
    bool SignSuggestiveAllowed { get; }
    bool HasSignEdit(int kind);
    void ResetSignEdit(int kind);
    /// <summary>hands down and the sign's position reset</summary>
    void LowerSign();
    /// <summary>the Point sign can be aimed (0.1.1700)</summary>
    bool HasPointAim { get; }
    /// <summary>0 ahead, 1 your target, 2 the picked spot</summary>
    int PointMode { get; }
    /// <summary>also ends the picking</summary>
    void SetPointMode(int mode);
    /// <summary>waiting for a click on the ground. slappy's own window shares it</summary>
    bool PointPicking { get; }
    void SetPointPicking(bool on);
    void PointAt(Vector3 spot);
    /// <summary>there's something to point at right now</summary>
    bool PointAimed { get; }
    /// <summary>no idle face, its settings back to default</summary>
    void StopIdleFace();
}
