using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace SlappyHook.Slappy;

/// <summary>slappy's undress settings: slot to piece, and slot to the piece it comes off with</summary>
public sealed partial class ReflectionSlappy
{
    private Wardrobe? wardrobe;

    public Wardrobe? Wardrobe()
    {
        if (wardrobe != null) return wardrobe;
        if (!Has("Plugin.LoadWearables")) return null;
        Call("Plugin.LoadWearables");
        if (Get("Plugin.wearables") is not IDictionary bySlot) return null;
        var items = new Dictionary<int, IReadOnlyList<(uint, string)>>();
        var names = new Dictionary<int, IReadOnlyDictionary<uint, string>>();
        foreach (DictionaryEntry e in bySlot)
        {
            if (e.Key is not int slot || e.Value is not IEnumerable xs) continue;
            var list = new List<(uint, string)>();
            var byId = new Dictionary<uint, string>();
            foreach (var x in xs)
                if (x is ITuple { Length: 2 } t && t[0] is uint id && t[1] is string n) { list.Add((id, n)); byId.TryAdd(id, n); }
            items[slot] = list;
            names[slot] = byId;
        }
        var dyes = new List<(byte, string, Vector4)>();
        if (Get("Plugin.dyes") is IEnumerable ds)
            foreach (var d in ds)
                if (d is ITuple { Length: 3 } t && t[0] is byte id && t[1] is string n && t[2] is Vector4 c) dyes.Add((id, n, c));
        // the game's sheets weren't ready, try again next time
        if (items.Count == 0) return null;
        return wardrobe = new Wardrobe { Items = items, Names = names, Dyes = dyes };
    }

    private IDictionary? Layer(bool underwear, string what) => GetSetting((underwear ? "Underwear" : "Undress") + what, true) as IDictionary;

    public ClothesPiece ClothesPiece(bool underwear, int slot)
    {
        if (Layer(underwear, "As") is not { } d || !d.Contains(slot) || d[slot] is not { } p) return default;
        var t = p.GetType();
        return new(t.GetField("Item")?.GetValue(p) is uint item ? item : 0, t.GetField("Dye1")?.GetValue(p) is byte d1 ? d1 : (byte)0,
            t.GetField("Dye2")?.GetValue(p) is byte d2 ? d2 : (byte)0);
    }

    public void SetClothesPiece(bool underwear, int slot, ClothesPiece piece)
    {
        if (Layer(underwear, "As") is not { } d) return;
        try
        {
            // slappy keeps no entry for nothing without dyes
            if (piece == default) d.Remove(slot);
            else
            {
                var type = d.GetType().GetGenericArguments()[1];
                var p = d.Contains(slot) && d[slot] is { } had ? had : Activator.CreateInstance(type)!;
                type.GetField("Item")?.SetValue(p, piece.Item);
                type.GetField("Dye1")?.SetValue(p, piece.Dye1);
                type.GetField("Dye2")?.SetValue(p, piece.Dye2);
                d[slot] = p;
            }
            Call("Plugin.Save");
        }
        catch (Exception e)
        {
            Fail("Settings.UndressAs", e);
        }
    }

    private int OwnPiece(int slot) => Call("Plugin.UndressSlotKnown", slot) is true ? slot : 0;

    public int ComesOffWith(bool underwear, int slot) =>
        Layer(underwear, "With") is { } d && d.Contains(slot) && d[slot] is int with ? with : OwnPiece(slot);

    public void SetComesOffWith(bool underwear, int slot, int with)
    {
        if (Layer(underwear, "With") is not { } d) return;
        try
        {
            // only kept if it isn't the slot's own
            if (with == OwnPiece(slot)) d.Remove(slot);
            else d[slot] = with;
            Call("Plugin.Save");
        }
        catch (Exception e)
        {
            Fail("Settings.UndressWith", e);
        }
    }
}
