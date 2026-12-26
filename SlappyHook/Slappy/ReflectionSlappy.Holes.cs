using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;

namespace SlappyHook.Slappy;

// configure holes: the three spots of the character being edited, picking, markers, see-through and saved positions
public sealed partial class ReflectionSlappy
{
    private static readonly string[] HoleParts = { "At", "Way", "InOut", "StartBy", "MidAlong", "Mid", "Inside" };

    public bool HolesHere =>
        new[] { "Plugin.dpsPicking", "Plugin.dpsPickActor", "Plugin.dpsPickSettings", "Plugin.dpsShowMask", "Plugin.HoleActor",
                "Plugin.holeSeeThrough", "Plugin.HoleSeeThroughApply", "Plugin.HoleSeeThroughOff", "Plugin.DpsDefault", "Plugin.CopyHole",
                "Settings.DpsHoles" }.All(Has)
        && HoleParts.All(p => Has("DpsHole." + p)) && Has("DpsHole.Set");

    public bool HoleLalafell => SelfLalafell && !InGpose;

    public nint HoleActor => Get("Plugin.HoleActor") as nint? ?? 0;

    public int HolePicking => Get("Plugin.dpsPicking") as int? ?? -1;

    public void HolePick(int place)
    {
        if (place < 0) { Set("Plugin.dpsPicking", -1); return; }
        Set("Plugin.dpsPickActor", HoleActor);
        Set("Plugin.dpsPickSettings", SettingsObject(false));
        Set("Plugin.dpsPicking", place);
    }

    public void HoleShow(int place)
    {
        if (Get("Plugin.dpsShowMask") is int mask) Set("Plugin.dpsShowMask", mask | 1 << place);
    }

    /// <summary>slappy's own test: something in it, or the test toy</summary>
    public bool HoleInUse(int place) =>
        Call("Plugin.ReceivingIn", place) is true || (TestToyShown && Get("Plugin.dpsPropShown") as int? == place);

    /// <summary>0 solid, 0.85 the most. slappy keeps how solid</summary>
    public float HoleSeeThrough
    {
        get => 1f - (Get("Plugin.holeSeeThrough") as float? ?? 1f);
        set => Set("Plugin.holeSeeThrough", 1f - Math.Clamp(value, 0f, 0.85f));
    }

    public void HoleSeeThroughApply() => Call("Plugin.HoleSeeThroughApply");

    public void HoleSeeThroughOff() => Call("Plugin.HoleSeeThroughOff");

    public bool HoleSeeThroughOn => Get("Plugin.holeSeeThroughOn") is nint a && a != 0;

    private FieldInfo? HolesField => Member("Settings.DpsHoles") as FieldInfo;

    /// <summary>the edited character's three, made whole when asked</summary>
    private Array? Spots(bool make)
    {
        if (SettingsObject(false) is not { } cfg || HolesField is not { } f) return null;
        try
        {
            if (f.GetValue(cfg) is Array a && a.Length == 3) return a;
            if (!make) return null;
            var fresh = Array.CreateInstance(f.FieldType.GetElementType()!, 3);
            f.SetValue(cfg, fresh);
            return fresh;
        }
        catch (Exception e)
        {
            Fail("Settings.DpsHoles", e);
            return null;
        }
    }

    private object? HoleDefaultObject(int place) => Call("Plugin.DpsDefault", place);

    /// <summary>an empty one reads as slappy's default, and is only filled in when written to</summary>
    private object? Spot(int place, bool make)
    {
        var spots = Spots(make);
        var spot = spots?.GetValue(place);
        if (spot != null && Field(spot, "DpsHole.Set") is true) return spot;
        var def = HoleDefaultObject(place);
        if (make && spots != null && def != null) spots.SetValue(def, place);
        return def;
    }

    private (int Place, int Frame, Vector3 Mid, Vector3 Inside) innerSeen = (-1, -1, default, default);

