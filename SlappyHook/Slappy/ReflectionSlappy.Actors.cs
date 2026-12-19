using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface.Windowing;

namespace SlappyHook.Slappy;

// clones and other characters only you can see, and "you were just lined up" for the adjust drawer
public sealed partial class ReflectionSlappy
{
    private const string A = "ActorOne.";

    public bool HasActors => Has("Plugin.actors") && Has("Plugin.ActorPicked");

    private object? ActorAt(nint who) => Items(Get("Plugin.actors")).FirstOrDefault(a => Field(a, A + "Address") is nint at && at == who);

    public bool SceneMode => InGpose || (HasActors && Items(Get("Plugin.actors")).Any());

    private Actor ReadActor(object a)
    {
        var look = Field(a, A + "Look");
        var mine = look != null && Field(look, "ActorLook.FromYou") is true;
        var stage = look != null ? Field(look, "ActorLook.Stage") as int? ?? 3 : 3;
        var who = Field(a, A + "Address") as nint? ?? 0;
        return new Actor(who, Field(a, A + "Label") as string ?? "Actor", !mine && stage == 1,
            Field(a, A + "GameTargets") is not false || Field(a, A + "Drawn") is not true, Field(a, A + "Anim") is ushort and not 0,
            Field(a, A + "TargetsYou") is true, Field(a, A + "HandsOn") is true, mine, stage == 3);
    }

    public ActorState Actors()
    {
        if (!HasActors) return ActorState.None;
        var all = Items(Get("Plugin.actors")).Select(ReadActor).ToList();
        ActorDetail? picked = null;
        if (Call("Plugin.ActorPicked") is { } p)
        {
            var one = ReadActor(p);
            var most = Get("Plugin.CrouchMost") as float? ?? 1.6f;
            picked = new ActorDetail(one, Call("Plugin.ActorLed", one.Address) is true, Field(p, A + "Offset") as Vector3? ?? Vector3.Zero,
                Field(p, A + "Turn") as float? ?? 0, (Call("Plugin.ActorCrouchNow", p) as float? ?? 0) / most * 100, Field(p, A + "Note") as string ?? "");
        }
        var said = picked is { Note.Length: > 0 } ? picked.Note : Get("Plugin.actorSaid") as string ?? "";
        return new ActorState(all, picked, said, all.Count >= (Get("Plugin.ActorsMost") as int? ?? 6), Get<bool>("Plugin.ActorControlOn"));
    }

    private bool clonesLeash;

    /// <summary>nothing in slappy says so, so ask about one that's here. not before the game lists it: slappy says yes to anyone unknown</summary>
    public bool ClonesLeash
    {
        get
        {
            if (clonesLeash || !HasActors) return clonesLeash;
            if (Items(Get("Plugin.actors")).FirstOrDefault() is { } a && Field(a, A + "Address") is nint who and not 0
                && Plugin.Objects.Any(o => o.Address == who && o.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Pc))
                clonesLeash = Call("Plugin.LeashAcceptedBy", who) is true;
            return clonesLeash;
        }
    }

    public void SpawnActor(string? file)
    {
        if (file == null) Call("Plugin.SpawnActorClone");
        else Call("Plugin.SpawnActorFromFile", file);
    }

    public void RemoveActor(nint who) => Call("Plugin.ActorRemove", who);

    public void PickActor(nint who)
    {
        if (InGpose)
        {
            // picking an actor makes it the gpose target. nobody means yourself
            var yourself = who == 0 ? (Call("Plugin.GposeSelfCopy") as Dalamud.Game.ClientState.Objects.Types.IGameObject)?.Address ?? 0 : who;
            Call("Plugin.DpsPoseTarget", yourself);
            if (who != 0) Set("Plugin.actorClicked", who);
            return;
        }
        Set("Plugin.actorClicked", who);
        Call("Plugin.GposeEditActor", who);   // its own dps settings, or yours again
        if (who != 0) Call("Plugin.ActorTargetStraight", who);
    }

    public void SetActorAnim(nint who, bool on)
    {
        if (ActorAt(who) is { } a) Call(on ? "Plugin.ActorCopyAnim" : "Plugin.ActorFreeAnim", a);
    }

    public void SetActorTargetsYou(nint who, bool on) => SetField(ActorAt(who), A + "TargetsYou", on);

    public void SetActorControls(nint who, bool on)
    {
        if (ActorAt(who) is not { } a) return;
        SetField(a, A + "HandsOn", on);
        if (!on && !Get<bool>("Plugin.handLock")) Call("Plugin.ActorHandsDrop", a);
    }

    public void RenewActorLook(nint who)
    {
        if (ActorAt(who) is { } a) Call("Plugin.ActorLookRenew", a);
    }

    public void SetActorOffset(nint who, Vector3 move, float turn)
    {
        if (ActorAt(who) is not { } a) return;
        SetField(a, A + "Offset", Vector3.Clamp(move, new Vector3(-300), new Vector3(300)));
        turn %= 360;
        SetField(a, A + "Turn", turn > 180 ? turn - 360 : turn < -180 ? turn + 360 : turn);
    }

    public void SetActorCrouch(nint who, float percent)
    {
        if (ActorAt(who) is { } a) Call("Plugin.ActorCrouchPut", a, System.Math.Clamp(percent, 0, 100) / 100 * (Get("Plugin.CrouchMost") as float? ?? 1.6f));
    }

    /// <summary>
    /// slappy opens its align drawer once you're lined up. ours hides that window, so take the wish and
    /// clear it. not while slappy's own dps window is open
    /// </summary>
    public bool TakeLinedUp()
    {
        if (!Get<bool>("Plugin.alignDrawerOpen") || Get("Plugin.dpsWindow") is Window { IsOpen: true }) return false;
        Set("Plugin.alignDrawerOpen", false);
        return true;
    }

    private object? newestDps;

    public bool TakeDpsStarted()
    {
        // slappy adds the newest last
        var newest = Items(Get("Plugin.myDps")).LastOrDefault();
        if (ReferenceEquals(newest, newestDps)) return false;
        var before = newestDps;
        newestDps = newest;
        if (newest == null || Field(newest, "MyDps.Target") is not nint who || who == selfAddress()) return false;
        // the newest ended and an older one is last again, so nothing began
        return Field(newest, "MyDps.AskedAt") is double at && (before == null || Field(before, "MyDps.AskedAt") is not double was || at >= was);
    }

    public bool LiningUpOrInDps => Get<bool>("Plugin.alignInDpsWas");
}
