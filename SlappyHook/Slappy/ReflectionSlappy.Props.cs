using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Dalamud.Bindings.ImGui;

namespace SlappyHook.Slappy;

// props to hold (RpWindow.cs, RpProps.cs, RpScene.cs, 0.1.1885). what a button does and when it shows is slappy's own window
public sealed partial class ReflectionSlappy
{
    public bool HasWornProps => Has("Plugin.RpWorn");

    public bool HasProps => Has("Plugin.rpWindow") && Has("Plugin.RpReady") && Has("Plugin.RpEquip") && Has("Plugin.RpHas") && Has("Plugin.RpGroups") && Has("RpItem.P");

    public bool? PropsReady() => Call("Plugin.RpReady") is true ? true : Get("Plugin.rpProblem") is string { Length: > 0 } ? null : false;

    private IReadOnlyList<string>? propTabs;
    private IReadOnlyList<PropShelf>? propShelves;
    private IReadOnlyList<PropDrink>? propDrinks;
    private IReadOnlyList<(string, Vector3)>? propColours;
    private IReadOnlyList<(string, IReadOnlyList<(string, string)>)>? propThings;
    private IReadOnlyList<(int, string, string)>? caffeineLooks;
    /// <summary>how it's held and what its colours are called, by type</summary>
    private readonly Dictionary<string, (IReadOnlyList<PropPose> Poses, IReadOnlyList<string> Parts, IReadOnlyList<(string, string)> Sets)> propWords = new();
    private object? propsOf;

    /// <summary>a reloaded slappy brings its own lists</summary>
    private void FreshProps()
    {
        if (ReferenceEquals(propsOf, inst)) return;
        propsOf = inst;
        (propTabs, propShelves, propDrinks, propColours, propThings, caffeineLooks) = (null, null, null, null, null, null);
        propWords.Clear();
    }

    public IReadOnlyList<string> PropTabs
    {
        get
        {
            FreshProps();
            return propTabs ??= Items(Get("Plugin.RpTabs")).Where(t => PropShelves.Any(s => s.Tab == Field(t, "Tuple.Item2") as string)).Select(t => (string)Field(t, "Tuple.Item2")!).ToList();
        }
    }

    public IReadOnlyList<PropShelf> PropShelves
    {
        get
        {
            FreshProps();
            if (propShelves != null) return propShelves;
            // which ones are open glasses is only known once they're loaded
            if (Get("Plugin.rpRigs") is not IDictionary rigs) return Array.Empty<PropShelf>();
            var names = Items(Get("Plugin.RpTabs")).ToDictionary(t => Field(t, "Tuple.Item1")!, t => Field(t, "Tuple.Item2") as string ?? "");
            var list = new List<PropShelf>();
            foreach (var g in Items(Get("Plugin.RpGroups")))
            {
                var props = new List<PropKind>();
                foreach (var one in Items(Field(g, "Tuple.Item4")))
                {
                    // unfinished ones slappy only shows its developer
                    if (Field(one, "Tuple.Item1") is not string type || Call("Plugin.RpDevOnly", type) is not false) continue;
                    var rig = rigs[type];
                    props.Add(new PropKind(type, Field(one, "Tuple.Item2") as string ?? type, rig != null && Call("PropScene.Open", rig) is true) { Stands = Stands(rig) });
                }
                if (props.Count > 0 && Field(g, "Tuple.Item1") is { } tab) list.Add(new PropShelf(names.GetValueOrDefault(tab, ""), Field(g, "Tuple.Item2") as string ?? "", props));
            }
            return propShelves = list;
        }
    }

    private bool Stands(object? rig) => Has("Plugin.RpSetUp") && Prop(rig, "PropRig.Kind") is string kind && Call("PropScene.Fixture", kind) is true;

    private object? ItemIn(int spot) => SelfNow is var me && me == 0 ? null : spot switch
    {
        3 => Call("Plugin.RpWorn", me),
        2 => Call("Plugin.RpInMouth", me),
        _ => Call("Plugin.RpHas", me, spot),
    };

    private string PropName(string type) => Call("Plugin.RpName", type) as string ?? type;

