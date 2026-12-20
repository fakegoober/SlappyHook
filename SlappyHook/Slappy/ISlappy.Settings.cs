using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Slappy;

// the settings tab's part

/// <summary>Name is what unticking is remembered by</summary>
public sealed record Toy(string Name, string Shown, int Motors);

public sealed record ToyState(bool Running, bool Connected, string Status, IReadOnlyList<Toy> Toys);

public sealed record Job(uint Id, string Short, string Name);

/// <summary>Part is slappy's spot index, Inside the depth in metres if known. Kind: 0 as it comes, 1 in the pussy, 2 in the ass (a mouth: a rimjob)</summary>
public sealed record PosePair(int Index, nint Giver, nint Receiver, int Place, float? Inside, int Kind = 0);

/// <summary>Length is 0.1 to 1. Moved: the clip was put somewhere else</summary>
public sealed record PoseLeash(int Index, nint Holder, nint Leashed, int Side, float Length, LeashLook Look, bool Moved);

/// <summary>what slappy wanted its settings window to show</summary>
public enum SettingsAsk { None, General, Keys, Dps }

public partial interface ISlappy
{
    /// <summary>runs "/slappy " + args</summary>
    void RunSlappy(string args);

    // also sets slappy's live quiet switch
    void SetChatMuted(bool muted);

    // off also drops the connection
    void SetSync(bool on);
    void SetAutoPair(bool on);
    IReadOnlyList<string> SyncPluginsFound();
    /// <summary>null before connecting</summary>
    string? SyncCode { get; }
    string SyncProblem { get; }
    // slappy switched part of itself off and says why, empty while all is well
    string HookProblem { get; }
    string WalkProblem { get; }

    // "Alt + K", or "Not set" for 0
    string KeyLabel(int combo);
    /// <summary>slappy's own numbers, 0 for none</summary>
    int CapturingKey { get; }
    int CaptureSoFar { get; }
    void StartCapture(int which);
    /// <summary>
    /// slappy's guard after setting a mouse button only counts down while it waits for a key. without this
    /// it can stay up and refuse every later try
    /// </summary>
    void CaptureGuardTick();
    bool CaptureRefused { get; }
    void CancelCapture();
    /// <summary>slappy's own capture step, once a frame. it saves the key when done</summary>
    void CaptureTick();
    IReadOnlyList<Job> Jobs();

    ToyState Toys();
    /// <summary>off also stops the toys</summary>
    void SetToysOn(bool on);
    void FindToys();
    void BuzzOnce();
    void StopAllToys();
    void SetToyOn(string name, bool on);
    string DefaultToysUrl { get; }

    void ResetStats();

    // -1 none, 0 erect, 1 flaccid
    int PenisMode { get; }
    /// <summary>2 milk, 1 pussy, 0 not picking</summary>
    int FluidPicking { get; set; }
    void DrawFluidSpots();
    bool TipPicking { get; }
    void ToggleTipPicking();
    /// <summary>call while slappy's penis settings are on screen, it shows the markers then</summary>
    void PenisSettingsShown();
    Vector3 DefaultPenisTip { get; }

    int CumKept { get; }
    void CleanUpCum();

    // -1 for nowhere
    int TestToyInto { get; }
    /// <summary>cm and degrees. place: 0 pussy, 1 ass, 2 mouth, 3 hands</summary>
    (Vector3 Move, Vector3 Turn) TestToyPosition(int place);
    void SetTestToyPosition(int place, Vector3 move, Vector3 turn);

    IReadOnlyList<Person> PoseCharacters();
    IReadOnlyList<PosePair> Poses();
    void AddPose(nint giver, nint receiver, int place);
    void RemovePose(int index);
    void ClearPoses();
    void PoseTarget(nint actor);
    /// <summary>0 is you</summary>
    nint PoseEditing { get; }
    void SetPoseEditing(nint actor);
    /// <summary>a fresh copy of your settings for that character</summary>
    void PoseUseMine(nint actor);
    /// <summary>slappy only does this while its own dps window draws</summary>
    void FollowPoseTarget();

    // your hands keep holding after you let go of the mouse
    bool HandLock { get; }
    void SetHandLock(bool on);
    bool NotesMoving { get; }
    void SetNotesMoving(bool on);
    /// <summary>gpose only, not saved</summary>
    bool PoseCrouch { get; }
    void SetPoseCrouch(bool on);
    bool PoseHandHolds(int side);
    bool PoseKissing { get; }
    /// <summary>0 left hand, 1 right hand, 2 kiss, 3 everything</summary>
    void PoseLetGo(int what);
    /// <summary>characters whose grabs are kept while you pose someone else</summary>
    IReadOnlyList<Person> PoseHolders();
    void PoseLetGoOf(nint actor);
    /// <summary>a brio .pose file, written at the end of the frame</summary>
    void ExportPose(nint actor);
    string PoseExportSaid { get; }
    string? PosesFolder { get; }

    // clones and other characters only you can see
    bool HasActors { get; }
    /// <summary>your clones can be leashed. known once one is there</summary>
    bool ClonesLeash { get; }
    /// <summary>in gpose or with actors about, every character can have its own dps settings</summary>
    bool SceneMode { get; }
    ActorState Actors();
    /// <summary>a clone of you (null), or a look from an mcdf file</summary>
    void SpawnActor(string? file);
    void RemoveActor(nint who);
    /// <summary>0 picks nobody</summary>
    void PickActor(nint who);
    void SetActorAnim(nint who, bool on);
    void SetActorTargetsYou(nint who, bool on);
    void SetActorControls(nint who, bool on);
    void RenewActorLook(nint who);
    /// <summary>X left, Y up, Z forward in cm, the turn in degrees</summary>
    void SetActorOffset(nint who, Vector3 move, float turn);
    void SetActorCrouch(nint who, float percent);

    // true once after slappy lined you up
    bool TakeLinedUp();
    bool LiningUpOrInDps { get; }
    /// <summary>true once after a dps of yours began</summary>
    bool TakeDpsStarted();

    IReadOnlyList<PoseLeash> PoseLeashes();
    void AddPoseLeash(nint holder, nint leashed, int side, LeashLook look);
    void RemovePoseLeash(PoseLeash leash);
    void SetPoseLeashSide(PoseLeash leash, int side);
    void ClipBackPoseLeash(PoseLeash leash);
    /// <summary>that one leash's own, as slappy's rows</summary>
    void SetPoseLeashLength(PoseLeash leash, float length);
    /// <summary>added again with the look, as slappy does (it keeps its length)</summary>
    void SetPoseLeashLook(PoseLeash leash, LeashLook look);

    // read once, then cleared
    SettingsAsk TakeSettingsAsk();
}

/// <summary>Reading: its file is still loading</summary>
public sealed record Actor(nint Address, string Name, bool Reading, bool CanTarget, bool Posed, bool TargetsYou, bool Controls, bool CopyOfYou, bool LookReady);

/// <summary>Led: held, leashed or carried, so it can't be moved. Crouch is 0 to 100</summary>
public sealed record ActorDetail(Actor One, bool Led, Vector3 Move, float Turn, float Crouch, string Note)
{
    /// <summary>the turn goes last, same as <see cref="ISlappy.Adjust"/></summary>
    public Vector4 Shift => new(Move, Turn);
}

public sealed record ActorState(IReadOnlyList<Actor> All, ActorDetail? Picked, string Said, bool Full, bool Controlling)
{
    public static readonly ActorState None = new(Array.Empty<Actor>(), null, "", false, false);
}
