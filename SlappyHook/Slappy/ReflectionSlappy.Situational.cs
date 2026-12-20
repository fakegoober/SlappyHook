using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;

namespace SlappyHook.Slappy;

// the small windows. each call does what slappy's own window does
public sealed partial class ReflectionSlappy
{
    private nint Me => selfAddress();

    private void SetField(object? o, string key, object? value)
    {
        if (o == null) return;
        Field(o, key);   // looks it up and caches it
        if (!objectFields.TryGetValue((o.GetType(), key), out var f) || f == null) return;
        try { f.SetValue(o, value); }
        catch (Exception e) { Fail(key, e); }
    }

    private object? Setting(string field) => GetSetting(field, main: true);

    private LeashLook LookOf(string skin) => new(
        Call("Plugin.TypePart", skin) as string ?? "chain",
        Call("Plugin.SkinPart", skin) as string ?? "classic",
        Call("Plugin.HandlePart", skin) as Vector3?);

    private string? SkinOf(LeashLook look) =>
        Call("Plugin.LookKey", look.Type, look.Metal, look.Handle) is string key ? Call("Plugin.KnownSkin", key) as string ?? key : null;

    public IReadOnlyList<LeashPlace> LeashPlaces()
    {
        var list = new List<LeashPlace>();
        if (inst == null) return list;
        foreach (var l in Items(Get("Plugin.leashLines")))
        {
            var actor = Field(l, "LeashLine.Actor") as nint? ?? 0;
            var skin = Field(l, "LeashLine.Skin") as string ?? "classic";
            list.Add(new LeashPlace(
                PersonOf(actor) ?? new Person(0, "Someone"),
                Field(l, "LeashLine.Side") as int? ?? 0,
                Field(l, "LeashLine.Slot") as int? ?? 0,
                Field(l, "LeashLine.Balloon") is true,
                Field(l, "LeashLine.Length") as float? ?? 1f,
                Call("Plugin.LeashAcceptedBy", actor) is false,
                Field(l, "LeashLine.SpotRest") != null,
                LookOf(skin)) { Line = l });
        }
        return list;
    }

    public bool LeashInHand => Get<bool>("Plugin.leashCarry");

    public IReadOnlyList<(string Id, string Name)> LeashTypes() =>
        Get("Plugin.LeashTypes") is (string, string)[] t ? t : Array.Empty<(string, string)>();

    public IReadOnlyList<(string Id, string Name, Vector3 Colour)> LeashMetals() =>
        Get("Plugin.LeashSkins") is (string, string, Vector3)[] m ? m : Array.Empty<(string, string, Vector3)>();

    public IReadOnlyList<(string Name, Vector3? Colour)> HandleColours() =>
        Get("Plugin.HandleColors") is (string, Vector3?)[] h ? h : Array.Empty<(string, Vector3?)>();

    public LeashLook NextLook
    {
        get
        {
            var type = Call("Plugin.KnownType", Setting("LeashType") as string) as string ?? "chain";
            var metal = Call("Plugin.SkinPart", Call("Plugin.KnownSkin", Setting("LeashSkin") as string) as string ?? "classic") as string ?? "classic";
            return new LeashLook(type, metal, Setting("LeashHandleColor") as Vector3?);
        }
    }

    public void SetNextLook(LeashLook look)
    {
        var was = NextLook;
        if (look.Type != was.Type) SetSetting("LeashType", look.Type, main: true);
        if (look.Metal != was.Metal) SetSetting("LeashSkin", look.Metal, main: true);
        if (look.Handle != was.Handle) SetNullableSetting("LeashHandleColor", look.Handle);
        // the leash in your hands changes right away, like in slappy
        if (LeashInHand && Call("Plugin.PickedLook") is string picked) Set("Plugin.leashCarrySkin", picked);
    }

    /// <summary>why the leash in your hands looks the way it does, for the self test's log</summary>
    public string HandLookDiagnosis()
    {
        try
        {
            var t = inst?.GetType();
            var failed = t?.GetField("leashSkinsFailed", All)?.GetValue(inst) as System.Collections.IEnumerable;
            var list = failed == null ? "?" : string.Join(", ", failed.Cast<object>());
            object? F(string n) => t?.GetField(n, All)?.GetValue(inst) ?? t?.GetProperty(n, All)?.GetValue(inst);
            var made = F("leashSkinCollections") as System.Collections.ICollection;
            return $"in hand {LeashInHand}, carry skin {Get<string>("Plugin.leashCarrySkin")}, picked {Call("Plugin.PickedLook")}, failed skins [{list}], " +
                   $"mod for all {F("leashModAll")}, files ready {F("leashFilesReady")}, own failed {F("LeashOwnFailed")}, skins made {made?.Count}";
        }
        catch (Exception e) { return "diagnosis failed: " + e.Message; }
    }