    /// <summary>all: also how it's held, its colours, what else there is to set. only for the one you picked</summary>
    private HeldProp? HeldOf(object? item, bool all = false)
    {
        var p = Field(item, "RpItem.P");
        var rig = Prop(p, "Prop.Rig");
        if (item == null || p == null || rig == null || Prop(p, "Prop.Id") is not long id || Prop(p, "Prop.Type") is not string type) return null;
        var kind = Prop(rig, "PropRig.Kind") as string ?? "";
        var mouth = Prop(p, "Prop.Mouth") is true;
        var can = Prop(rig, "PropRig.Can") is true;
        var pours = Call("PropScene.PoursOut", rig) is true;
        var packed = Prop(p, "Prop.Pack") != null;
        var uses = new List<PropUse>();
        if (!packed)
            foreach (var use in Items(Call("PropScene.Actions", p)))
            {
                var word = use.ToString() ?? "";
                // on someone else's face, or for slappy's developer. a sip is a click on Drink, stirring has its own button
                if (word is "Interview" or "Film" or "Photo" || kind == "drink" && word is "Stir" or "Dress" or "Sip") continue;
                var about = Call("Plugin.RpUse", use);
                uses.Add(new PropUse(word, Field(about, "Tuple.Item1") as string ?? word, Field(about, "Tuple.Item3") as string ?? ""));
            }
        var have = Convert.ToInt32(Call("GlassTops.Can", rig) ?? 0);
        var on = have != 0 ? Convert.ToInt32(Call("Plugin.RpTopsOn", p) ?? 0) : 0;
        var tops = have == 0 ? new List<PropTop>() : Items(Get("Plugin.RpTopNames"))
            .Select(t => new PropTop(Convert.ToInt32(Field(t, "Tuple.Item1") ?? 0), Field(t, "Tuple.Item2") as string ?? "", false))
            .Where(t => (have & t.Bit) != 0).Select(t => t with { On = (on & t.Bit) != 0 }).ToList();
        var making = Get("Plugin.rpMaking") is { } m && Field(m, "RpMaking.Glass") is long glass && glass == id;
        var unlit = Call("Plugin.RpLighterReady", item) is true ? Call("Plugin.RpUnlit", SelfNow) : null;
        var worn = Prop(p, "Prop.Worn") as int? ?? 0;
        var strength = Prop(p, "Prop.Strength") as float? ?? 0;
        var words = all ? PropWordsOf(type, kind, p, rig) : default;
        return new HeldProp(id, type, PropName(type))
        {
            Worn = worn, StrengthName = Call("RpStrength.Name", strength) as string ?? "", Wakes = Prop(p, "Prop.Wakes") as float? ?? 0,
            Poses = worn == 0 && words.Poses != null ? words.Poses : Array.Empty<PropPose>(), ByStraw = kind == "drink" && Prop(p, "Prop.ByStraw") is true,
            Paint = words.Parts is { Count: > 0 } parts && Call("Plugin.RpDyesOf", item) is string { Length: 24 } dyes && Prop(rig, "PropRig.Zones") is string[] zones
                ? new PropPaint(parts, dyes, string.Concat(zones), words.Sets) : null,
            Burns = Call("PropScene.BurnsDown", p) is true, Lipping = Has("Prop.Lipping") ? Prop(p, "Prop.Lipping") is true : kind == "smoke",
            Breakable = all && Prop(rig, "PropRig.Bits") is Array { Length: > 0 } && Call("Plugin.RpTumbles", p) is true,
            Kind = kind, Uses = uses, Making = making, Doing = making || Scene is { } scene && CallOn(scene, "PropScene.Doing", new object?[] { id }) != null,
            Lit = Prop(p, "Prop.Lit") is true, Mouth = mouth, Auto = Field(item, "RpItem.Auto") is true, Pose = Prop(p, "Prop.Pose") as int? ?? 0,
            Lips = Prop(p, "Prop.Lips") as float? ?? 0, CanPutDown = kind is not ("rope" or "hose") && !mouth && worn == 0, Can = can,
            Fill = Prop(p, "Prop.Fill") as float? ?? 0, Capacity = Prop(p, "Prop.Capacity") as float? ?? 0, Strength = strength,
            Colour = Prop(p, "Prop.Liquid") is Vector3 liquid && Call("Plugin.RpShown", liquid) is Vector3 shown ? shown : default,
            Fizzy = Prop(p, "Prop.Fizzy") is true, PoursOut = pours, Open = kind == "drink" && !pours, Tops = tops,
            Lights = Prop(Field(unlit, "RpItem.P"), "Prop.Type") is string other ? PropName(other) : null, Item = item,
        };
    }

