using System.Numerics;

namespace SlappyHook.Slappy;

/// <summary>
/// what slappy's climax heart would show this frame, read so ours can draw it. rings are 0 to 1 of a full turn, null when not
/// shown. Cum is the cum button: none, cum or squirt
/// </summary>
public sealed record HeartView(
    bool InDps, bool Idle, bool Dim, bool Controlled, float Beat,
    float? BuildRing, float? WaitRing, float? TitsRing, float Speed,
    int Cum, bool Dirty, bool Filled, bool AnyFluid, bool Milk, bool ClimaxOn,
    float Scale, float Opacity, Vector2 At);

// the climax heart: drawn by us while we hold slappy's own off
public partial interface ISlappy
{
    /// <summary>every frame. take: ours instead of slappy's. held is the real "show the heart" we keep for slappy, null when not holding</summary>
    bool? HeartTick(bool take, bool? held);
    /// <summary>ours this frame, null when slappy draws its own or nothing is shown</summary>
    HeartView? HeartNow();
    /// <summary>true while we draw the heart instead of slappy</summary>
    bool HeartTaken { get; }
    /// <summary>"show the climax heart", the real one while we hold slappy's off</summary>
    bool ClimaxUiShown { get; }
    void SetClimaxUi(bool on);
    void HeartClick(bool inDps);
    /// <summary>slappy's little buttons: 0 cum, 2 clean up, 3 push out</summary>
    void HeartButton(int button, bool inDps);
    void HeartCleanAll();
    void HeartMilk();
    void HeartAim();
    void HeartWheel(float wheel);
    void HeartMoved(Vector2 at, bool save);
}