    public void SyncHandLook()
    {
        if (!LeashInHand || Call("Plugin.PickedLook") is not string picked) return;
        if (Get<string>("Plugin.leashCarrySkin") == picked) return;
        Plugin.Log.Debug($"Leash in hand: {Get<string>("Plugin.leashCarrySkin")} -> {picked}");
        Set("Plugin.leashCarrySkin", picked);
    }

    private void SetNullableSetting(string field, Vector3? value)
    {
        var cfg = MainConfig;
        if (cfg == null) return;
        try
        {
            cfg.GetType().GetField(field, All)?.SetValue(cfg, value);
            Call("Plugin.Save");
        }
        catch (Exception e) { Fail("Settings." + field, e); }
    }

    public void SetLook(LeashPlace place, LeashLook look)
    {
        // a balloon keeps its own string
        if (place.Balloon) look = look with { Type = place.Look.Type };
        if (SkinOf(look) is { } skin) SetField(place.Line, "LeashLine.Skin", skin);
    }

    public void Equip() => Call("Plugin.ToggleLeash", Setting("LeashSkin") as string);

    public void Unequip()
    {
        if (LeashInHand) Call("Plugin.ToggleLeash", (string?)null);
    }

    public void Yank(LeashPlace place) => Call("Plugin.TriggerYank", Me, place.Who.Actor);

    public void Unclip(LeashPlace place) => Call("Plugin.UnclipLeash", place.Who.Actor);

    public void PutAway(LeashPlace place)
    {
        if (place.Line != null) Call("Plugin.TakeLeashOff", place.Line, false);
    }

    public void ClipBack(LeashPlace place)
    {
        SetField(place.Line, "LeashLine.SpotRest", null);
        SetField(place.Line, "LeashLine.SpotOut", 0f);
    }

    public void MoveLeash(LeashPlace place, int side, int slot)
    {
        if (place.Line != null) Call("Plugin.MoveLeash", place.Line, side, slot);
    }

    private bool LeashFree => Setting("LeashMode") as int? == 2;

    public void SetLength(LeashPlace place, float length)
    {
        var free = LeashFree;
        SetField(place.Line, "LeashLine.Length", Math.Clamp(length, free ? 0.1f : 0.3f, 1f));
        if (!free) SetField(place.Line, "LeashLine.Relocating", true);
    }

    public void Relocate()
    {
        foreach (var l in Items(Get("Plugin.leashLines"))) SetField(l, "LeashLine.Relocating", true);
    }

    /// <summary>slappy can only free you from everyone at once. this does the same for one holder</summary>
    private bool SlipOff(string uid)
    {
        if (!Has("Plugin.leashOnce") || !Has("Plugin.leashSlipped") || !Has("Plugin.leashDenied") || !Has("RemotePlayer.Uid")) return false;
        var me = Me;
        var found = false;
        var stillOn = false;
        foreach (var r in Remotes())
        {
            var lines = Field(r, "RemotePlayer.LeashLines") as IList;
            if (Field(r, "RemotePlayer.Uid") as string != uid)
            {
                if (lines != null && Items(lines).Any(l => Field(l, "LeashLine.Actor") as nint? == me)) stillOn = true;
                continue;
            }
            found = true;
            if (lines == null) continue;
            if (Activator.CreateInstance(lines.GetType()) is not IList kept) return false;
            foreach (var l in Items(lines))
                if (Field(l, "LeashLine.Actor") as nint? != me) kept.Add(l);
            SetField(r, "RemotePlayer.LeashLines", kept);
        }
        if (!found) return false;
        var until = DateTime.UtcNow.AddSeconds(30);
        (Get("Plugin.leashOnce") as HashSet<string>)?.Remove(uid);
        if (Get("Plugin.leashSlipped") is Dictionary<string, DateTime> slipped) slipped[uid] = until;
        if (Get("Plugin.leashDenied") is Dictionary<string, DateTime> denied) denied[uid] = until;
        if (!stillOn)
        {
            Set("Plugin.leashedByPair", false);
            Set("Plugin.onPairLeash", false);
        }
        return true;
    }