    private object? Scene => Get("Plugin.rpScene");

    /// <summary>slappy's window puts these together the same way (RpWindow.cs, Actions)</summary>
    private (IReadOnlyList<PropPose> Poses, IReadOnlyList<string> Parts, IReadOnlyList<(string, string)> Sets) PropWordsOf(string type, string kind, object p, object rig)
    {
        FreshProps();
        if (propWords.TryGetValue(type, out var known)) return known;
        object? poses = null, tips = null, parts = null, sets = null;
        IReadOnlyList<PropPose>? own = null;
        if (kind == "purse")
        {
            var wrist = Call("Plugin.RpOnWrist", p) is true;
            own = Ui.Words.BagPoses(wrist).Take(Call("PropScene.BagPoses", rig) as int? ?? 0).Select((b, i) => new PropPose(i, b.Name, b.Tip)).ToList();
            (parts, sets) = (Get("Plugin.RpDyeNames"), Get("Plugin.RpDyeSets"));
        }
        else if (kind == "pistol") (poses, tips, parts, sets) = (Get("Plugin.RpPistolPoses"), Get("Plugin.RpPistolPoseTips"), Get("Plugin.RpPistolDyes"), Get("Plugin.RpPistolSets"));
        else if (kind is "vape" or "bong" && Prop(rig, "PropRig.Zones") is string[] { Length: 4 } && Call("Plugin.RpGlassWords", type) is { } glass)
            (parts, sets) = (Field(glass, "Tuple.Item1"), Field(glass, "Tuple.Item2"));
        else if (kind == "drink")
        {
            if (Has("Plugin.RpTopNames_") && Call("TopHold.Of", type, rig) != null) (poses, tips) = (Get("Plugin.RpTopNames_"), Get("Plugin.RpTopTips"));
        }
        else if ((Call("PropScene.Gym", p) is true || type == "rp_lolly") &&
                 (Call("Plugin.RpShelfWords", type) ?? Call("Plugin.RpPlayWords", type) ?? Call("Plugin.RpGymWords", kind)) is { } gym)
            (poses, tips, parts, sets) = (Field(gym, "Tuple.Item1"), Field(gym, "Tuple.Item2"), Field(gym, "Tuple.Item3"), Field(gym, "Tuple.Item4"));
        var says = tips as string[];
        return propWords[type] = (own ?? (poses as string[] ?? Array.Empty<string>()).Select((n, i) => new PropPose(i, n, says != null && i < says.Length ? says[i] : "")).ToList(),
            parts as string[] ?? Array.Empty<string>(),
            Items(sets).Select(s => (Field(s, "Tuple.Item1") as string ?? "", Field(s, "Tuple.Item2") as string ?? "")).Where(s => s.Item2.Length == 24).ToList());
    }

    public HeldProp? PropIn(int spot) => HeldOf(ItemIn(spot), all: true);

    public string? PropNameIn(int spot) => Prop(Field(ItemIn(spot), "RpItem.P"), "Prop.Type") is string type ? PropName(type) : null;

    public IReadOnlyList<HeldProp> PropsPlaced()
    {
        if (Get("Plugin.rpItems") is not IDictionary { Count: > 0 } items || SelfNow is var me && me == 0) return Array.Empty<HeldProp>();
        return Items(items.Values).Where(i => Field(i, "RpItem.P") is { } p && Prop(p, "Prop.Owner") is long owner && owner == me && Prop(p, "Prop.Placed") is true &&
                                          !(Has("RpItem.Test") && Field(i, "RpItem.Test") is true))
            .Select(i => HeldOf(i)).OfType<HeldProp>().ToList();
    }

