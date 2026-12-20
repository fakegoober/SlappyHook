using System;
using System.Collections.Generic;
using System.Numerics;

namespace SlappyHook.Slappy;

// the settings tab's part

/// <summary>Name is what unticking is remembered by</summary>
public sealed record Toy(string Name, string Shown, int Motors, bool Strokes = false, bool LevelMotors = false, bool OtherMotors = false);

/// <summary>which of the toys page's rows one toy buzzes with. Strokes: a stroker follows the depth</summary>
public sealed record ToyRoutes(bool Impacts, bool Depth, bool Slaps, bool Remote, bool Strokes);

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
    /// <summary>null on a slappy without them</summary>
    ToyRoutes? ToyRouteOf(string name);

    /// <summary>a pair's own sounds, apart from their list's</summary>
    bool PairMuteHere { get; }
    /// <summary>null: the list's setting. Key: the sync uid of a code pair, the character of an auto pair</summary>
    bool? PairMuted(string key);
    bool PairListMuted(bool auto, bool configured);
    void SetPairMuted(string key, bool? muted, string? autoName);
    (string Key, bool Auto)? PairWindowTarget(object window);

    bool RemoteToyHere { get; }
    /// <summary>null with nobody to put it on</summary>
    RemoteTarget? RemoteToyTarget();
    /// <summary>null while it's off</summary>
    RemoteToyNow? RemoteToy();
    void RemoteToyStart();
    void RemoteToyStop();
    RemoteKnobs RemoteToyKnobs();
    void SetRemoteToyKnobs(RemoteKnobs knobs);
    void RemoteToyBurst(bool held);
    /// <summary>your toys shown on you, nothing buzzing</summary>
    bool RemoteToyPreview { get; set; }
    void SetToyRoute(string name, ToyRoutes route);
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

    /// <summary>slappy's expression style ids, in the order of its ExprStyleNames after "Automatic". null on an older slappy</summary>
    IReadOnlyList<int>? FaceStyleIds();
    int AhegaoStyle { get; }
    /// <summary>the drool spot picker can be reached</summary>
    bool DroolHere { get; }
    /// <summary>-1 not picking, 0 the lip, 1 the tongue</summary>
    int DroolPicking { get; }
    void PickDrool(int what);
    /// <summary>every frame the picker is on screen, or slappy drops the pick</summary>
    void DroolShown();
    bool DroolLalafell { get; }

    /// <summary>this slappy has chastity cages</summary>
    bool CagesHere { get; }
    /// <summary>glamourer's slot numbers and slappy's names</summary>
    IReadOnlyList<(int Slot, string Name)> CageSlots();
    /// <summary>yours, in slappy's order. null on an older slappy</summary>
    IReadOnlyList<Cage>? Cages();
    void AddCage();
    void RemoveCage(int index);
    void SetCageOn(int index, bool on);
    void SetCageSlot(int index, int slot);
    void SetCagePiece(int index, uint item);
    /// <summary>takes what you wear on its body part now</summary>
    void CageFromWorn(int index);
    void SetCagePlace(int index, Vector3 hole, float pitch, float yaw, Vector3 drip);
    /// <summary>in the world, on you as you stand now</summary>
    (Vector3 Hole, Vector3 Way, Vector3? Drip)? CagePoints(int index);
}

/// <summary>
/// a piece set up as a chastity cage. NoModel and Invisible: the piece can't be one. Hole is cm off the hips (left, up, forward),
/// Pitch down and Yaw left in degrees, Drip cm off the hole
/// </summary>
public sealed record Cage(bool On, string Name, int Slot, uint Item, bool NoModel, bool Invisible, Vector3 Hole, float Pitch, float Yaw, Vector3 Drip, bool Worn);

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