    /// <summary>
    /// the middle and the end as they are on the body now. on a measured one a spot left alone follows its shape, so the
    /// stored numbers aren't where it is (HoleInner, 0.1.1885). null on an older slappy
    /// </summary>
    private (Vector3 Mid, Vector3 Inside)? Inner(int place, object? spot, bool fresh)
    {
        if (spot == null || !Has("Plugin.HoleInner")) return null;
        var frame = Dalamud.Bindings.ImGui.ImGui.GetFrameCount();
        if (!fresh && innerSeen.Place == place && innerSeen.Frame == frame) return (innerSeen.Mid, innerSeen.Inside);
        var both = Call("Plugin.HoleInner", HoleActor, place, spot);
        if (Field(both, "Tuple.Item1") is not Vector3 mid || Field(both, "Tuple.Item2") is not Vector3 inside) return null;
        innerSeen = (place, frame, mid, inside);
        return (mid, inside);
    }

    public float HoleValue(int place, string part, int axis)
    {
        var spot = Spot(place, false);
        if (part is "Mid" or "Inside" && Inner(place, spot, false) is { } now) return Part(part == "Mid" ? now.Mid : now.Inside, axis);
        return Part(Field(spot, "DpsHole." + part), axis);
    }

    /// <summary>as slappy's SpotSlider and KeepSpot: what the slider doesn't move stays where it is on the body</summary>
    private void KeepHole(int place, object spot, string part)
    {
        if (Inner(place, spot, true) is not { } now) return;
        if (part is "InOut" or "StartBy")
        {
            // the face says where the mouth is, wherever its start is
            if (place == 2) return;
            if (Call("Plugin.HoleAt", HoleActor, place, spot) is Vector3 at) SetField(spot, "DpsHole.At", at);
            SetField(spot, "DpsHole.Mid", now.Mid);
        }
        else if (part is "Mid" or "MidAlong") SetField(spot, "DpsHole.Mid", now.Mid);
        else if (part == "Inside") SetField(spot, "DpsHole.Inside", now.Inside);
    }

    public float? HoleDefault(int place, string part, int axis) =>
        Field(HoleDefaultObject(place), "DpsHole." + part) is { } v ? Part(v, axis) : null;

    private static float Part(object? v, int axis) => v switch
    {
        float f => f,
        Vector3 x => axis switch { 0 => x.X, 1 => x.Y, _ => x.Z },
        _ => 0f,
    };

    public void SetHoleValue(int place, string part, int axis, float value)
    {
        if (Spot(place, true) is not { } spot || Member("DpsHole." + part) is not FieldInfo f) return;
        try
        {
            KeepHole(place, spot, part);
            innerSeen.Place = -1;
            if (f.FieldType == typeof(float)) f.SetValue(spot, value);
            else if (f.GetValue(spot) is Vector3 v)
            {
                // read whole, one axis changed, written whole
                if (axis == 0) v.X = value; else if (axis == 1) v.Y = value; else v.Z = value;
                f.SetValue(spot, v);
            }
            Call("Plugin.Save");
            AfterEditingWrite(false);
        }
        catch (Exception e)
        {
            Fail("DpsHole." + part, e);
        }
    }

    public bool HoleIsDefault(int place)
    {
        var now = Spot(place, false);
        var def = HoleDefaultObject(place);
        if (now == null || def == null) return true;
        return HoleParts.All(p => (Field(now, "DpsHole." + p), Field(def, "DpsHole." + p)) switch
        {
            (float a, float b) => MathF.Abs(a - b) < 1e-5f,
            (Vector3 a, Vector3 b) => Vector3.DistanceSquared(a, b) < 1e-10f,
            _ => true,
        });
    }

    public void ResetHole(int place)
    {
        if (Spots(true) is not { } spots || HoleDefaultObject(place) is not { } def) return;
        spots.SetValue(def, place);
        Call("Plugin.Save");
        AfterEditingWrite(false);
    }

    private object? CopyHole(object? hole) => hole == null ? null : Call("Plugin.CopyHole", hole);

    public HoleSnapshot? TakeHoles()
    {
        var spots = Spots(false);
        var copy = new object?[3];
        for (var i = 0; i < 3; i++) copy[i] = CopyHole(spots?.GetValue(i));
        return Available ? new HoleSnapshot(copy) : null;
    }