    public int PhoneSide => Get<bool>("Plugin.phoneUp") ? ConfigValue("Settings.PhoneRightHand") is true ? 1 : 0 : -1;

    public string PropSays => Get("Plugin.rpMaking") != null && Get("Plugin.RpMakingSays") is string { Length: > 0 } making ? making : Get("Plugin.rpSaid") as string ?? "";

    public void SayProp(string text) => Set("Plugin.rpSaid", text);

    public bool AnyProp => HasProps && Get("Plugin.RpAnyMine") is true;

    private bool Equip(string type, int side, float fill)
    {
        if (SelfNow is var me && me == 0 || Member("Plugin.RpEquip") is not MethodInfo equip) return false;
        try
        {
            // 0.1.1933 has one more at the end, a test of slappy's own
            var ps = equip.GetParameters();
            var args = new object?[ps.Length];
            new object?[] { me, side, type, fill, null }.CopyTo(args, 0);
            for (var i = 5; i < ps.Length; i++) args[i] = ps[i].DefaultValue;
            var got = equip.Invoke(inst, args);
            SayProp(args[4] as string ?? "");
            return got != null;
        }
        catch (Exception e)
        {
            Fail("Plugin.RpEquip", e);
            return false;
        }
    }

    public void TakeProp(string type, int side, bool full)
    {
        if (side is not (0 or 1) || SelfNow is var me && me == 0) return;
        // one thing in a hand
        if (Get("Plugin.toyInHand") is int[] { Length: 2 } toys) toys[side] = -1;
        if (type == "rp_cigarette" && full && Call("Plugin.RpTakeOne", me, side) is true) return;
        if (Get("Plugin.rpRigs") is IDictionary rigs && Stands(rigs[type])) { Call("Plugin.RpSetUp", type); return; }
        Equip(type, side, full ? 1 : 0);
    }

    public void LetGoProp(HeldProp prop) => Call("Plugin.RpLetGo", prop.Id);
    public void RemoveProp(HeldProp prop) => Call("Plugin.RpRemove", prop.Id);
    public void PickUpProp(HeldProp prop, int side) => Call("Plugin.RpTakeUp", prop.Item, side);
    public void PutPropsAway() => Call("Plugin.PutPropsAway", false);

    /// <summary>slappy's enum value for a method's argument, by name or number</summary>
    private object? EnumFor(string key, int at, object value)
    {
        if (Member(key) is not MethodInfo m || m.GetParameters() is var ps && at >= ps.Length) return null;
        var type = ps[at].ParameterType;
        return value is string name ? Enum.TryParse(type, name, out var e) ? e : null : Enum.ToObject(type, value);
    }

    public int UseProp(HeldProp prop, string use, int hand) =>
        EnumFor("Plugin.RpUseIt", 1, use) is { } u ? Call("Plugin.RpUseIt", prop.Item, u, hand) as int? ?? hand : hand;

    public void HoldProp(HeldProp prop, string use, long into, bool fast)
    {
        if (EnumFor("Plugin.RpDo", 1, use) is { } u) Call("Plugin.RpDo", prop.Item, u, into, 1, fast, true, 0f);
    }

    public void SipProp(HeldProp prop)
    {
        if (EnumFor("Plugin.RpDo", 1, "Sip") is { } u) Call("Plugin.RpDo", prop.Item, u, 0L, 1, false, false, 0f);
    }

    public void StopProp(HeldProp prop) => Call("Plugin.RpStopIt", prop.Item);

    public IReadOnlyList<HeldProp> PourInto(HeldProp prop)
    {
        if (Scene is not { } scene || Get("Plugin.rpItems") is not IDictionary items) return Array.Empty<HeldProp>();
        return Items(CallOn(scene, "PropScene.PourTargets", new object?[] { (long)SelfNow, prop.Id }))
            .Select(t => Prop(t, "Prop.Id") is long id ? HeldOf(items[id]) : null).OfType<HeldProp>().ToList();
    }

