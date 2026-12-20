using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SlappyHook.Slappy;

/// <summary>gpose carries, held hands and balloons (GposeActions.cs), posed fingers and rimjobs, and section resets</summary>
public sealed partial class ReflectionSlappy
{
    public bool CanScene(SceneKind kind) => kind switch
    {
        SceneKind.Carry => Has("Plugin.SceneCarryAdd") && Has("Plugin.sceneCarries"),
        SceneKind.Hold => Has("Plugin.GposeHandHold") && Has("Plugin.GposeHandHolds"),
        _ => Has("Plugin.GposeLeashAdd") && Has("Plugin.GposeLeashRemove"),
    };

    public IReadOnlyList<SceneLink> SceneLinks(SceneKind kind)
    {
        var list = new List<SceneLink>();
        if (!InGpose || !CanScene(kind)) return list;
        switch (kind)
        {
            case SceneKind.Carry:
                foreach (var sc in Items(Get("Plugin.sceneCarries")))
                {
                    var one = Field(sc, "SceneCarry.One");
                    list.Add(new SceneLink(kind, Field(sc, "SceneCarry.Carrier") as nint? ?? 0, Field(one, "CarryOne.Target") as nint? ?? 0,
                        Field(one, "CarryOne.Kind") as int? ?? 0));
                }
                break;
            case SceneKind.Hold:
                foreach (var t in Items(Call("Plugin.GposeHandHolds")))
                {
                    nint from = Field(t, "Tuple.Item1") as nint? ?? 0, to = Field(t, "Tuple.Item2") as nint? ?? 0;
                    list.Add(new SceneLink(kind, from, to, Call("Plugin.SceneHoldPick", from, to) as int? ?? 0));
                }
                break;
            default:
                foreach (var p in Items(Get("Plugin.poseLeashes")))
                {
                    var line = Field(p, "Tuple.Item2");
                    if (Field(line, "LeashLine.Balloon") is true)
                        list.Add(new SceneLink(kind, Field(p, "Tuple.Item1") as nint? ?? 0, Field(line, "LeashLine.Actor") as nint? ?? 0, -1));
                }
                break;
        }
        return list;
    }

    public void AddScene(SceneKind kind, nint from, nint to)
    {
        if (from == 0 || to == 0 || from == to) return;
        switch (kind)
        {
            case SceneKind.Carry: Call("Plugin.SceneCarryAdd", from, to); break;
            case SceneKind.Hold: Call("Plugin.GposeHandHold", from, to); break;
            default: Call("Plugin.GposeLeashAdd", from, to, true); break;
        }
    }

    public void RemoveScene(SceneLink link)
    {
        switch (link.Kind)
        {
            case SceneKind.Carry: Call("Plugin.SceneCarryRemove", link.From, link.To); break;
            case SceneKind.Hold:
                // as slappy's own row: the hand lets go
                foreach (var t in Items(Call("Plugin.GposeHandHolds")))
                    if (Field(t, "Tuple.Item1") as nint? == link.From && Field(t, "Tuple.Item2") as nint? == link.To)
                        SetField(Field(t, "Tuple.Item3"), "HandHold.Releasing", true);
                break;
            default: Call("Plugin.GposeLeashRemove", link.From, link.To); break;
        }
    }

    private object? SceneCarryOf(SceneLink link) =>
        Items(Get("Plugin.sceneCarries")).FirstOrDefault(sc => Field(sc, "SceneCarry.Carrier") as nint? == link.From &&
            Field(Field(sc, "SceneCarry.One"), "CarryOne.Target") as nint? == link.To);

    public void SetSceneStyle(SceneLink link, int style)
    {
        if (link.Kind == SceneKind.Carry) SetField(Field(SceneCarryOf(link), "SceneCarry.One"), "CarryOne.Kind", style);
        else if (link.Kind == SceneKind.Hold) Call("Plugin.SceneHoldPickSet", link.From, link.To, style);
    }

    public (Vector3 Move, Vector3 Turn)? ScenePosition(SceneLink link)
    {
        if (link.Kind != SceneKind.Carry || SceneCarryOf(link) is not { } sc) return null;
        return Field(sc, "SceneCarry.Nudge") is Vector3 move && Field(sc, "SceneCarry.Turn") is Vector3 turn ? (move, turn) : null;
    }

    public void SetScenePosition(SceneLink link, Vector3 move, Vector3 turn)
    {
        if (link.Kind != SceneKind.Carry || SceneCarryOf(link) is not { } sc) return;
        SetField(sc, "SceneCarry.Nudge", move);
        SetField(sc, "SceneCarry.Turn", turn);
    }

    public bool CanPoseKinds => Has("Plugin.DpsPoseAddHand") && Has("Plugin.DpsPoseAddRim");

    // slappy keeps a hand as (touched, hand owner) and a mouth as (licked, mouth), as dpsPose has them
    public void AddPoseHand(nint handOwner, nint other, int side, int kind) => Call("Plugin.DpsPoseAddHand", handOwner, other, side, kind);

    public void AddPoseRim(nint mouth, nint other) => Call("Plugin.DpsPoseAddRim", mouth, other);

    /// <summary>0 as it comes, 1 in the pussy, 2 in the ass (a mouth: a rimjob)</summary>
    private int PoseKindOf(nint giver, nint receiver, int place)
    {
        if (Get("Plugin.dpsPoseKinds") is not IDictionary kinds) return 0;
        try { return kinds[(giver, receiver, place)] as int? ?? 0; }
        catch (Exception e) { Fail("Plugin.dpsPoseKinds", e); return 0; }
    }

    public bool SectionResets(int index) => Call("Plugin.DpsSectionHasReset", index) is true;

    public bool SectionIsDefault(int index) => WithRealClimaxUi(() => Call("Plugin.DpsSectionIsDefault", index)) is not false;

    public void ResetSection(int index)
    {
        if (!SectionResets(index)) return;
        WithRealClimaxUi(() => Call("Plugin.DpsSectionReset", index));
        Call("Plugin.Save");
        AfterEditingWrite(false);
    }
}