    public void PutHoles(HoleSnapshot snapshot)
    {
        if (SettingsObject(false) is not { } cfg || HolesField is not { } f) return;
        try
        {
            var fresh = Array.CreateInstance(f.FieldType.GetElementType()!, 3);
            // copied again, so the snapshot stays as it was
            for (var i = 0; i < 3; i++) fresh.SetValue(CopyHole(snapshot.Holes[i]), i);
            f.SetValue(cfg, fresh);
            Call("Plugin.Save");
            AfterEditingWrite(false);
        }
        catch (Exception e)
        {
            Fail("Settings.DpsHoles", e);
        }
    }

    private IList? HolePresetList()
    {
        var cfg = MainConfig;
        if (cfg == null || Member("Settings.HolePresets") is not FieldInfo f) return null;
        try
        {
            if (f.GetValue(cfg) is not IList list)
            {
                list = (IList)Activator.CreateInstance(f.FieldType)!;
                f.SetValue(cfg, list);
            }
            return list;
        }
        catch (Exception e)
        {
            Fail("Settings.HolePresets", e);
            return null;
        }
    }

    public IReadOnlyList<string>? HolePresets()
    {
        if (!HolesHere || !Has("HolePreset.Name") || !Has("HolePreset.Holes") || HolePresetList() is not { } list) return null;
        return Items(list).Select(p => Field(p, "HolePreset.Name") as string ?? "").ToList();
    }

    public int HolePresetPicked => Get("Plugin.holePresetPicked") as int? ?? -1;

    /// <summary>as slappy's own bar (HolePresets.cs:50): into the edited character, said in chat</summary>
    public void LoadHolePreset(int index)
    {
        if (HolePresetList() is not { } list || index < 0 || index >= list.Count) return;
        var preset = list[index]!;
        var saved = Field(preset, "HolePreset.Holes") as Array;
        var spots = new object?[3];
        for (var h = 0; h < 3; h++)
            spots[h] = saved is { Length: 3 } && saved.GetValue(h) is { } one && Field(one, "DpsHole.Set") is true ? one : HoleDefaultObject(h);
        PutHoles(new HoleSnapshot(spots));
        Set("Plugin.holePresetPicked", index);
        var name = Field(preset, "HolePreset.Name") as string ?? "";
        var editing = SceneMode ? Get("Plugin.gposeEditing") as nint? ?? 0 : 0;
        Call("Plugin.Say", $"[Slappy & Grabby] hole preset \"{name}\" loaded{(editing != 0 ? $" for {NameOf(editing)}" : "")}.");
    }

    public void SaveHolePreset(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || HolePresetList() is not { } list || OwnerType("HolePreset") is not { } type) return;
        try
        {
            var preset = Activator.CreateInstance(type)!;
            (Member("HolePreset.Name") as FieldInfo)?.SetValue(preset, name);
            if (Field(preset, "HolePreset.Holes") is Array holes)
                for (var h = 0; h < 3; h++) holes.SetValue(CopyHole(Spot(h, false)), h);
            var existing = -1;
            for (var i = 0; i < list.Count; i++)
                if (Field(list[i], "HolePreset.Name") as string == name) { existing = i; break; }
            if (existing >= 0) list[existing] = preset;
            else list.Add(preset);
            Set("Plugin.holePresetPicked", existing >= 0 ? existing : list.Count - 1);
            Call("Plugin.Save");
            Call("Plugin.Say", $"[Slappy & Grabby] hole preset \"{name}\" saved.");
        }
        catch (Exception e)
        {
            Fail("HolePreset.new", e);
        }
    }

    public void DeleteHolePreset(int index)
    {
        if (HolePresetList() is not { } list || index < 0 || index >= list.Count) return;
        var gone = Field(list[index], "HolePreset.Name") as string ?? "";
        var picked = HolePresetPicked;
        list.RemoveAt(index);
        if (picked == index) Set("Plugin.holePresetPicked", -1);
        else if (picked > index) Set("Plugin.holePresetPicked", picked - 1);
        Call("Plugin.Save");
        Call("Plugin.Say", $"[Slappy & Grabby] hole preset \"{gone}\" deleted.");
    }
}