    public void LightWith(HeldProp prop)
    {
        if (Call("Plugin.RpUnlit", SelfNow) is { } unlit && EnumFor("Plugin.RpDo", 1, "LightUp") is { } u) Call("Plugin.RpDo", unlit, u, prop.Id, 1, false, false, 0f);
    }

    public void SetPropAuto(HeldProp prop, bool on)
    {
        if (on) Call("Plugin.RpAutoStart", prop.Item);
        else Call("Plugin.RpAutoSet", prop.Item, false);
    }

    private object? OnScene(string member, params object?[] args) => Scene is { } scene ? CallOn(scene, "PropScene." + member, args) : null;

    public void PutOutProp(HeldProp prop) => OnScene("SetLit", (long)SelfNow, prop.Id, false);

    public void SetPropPose(HeldProp prop, int pose) => Call("Plugin.RpPoseSet", Field(prop.Item, "RpItem.P"), pose);

    public void SetPropLips(HeldProp prop, float lips, bool save)
    {
        OnScene("SetLips", (long)SelfNow, prop.Id, lips);
        SetMain(prop.Kind == "sweet" ? "RpLollyAt" : "RpLipAt", lips);
        if (save) Call("Plugin.Save");
    }

    public bool PlacingProp(HeldProp prop) => Get("Plugin.rpPlacing") is long id && id == prop.Id;

    public void PlaceProp(HeldProp prop, bool on)
    {
        Set("Plugin.rpPlaceYaw", 0f);
        Set("Plugin.rpPlacing", on ? prop.Id : 0L);
        SayProp("");
    }

    public void DressProp(HeldProp prop, int top, bool on)
    {
        if (EnumFor("Plugin.RpDress", 1, top) is { } t) Call("Plugin.RpDress", prop.Item, t, on);
    }

    public void FillProp(HeldProp prop)
    {
        if (Prop(Field(prop.Item, "RpItem.P"), "Prop.Liquid") is Vector3 liquid) OnScene("Stock", (long)SelfNow, prop.Id, prop.Capacity, liquid);
    }

    public void StirProp(HeldProp prop) => Call("Plugin.RpStir", prop.Item);

    public void FizzProp(HeldProp prop, bool on) => OnScene("SetFizz", (long)SelfNow, prop.Id, on);

    public void ColourProp(HeldProp prop, Vector3 colour, float? strength = null, float wakes = 0)
    {
        if (Call("Plugin.RpLinear", colour) is Vector3 linear) OnScene("SetColour", prop.Id, linear);
        if (strength is not { } s) return;
        if (Has("Prop.Wakes")) OnScene("SetStrength", prop.Id, s, wakes);
        else OnScene("SetStrength", prop.Id, s);
    }

    public IReadOnlyList<(string Name, Vector3 Colour)> PropColours
    {
        get
        {
            FreshProps();
            return propColours ??= Items(Get("Plugin.RpColours")).Select(c => (Field(c, "Tuple.Item1") as string ?? "", Field(c, "Tuple.Item2") as Vector3? ?? default)).ToList();
        }
    }

    public IReadOnlyList<PropMix> PropMixes() => Items(ConfigValue("Settings.RpMixes")).Select(m =>
        new PropMix(Field(m, "RpKeptMix.Name") as string ?? "", Field(m, "RpKeptMix.Colour") as Vector3? ?? default, Field(m, "RpKeptMix.Strength") as float? ?? 0,
        Has("RpKeptMix.Wakes") ? Field(m, "RpKeptMix.Wakes") as float? ?? 0 : 0)).ToList();

    public void KeepMix(string name, Vector3 colour, float strength, float wakes)
    {
        name = name.Trim();
        if (name.Length == 0 || ConfigValue("Settings.RpMixes") is not IList mixes) return;
        Forget(mixes, name);
        // slappy keeps 40
        if (mixes.Count < 40 && OwnerType("RpKeptMix") is { } type && Activator.CreateInstance(type) is { } mix)
        {
            SetField(mix, "RpKeptMix.Name", name);
            SetField(mix, "RpKeptMix.Colour", colour);
            SetField(mix, "RpKeptMix.Strength", strength);
            if (Has("RpKeptMix.Wakes")) SetField(mix, "RpKeptMix.Wakes", wakes);
            mixes.Add(mix);
        }
        Call("Plugin.Save");
    }