    /// <summary>gets you down from one carrier</summary>
    private bool GetDown()
    {
        var carrier = Get<nint>("Plugin.carriedByOwner");
        if (carrier == 0 || Call("Plugin.RemoteFor", carrier) is not { } remote || Field(remote, "RemotePlayer.Uid") is not string uid) return false;
        if (Get("Plugin.carryDenied") is not Dictionary<string, DateTime> denied || Get("Plugin.carryOnce") is not HashSet<string> once) return false;
        denied[uid] = DateTime.UtcNow.AddSeconds(20);
        once.Remove(uid);
        return true;
    }

    public IReadOnlyList<CarryPlace> CarryPlaces()
    {
        var list = new List<CarryPlace>();
        foreach (var c in Items(Get("Plugin.carries")))
        {
            var target = Field(c, "CarryOne.Target") as nint? ?? 0;
            var name = Field(c, "CarryOne.Name") as string;
            list.Add(new CarryPlace(new Person(target, string.IsNullOrEmpty(name) ? NameOf(target) : name),
                Field(c, "CarryOne.Slot") as int? ?? 0, Field(c, "CarryOne.Kind") as int? ?? 0, Field(c, "CarryOne.On") is false) { One = c });
        }
        return list;
    }

    public bool CarryStyleOk(int style, nint carried) => !Has("Plugin.CarryKindOk") || Call("Plugin.CarryKindOk", style, selfAddress(), carried) is not false;

    public IReadOnlyList<int> CarryStyleOrder() => Get("CarryData.Order") as int[] ?? Array.Empty<int>();

    public string? CarryStyleName(int style) =>
        Get("CarryData.Names") is string[] names && style >= 0 && style < names.Length ? names[style] : null;

    public void PickUp(int slot) => Call("Plugin.CarryCommand", slot);

    public void PutDown(CarryPlace place)
    {
        if (place.One != null) Call("Plugin.CarryStopOne", place.One, "put down.");
    }

    public void PutEveryoneDown() => Call("Plugin.CarryStop", "everyone put down.");

    public void SetCarryStyle(CarryPlace place, int style)
    {
        if (place.One != null) Call("Plugin.CarrySetKind", place.One, style);
    }

    private int CarryAt(CarryPlace place) => Call("Plugin.CarryNudgeAt", place.Slot, place.Style) as int? ?? -1;

    public (Vector3 Move, Vector3 Turn)? CarryPosition(CarryPlace place)
    {
        var at = CarryAt(place);
        if (at < 0 || Get("Plugin.CarryNudges") is not Vector3[] moves || Get("Plugin.CarryTurns") is not Vector3[] turns) return null;
        if (at >= moves.Length || at >= turns.Length) return null;
        return (moves[at], turns[at]);
    }

    public void SetCarryPosition(CarryPlace place, Vector3 move, Vector3 turn, bool save)
    {
        var at = CarryAt(place);
        if (at < 0 || Get("Plugin.CarryNudges") is not Vector3[] moves || Get("Plugin.CarryTurns") is not Vector3[] turns) return;
        if (at >= moves.Length || at >= turns.Length) return;
        moves[at] = Vector3.Clamp(move, new Vector3(-2f), new Vector3(2f));
        turns[at] = Vector3.Clamp(turn, new Vector3(-180f), new Vector3(180f));
        if (save) Call("Plugin.CarryNudgesKeep");
    }

    private int[] HoldList(bool facing) => Get(facing ? "Plugin.FaceKinds" : "Plugin.SideKinds") as int[] ?? Array.Empty<int>();

    private bool MineOn(int side, nint who) =>
        Get("Plugin.hands") is Array hands && side < hands.Length && hands.GetValue(side) is { } h &&
        Field(h, "HandHold.Releasing") is false && Field(h, "HandHold.Leash") is false && Field(h, "HandHold.Actor") as nint? == who;

