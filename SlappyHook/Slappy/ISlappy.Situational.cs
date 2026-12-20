using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Slappy;

// the small windows' part

/// <summary>Handle is null for the leather's own colour</summary>
public sealed record LeashLook(string Type, string Metal, Vector3? Handle);

/// <summary>side 0 left, 1 right. slot 0 to 2</summary>
public sealed record LeashPlace(Person Who, int Side, int Slot, bool Balloon, float Length, bool Asking, bool ClipMoved, LeashLook Look)
{
    /// <summary>slappy's own line, not for the windows</summary>
    internal object? Line { get; init; }
}

/// <summary>slot 0 to 3. Style is slappy's index</summary>
public sealed record CarryPlace(Person Who, int Slot, int Style, bool Asking)
{
    internal object? One { get; init; }
}

/// <summary>Mine: your hand holds theirs. BothHands: they're in your other hand too. Style is -1 if unknown</summary>
public sealed record HandPlace(int Side, Person Who, bool Mine, bool Asking, bool Facing, int Style, bool Paused, bool BothHands);

public sealed record DangleStyle(string Name, string Tip);

public partial interface ISlappy
{
    IReadOnlyList<LeashPlace> LeashPlaces();
    /// <summary>in your hands, not clipped on anyone</summary>
    bool LeashInHand { get; }
    IReadOnlyList<(string Id, string Name)> LeashTypes();
    IReadOnlyList<(string Id, string Name, Vector3 Colour)> LeashMetals();
    IReadOnlyList<(string Name, Vector3? Colour)> HandleColours();
    /// <summary>for the next leash you equip</summary>
    LeashLook NextLook { get; }
    void SetNextLook(LeashLook look);
    /// <summary>the leash in your hands takes the picked look. slappy only does this while its own window is open</summary>
    void SyncHandLook();
    string HandLookDiagnosis();
    void SetLook(LeashPlace place, LeashLook look);
    void Equip();
    void Unequip();
    void Yank(LeashPlace place);
    /// <summary>back into your hand</summary>
    void Unclip(LeashPlace place);
    /// <summary>off and into your pocket</summary>
    void PutAway(LeashPlace place);
    void ClipBack(LeashPlace place);
    /// <summary>swaps if someone's already there</summary>
    void MoveLeash(LeashPlace place, int side, int slot);
    /// <summary>0.1 (free), or 0.3 to 1</summary>
    void SetLength(LeashPlace place, float length);
    /// <summary>makes everyone walk to their place again</summary>
    void Relocate();

    IReadOnlyList<CarryPlace> CarryPlaces();
    /// <summary>in slappy's menu order</summary>
    IReadOnlyList<int> CarryStyleOrder();
    /// <summary>false: these two can't be posed in it</summary>
    bool CarryStyleOk(int style, nint carried);
    string? CarryStyleName(int style);
    void PickUp(int slot);
    void PutDown(CarryPlace place);
    void PutEveryoneDown();
    void SetCarryStyle(CarryPlace place, int style);
    /// <summary>metres and degrees, for this place and style</summary>
    (Vector3 Move, Vector3 Turn)? CarryPosition(CarryPlace place);
    void SetCarryPosition(CarryPlace place, Vector3 move, Vector3 turn, bool save);

    // left and right hand, null if free
    HandPlace?[] HandPlaces();
    int HoldStyleCount(bool facing);
    string? HoldStyleName(bool facing, int index);
    void TakeHand(int side);
    void LetGo(HandPlace place);
    void SwapHands();
    void SetHoldStyle(HandPlace place, bool facing, int index);
    /// <summary>X left/right, Y back/forward in metres</summary>
    Vector2 HoldPosition(HandPlace place);
    (float Min, float Max) HoldRangeX(HandPlace place);
    void SetHoldPosition(HandPlace place, Vector2 value, bool save);
    /// <summary>they also hold hands with someone else. swapping works then even if they hold yours</summary>
    bool InChain(HandPlace place);

    IReadOnlyList<DangleStyle> DangleStyles();

    // slappy's "set my lips" is running
    bool LipsPicking { get; }
    void ToggleLipsPicking();
}