    public void DropMix(string name)
    {
        if (ConfigValue("Settings.RpMixes") is not IList mixes) return;
        Forget(mixes, name);
        Call("Plugin.Save");
    }

    private void Forget(IList mixes, string name)
    {
        for (var i = mixes.Count - 1; i >= 0; i--)
            if (Field(mixes[i], "RpKeptMix.Name") as string == name) mixes.RemoveAt(i);
    }

    public IReadOnlyList<PropDrink> PropDrinks
    {
        get
        {
            FreshProps();
            return propDrinks ??= Items(Get("RpRecipes.All")).Select(r => new PropDrink(RowProp(r, "Id") as string ?? "", RowProp(r, "Name") as string ?? "",
                RowProp(r, "Shelf") is { } shelf ? Call("RpRecipes.Name", shelf) as string ?? "" : "")).ToList();
        }
    }

    public void MakeDrink(PropDrink drink, int hand, string how)
    {
        if (Items(Get("RpRecipes.All")).FirstOrDefault(r => RowProp(r, "Id") as string == drink.Id) is not { } recipe || EnumFor("Plugin.RpMakePicked", 3, how) is not { } h) return;
        Call("Plugin.RpMakePicked", SelfNow, hand, recipe, h);
    }

    public IReadOnlyList<(string Shelf, IReadOnlyList<(string Id, string Name)> Things)> PropThings
    {
        get
        {
            FreshProps();
            if (propThings != null) return propThings;
            var known = Get("RpRecipes.Things") as IDictionary;
            return propThings = Items(Get("Plugin.RpShelves")).Select(s => (Field(s, "Tuple.Item1") as string ?? "",
                (IReadOnlyList<(string, string)>)(Field(s, "Tuple.Item2") as string[] ?? Array.Empty<string>()).Select(id => (id, RowProp(known?[id], "Name") as string ?? id)).ToList())).ToList();
        }
    }

    public void PuffProp(HeldProp prop, int hand) => Call("Plugin.RpPuffHeld", prop.Item, hand);

    public bool TossingProp(HeldProp prop) => Get("Plugin.rpAims") is long id && id == prop.Id;
    public void TossProp(HeldProp prop) => Call("Plugin.RpAimToss", prop.Item);

    public IReadOnlyList<PropForThem> PropForOthers(HeldProp prop)
    {
        if (!Has("Plugin.RpForThem")) return Array.Empty<PropForThem>();
        var list = new List<PropForThem>();
        foreach (var one in Items(Call("Plugin.RpForThem", prop.Item)))
        {
            var hold = Field(one, "Tuple.Item5") as Action;
            if ((hold ?? Field(one, "Tuple.Item4") as Action) is not { } act) continue;
            list.Add(new PropForThem(Field(one, "Tuple.Item1") as string ?? "", Field(one, "Tuple.Item2") as string ?? "", hold != null, () =>
            {
                try { act(); }
                catch (Exception e) { Fail("Plugin.RpForThem", e); }
            }));
        }
        return list;
    }

    public void PaintProp(HeldProp prop, string dyes)
    {
        Call("Plugin.RpDye", prop.Item, dyes);
        Call("Plugin.Save");
    }

    public IReadOnlyList<(int Bit, string Name, string Tip)> CaffeineLooks
    {
        get
        {
            FreshProps();
            return caffeineLooks ??= Items(Get("RpCaffeine.Ways")).Select(w => (Convert.ToInt32(Field(w, "Tuple.Item1") ?? 0), Field(w, "Tuple.Item2") as string ?? "",
                Field(w, "Tuple.Item3") as string ?? "")).ToList();
        }
    }

    public void AddToProp(HeldProp prop, string thing, bool slowly) => Call("Plugin.RpAdd", prop.Item, thing, slowly);

    public void ResetPropPose(HeldProp prop, int side)
    {
        if (ConfigValue("Settings.RpEdits") is not IDictionary edits || Call("Plugin.RpHoldType", Field(prop.Item, "RpItem.P")) is not string type) return;
        var key = $"{type}:{side}";
        if (!edits.Contains(key)) return;
        edits.Remove(key);
        Call("Plugin.Save");
    }