    public HandPlace?[] HandPlaces()
    {
        var result = new HandPlace?[2];
        var me = Me;
        if (inst == null || me == 0 || !Has("Plugin.HoldSlotOf")) return result;
        var who = new nint[2];
        for (var s = 0; s < 2; s++) who[s] = Call("Plugin.HoldSlotOf", s) as nint? ?? 0;
        var parked = Get("Plugin.parkedHands") as Array;
        for (var s = 0; s < 2; s++)
        {
            if (who[s] == 0) continue;
            var mine = MineOn(s, who[s]);
            var paused = !mine && parked != null && parked.GetValue(s) is { } p && Field(p, "HandHold.Actor") as nint? == who[s];
            var facing = Call("Plugin.FacingPair", me, who[s]) is true;
            var kind = Call("Plugin.HoldKindFor", me, who[s], facing) as int? ?? -1;
            var asking = (mine || paused) && Call("Plugin.RemoteFor", who[s]) != null && Call("Plugin.HandsAgreedWith", who[s]) is false;
            result[s] = new HandPlace(s, PersonOf(who[s])!, mine || paused, asking, facing, Array.IndexOf(HoldList(facing), kind), paused,
                who[1 - s] == who[s]);
        }
        return result;
    }

    public int HoldStyleCount(bool facing) => HoldList(facing).Length;

    public string? HoldStyleName(bool facing, int index)
    {
        var list = HoldList(facing);
        if (index < 0 || index >= list.Length) return null;
        var kind = list[index];
        if (kind < 0) return facing ? "Both hands" : "Hand in hand";
        return Get("Plugin.HoldKinds") is Array kinds && kind < kinds.Length ? Field(kinds.GetValue(kind), "HoldKind.Name") as string : null;
    }

    public void TakeHand(int side) => Call("Plugin.HoldTargetWith", side);

    public void LetGo(HandPlace place)
    {
        var parked = Get("Plugin.parkedHands") as Array;
        for (var s = 0; s < 2; s++)
        {
            if (s != place.Side && !place.BothHands) continue;
            if (MineOn(s, place.Who.Actor)) Call("Plugin.EndHandFromUi", s);
            else if (parked != null && parked.GetValue(s) is { } p && Field(p, "HandHold.Actor") as nint? == place.Who.Actor) parked.SetValue(null, s);
        }
        // nobody left, so the key and command go off too
        var left = HandPlaces().Count(h => h != null && h.Who.Actor != place.Who.Actor);
        if (left == 0)
        {
            SetField(Get("Plugin.holdHandsMode"), "KeyMode.On", false);
            Set("Plugin.holdHandsCommand", false);
        }
    }

    public void SwapHands() => Call("Plugin.SwapHoldSlots");

    public void SetHoldStyle(HandPlace place, bool facing, int index)
    {
        var who = place.Who.Actor;
        if (facing != place.Facing && Call("Plugin.SetBothHands", who, facing) is not true) return;
        Call("Plugin.SetHoldPose", who, index, facing);
    }

    private (int Slot, bool Both) HoldSlot(HandPlace place) => place.Facing && place.BothHands ? (2, true) : (place.Side, false);

    public Vector2 HoldPosition(HandPlace place)
    {
        var (_, both) = HoldSlot(place);
        return Call("Plugin.HoldNudgeFor", place.Who.Actor, both) is Vector3 v ? new Vector2(v.X, v.Z) : Vector2.Zero;
    }

    public (float Min, float Max) HoldRangeX(HandPlace place) =>
        Call("Plugin.HoldXRange", HoldSlot(place).Slot) is ValueTuple<float, float> r ? r : (-2f, 2f);

    public void SetHoldPosition(HandPlace place, Vector2 value, bool save)
    {
        var (slot, both) = HoldSlot(place);
        var (min, max) = HoldRangeX(place);
        Call("Plugin.SetHoldNudge", slot, new Vector3(Math.Clamp(value.X, min, max), 0, Math.Clamp(value.Y, -2f, 2f)), place.Who.Actor, both);
        if (save) Call("Plugin.Save");
    }

    public bool InChain(HandPlace place) => Call("Plugin.LinkedElsewhere", place.Who.Actor, Me) is true;

    public IReadOnlyList<DangleStyle> DangleStyles()
    {
        var list = new List<DangleStyle>();
        if (Get("Plugin.LooseStyles") is not Array styles) return list;
        foreach (var s in styles)
            list.Add(new DangleStyle(Prop(s, "LooseStyle.Name") as string ?? "?", Prop(s, "LooseStyle.Tip") as string ?? ""));
        return list;
    }

    public bool LipsPicking => Get<bool>("Plugin.lipsPicking");

    public void ToggleLipsPicking() => Set("Plugin.lipsPicking", !LipsPicking);
}
