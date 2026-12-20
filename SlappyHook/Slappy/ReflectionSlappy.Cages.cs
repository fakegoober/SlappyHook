using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SlappyHook.Slappy;

// chastity cages: gear pieces slappy counts as a soft penis (Cages.cs, 0.1.1610). always your own settings
public sealed partial class ReflectionSlappy
{
    public bool CagesHere => Has("Settings.Cages") && Has("CageSetup.On") && Has("CageSetup.Slot") && Has("CageSetup.Hole") && Has("Plugin.CageSlots");

    private IList? CageList() => CagesHere ? ConfigValue("Settings.Cages") as IList : null;

    private object? CageAt(int index) => CageList() is { } list && index >= 0 && index < list.Count ? list[index] : null;

    public IReadOnlyList<(int Slot, string Name)> CageSlots()
    {
        var slots = new List<(int, string)>();
        foreach (var s in Items(Get("Plugin.CageSlots")))
            if (Field(s, "Tuple.Item1") is int slot && Field(s, "Tuple.Item3") is string name) slots.Add((slot, name));
        return slots;
    }

    public IReadOnlyList<Cage>? Cages()
    {
        if (CageList() is not { } list) return null;
        Call("Plugin.LoadWearables");
        var me = selfAddress();
        var worn = me != 0 && Has("Plugin.CageWorn") ? Call("Plugin.CageWorn", me, list) : null;
        var cages = new List<Cage>();
        foreach (var c in Items(list))
        {
            var model = Field(c, "CageSetup.Model") as ushort? ?? 0;
            var variant = Field(c, "CageSetup.Variant") as byte? ?? 0;
            var item = Field(c, "CageSetup.Item") as uint? ?? 0;
            cages.Add(new Cage(
                Field(c, "CageSetup.On") is true, Call("Plugin.CageName", c) as string ?? "", Field(c, "CageSetup.Slot") as int? ?? 7, item,
                item != 0 && model == 0, model != 0 && Call("Plugin.InvisiblePiece", model, variant) is true,
                Field(c, "CageSetup.Hole") as Vector3? ?? Vector3.Zero, Field(c, "CageSetup.Pitch") as float? ?? 0, Field(c, "CageSetup.Yaw") as float? ?? 0,
                Field(c, "CageSetup.Drip") as Vector3? ?? Vector3.Zero, worn != null && ReferenceEquals(worn, c)));
        }
        return cages;
    }

    private void CageChanged()
    {
        Call("Plugin.Save");
    }

    public void AddCage()
    {
        if (CageList() is not { } list) return;
        var type = list.GetType().GetGenericArguments().FirstOrDefault();
        if (type == null) return;
        try
        {
            list.Add(Activator.CreateInstance(type));
            CageChanged();
        }
        catch (Exception e)
        {
            Fail("Settings.Cages", e);
        }
    }

    public void RemoveCage(int index)
    {
        if (CageList() is not { } list || index < 0 || index >= list.Count) return;
        list.RemoveAt(index);
        CageChanged();
    }

    public void SetCageOn(int index, bool on)
    {
        if (CageAt(index) is not { } c) return;
        SetField(c, "CageSetup.On", on);
        CageChanged();
    }

    /// <summary>another body part forgets the piece, as slappy's dropdown does</summary>
    public void SetCageSlot(int index, int slot)
    {
        if (CageAt(index) is not { } c || Field(c, "CageSetup.Slot") as int? == slot) return;
        SetField(c, "CageSetup.Slot", slot);
        SetField(c, "CageSetup.Item", 0u);
        SetField(c, "CageSetup.Model", (ushort)0);
        SetField(c, "CageSetup.Variant", (byte)0);
        SetField(c, "CageSetup.Name", string.Empty);
        CageChanged();
    }

    public void SetCagePiece(int index, uint item)
    {
        if (CageAt(index) is not { } c) return;
        Call("Plugin.CagePick", c, item);
        CageChanged();
    }

    public void CageFromWorn(int index)
    {
        var me = selfAddress();
        if (CageAt(index) is not { } c || me == 0) return;
        Call("Plugin.CagePickWorn", me, c);
        CageChanged();
    }

    public void SetCagePlace(int index, Vector3 hole, float pitch, float yaw, Vector3 drip)
    {
        if (CageAt(index) is not { } c) return;
        SetField(c, "CageSetup.Hole", hole);
        SetField(c, "CageSetup.Pitch", pitch);
        SetField(c, "CageSetup.Yaw", yaw);
        SetField(c, "CageSetup.Drip", drip);
        CageChanged();
    }

    public (Vector3 Hole, Vector3 Way, Vector3? Drip)? CagePoints(int index)
    {
        var me = selfAddress();
        if (CageAt(index) is not { } c || me == 0 || !Has("Plugin.CageHole")) return null;
        // out values come back in the array
        var hole = new object?[] { me, c, false, null, null };
        if (Call("Plugin.CageHole", hole) is not true || hole[3] is not Vector3 at || hole[4] is not Vector3 way) return null;
        var drip = new object?[] { me, c, true, null, null };
        return (at, way, Call("Plugin.CageHole", drip) is true && drip[3] is Vector3 d ? d : null);
    }
}