    public string PropFeels
    {
        get
        {
            if (Has("Plugin.CaffeineFeels")) return Call("Plugin.CaffeineFeels") as string ?? "";
            var t = Get("Plugin.tipsy");
            return Call("RpTipsy.Feels", Prop(t, "RpTipsy.Drunk") as float? ?? 0, Prop(t, "RpTipsy.High") as float? ?? 0) as string ?? "";
        }
    }

    public int SoberUp(int hand)
    {
        var me = SelfNow;
        if (me == 0) return hand;
        for (var side = 0; side < 2; side++)
            if (HeldOf(ItemIn(side)) is { Type: "rp_water", Fill: > 0 } water && water.Fill * water.Capacity > 1)
            {
                SayProp(Ui.Words.PropHasWater);
                return side;
            }
        bool Free(int side) => Call("Plugin.RpFreeHand", me, side) is true;
        var to = hand < 2 && Free(hand) ? hand : Free(1) ? 1 : Free(0) ? 0 : -1;
        if (to < 0) { SayProp(Ui.Words.PropNoHandForWater); return hand; }
        if (!Equip("rp_water", to, 1)) return hand;
        SayProp(Ui.Words.PropDrinkWater);
        return to;
    }

    public int PropWindowHand => Field(Get("Plugin.rpWindow"), "RpPropsWindow.hand") as int? ?? 1;

    // ---- right now

    private void AddProps(List<NowRow> rows)
    {
        if (HasProps && Call("Plugin.RpMineNamed") is string { Length: > 0 } names) rows.Add(new NowRow { Kind = NowKind.Props, Text = names });
        if (ToyIn(0) < 0 && ToyIn(1) < 0) return;
        string Toy(int kind) => Ui.Words.HeldToys.FirstOrDefault(t => t.Kind == kind).Name ?? "Toy";
        rows.Add(new NowRow { Kind = NowKind.HeldToy, Text = string.Join(", ", new[] { ToyIn(0), ToyIn(1) }.Where(k => k >= 0).Select(Toy)) });
    }

    private bool HasAnimRows => Has("Plugin.AnimOn") && Has("Plugin.AnimRows") && Has("Plugin.AnimStop") && Has("Plugin.AnimAsks") && Has("Plugin.AnimDeny");

    private bool AnimOnNow => Get("Plugin.AnimOn") is true;

    /// <summary>plappy's partner animation as slappy tells it: who asks, then the one that's on and everyone's part in it</summary>
    private void AddAnimation(List<NowRow> rows)
    {
        if (!HasAnimRows) return;
        foreach (var ask in Items(Call("Plugin.AnimAsks")))
            rows.Add(new NowRow { Kind = NowKind.AnimAsk, Text = Field(ask, "Tuple.Item3") as string ?? "", Handle = (Field(ask, "Tuple.Item1"), Field(ask, "Tuple.Item2")) });
        var first = AnimOnNow;
        foreach (var row in Items(Call("Plugin.AnimRows")))
        {
            rows.Add(new NowRow
            {
                Kind = NowKind.Anim, Text = $"{Prop(row, "AnimRow.What")} {Prop(row, "AnimRow.Rest")}".Trim(), Handle = first ? (object)true : null,
            });
            first = false;   // the first one is the animation itself, its x ends it
        }
    }

    public bool AnimBusy => HasAnimRows && (AnimOnNow || Items(Call("Plugin.AnimAsks")).Any());

    private bool EndProps(NowRow row)
    {
        switch (row.Kind)
        {
            case NowKind.Props: PutPropsAway(); return true;
            case NowKind.HeldToy:
                if (Get("Plugin.toyInHand") is int[] { Length: 2 } toys) toys[0] = toys[1] = -1;
                return true;
            case NowKind.Anim: if (row.Handle is true) Call("Plugin.AnimStop"); return true;
            case NowKind.AnimAsk: if (row.Handle is (object from, int token)) Call("Plugin.AnimDeny", from, token); return true;
            default: return false;
        }
    }
}
