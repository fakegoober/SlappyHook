using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// the clothes on the undress page: what each slot becomes, its dyes, and what it comes off with. naked and
/// underwear are two layers, like in slappy
/// </summary>
public sealed partial class SettingsTab
{
    private const int Facewear = 100;
    private const int MostClothesShown = 150;
    private int clothesLayer;
    private string clothesFind = "";
    private string dyeFind = "";

    private bool Underwear => clothesLayer == 1;

    private void ClothesBody(float width)
    {
        Segmented("##clotheslayer", Words.LayerNaked, Words.LayerUnderwear, ref clothesLayer);
        Gui.Tip(ImGui.IsItemHovered() ? Words.ClothesLayerTip : null);
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        Gui.TxtDim(Underwear ? Words.ClothesUnderwearNote : Words.ClothesNakedNote);
        var off = Underwear && !B("UnderwearOn");
        if (off) Gui.TxtDim(Words.UnderwearLayerOff);
        ImGui.PopTextWrapPos();
        if (slappy.Wardrobe() is not { } wardrobe)
        {
            Gui.TxtDim(Words.ClothesNotRead);
            return;
        }
        using var greyed = ImRaii.Disabled(off);
        var x0 = ImGui.GetCursorPosX();
        var square = ImGui.GetFrameHeight();
        var col = SlotColumn;
        foreach (var (slot, name) in Words.ClothesSlots)
        {
            using var id = ImRaii.PushId("slot" + slot);
            ImGui.SetCursorPosX(x0);
            SlotLabel(name, col);
            ImGui.SameLine(x0 + col);
            var piece = slappy.ClothesPiece(Underwear, slot);
            // facewear has no dyes, keep the room so the rest lines up
            if (slot == Facewear) ImGui.Dummy(new Vector2(square * 2 + Gap, square));
            else
            {
                if (DyeSquare("##dye1", piece.Dye1, square, wardrobe, out var d1)) slappy.SetClothesPiece(Underwear, slot, piece with { Dye1 = d1 });
                ImGui.SameLine(0, Gap);
                if (DyeSquare("##dye2", piece.Dye2, square, wardrobe, out var d2)) slappy.SetClothesPiece(Underwear, slot, piece with { Dye2 = d2 });
            }
            ImGui.SameLine(0, Gap * 2);
            var w = x0 + width - ImGui.GetCursorPosX();
            if (ItemDropdown(slot, piece.Item, w, wardrobe, out var item)) slappy.SetClothesPiece(Underwear, slot, piece with { Item = item });
        }
    }

    private void ComesOffWithBody(float width)
    {
        using var greyed = ImRaii.Disabled(Underwear && !B("UnderwearOn"));
        var x0 = ImGui.GetCursorPosX();
        var col = SlotColumn;
        foreach (var (slot, name) in Words.ClothesSlots)
        {
            using var id = ImRaii.PushId("with" + slot);
            ImGui.SetCursorPosX(x0);
            SlotLabel(name, col, Words.ComesOffWithTip);
            ImGui.SameLine(x0 + col);
            var with = slappy.ComesOffWith(Underwear, slot);
            ImGui.SetNextItemWidth(width - col);
            using var combo = Gui.Combo("##with", WithName(with));
            if (!combo) continue;
            if (ImGui.Selectable(Words.StaysOn, with == 0)) slappy.SetComesOffWith(Underwear, slot, 0);
            foreach (var (pieceSlot, pieceName) in Words.ClothesPieces)
                if (ImGui.Selectable(Words.OffWith(pieceName), with == pieceSlot)) slappy.SetComesOffWith(Underwear, slot, pieceSlot);
        }
    }

    /// <summary>short names, so the dropdowns get the room</summary>
    private static float SlotColumn => Words.ClothesSlots.Max(c => Fit.Width(c.Name)) + Gap * 3;

    private static void SlotLabel(string name, float col, string? tip = null)
    {
        ImGui.AlignTextToFramePadding();
        Gui.Txt(name);
        Gui.Tip(tip != null && ImGui.IsItemHovered() ? tip : null);
        Fit.Check(name, col - Gap);
    }

    private static string WithName(int with) =>
        Words.ClothesPieces.FirstOrDefault(p => p.Slot == with) is { Name: { } n } ? Words.OffWith(n) : Words.StaysOn;

    /// <summary>click to pick a dye, right click for none</summary>
    private bool DyeSquare(string id, byte current, float size, Wardrobe wardrobe, out byte picked)
    {
        picked = current;
        var done = false;
        var dye = wardrobe.Dyes.FirstOrDefault(d => d.Id == current);
        var known = current != 0 && dye.Name != null;
        var at = ImGui.GetCursorScreenPos();
        if (ImGui.InvisibleButton(id, new Vector2(size, size))) { dyeFind = ""; ImGui.OpenPopup(id + "pick"); }
        var hovered = ImGui.IsItemHovered();
        var draw = ImGui.GetWindowDrawList();
        var r = 6 * S;
        draw.AddRectFilled(at, at + new Vector2(size, size), Theme.U32(known ? dye.Colour : T.Well), r);
        draw.AddRect(at, at + new Vector2(size, size), Theme.U32(hovered ? T.EdgeHover : T.Edge), r, ImDrawFlags.None, 1 * S);
        if (hovered)
        {
            Gui.Tip(known ? dye.Name : Words.NoDye);
            if (current != 0 && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) { picked = 0; done = true; }
        }
        using var popup = ImRaii.Popup(id + "pick");
        if (!popup) return done;
        var listW = 220 * S;
        if (ImGui.IsWindowAppearing()) ImGui.SetKeyboardFocusHere();
        Gui.Input("##finddye", Words.SearchDyes, ref dyeFind, 32, listW);
        using var list = ImRaii.Child("##dyes", new Vector2(listW, 280 * S), false);
        if (!list) return done;
        if (ImGui.Selectable(Words.NoDye, current == 0)) { picked = 0; done = true; ImGui.CloseCurrentPopup(); }
        var swatch = ImGui.GetTextLineHeight();
        foreach (var (dyeId, name, colour) in wardrobe.Dyes)
        {
            if (dyeFind.Length > 0 && !name.Contains(dyeFind, StringComparison.OrdinalIgnoreCase)) continue;
            var p = ImGui.GetCursorScreenPos();
            ImGui.GetWindowDrawList().AddRectFilled(p, p + new Vector2(swatch, swatch), Theme.U32(colour), 3 * S);
            ImGui.Dummy(new Vector2(swatch, swatch));
            ImGui.SameLine(0, Gap * 2);
            if (ImGui.Selectable($"{name}##{dyeId}", dyeId == current)) { picked = dyeId; done = true; ImGui.CloseCurrentPopup(); }
        }
        return done;
    }

    /// <summary>with a search. long names get cut, hover shows all of it</summary>
    private bool ItemDropdown(int slot, uint current, float width, Wardrobe wardrobe, out uint picked)
    {
        picked = current;
        var done = false;
        var name = current == 0 ? Words.Nothing : wardrobe.Name(slot, current) ?? $"#{current}";
        var shown = Fit.Phrase("", name, "", ComboRoom(width), out var cut);
        ImGui.SetNextItemWidth(width);
        // the search stays on top
        ImGui.SetNextWindowSizeConstraints(Vector2.Zero, new Vector2(float.MaxValue, 360 * S));
        using var combo = Gui.Combo("##item", shown, placeholder: current == 0);
        // right click for nothing
        if (ImGui.IsItemHovered() && (cut || current != 0)) Gui.Tip(((cut ? name + "\n" : "") + (current != 0 ? Words.RightClickNothing : "")).TrimEnd());
        if (current != 0 && ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            picked = 0;
            return true;
        }
        if (!combo) return false;
        if (ImGui.IsWindowAppearing()) { clothesFind = ""; ImGui.SetKeyboardFocusHere(); }
        var listW = MathF.Max(width, 260 * S);
        Gui.Input("##findclothes", Words.SearchClothes, ref clothesFind, 64, listW);
        using var list = ImRaii.Child("##clothes", new Vector2(listW, 300 * S), false);
        if (!list) return false;
        if (ImGui.Selectable(Words.Nothing, current == 0)) { picked = 0; done = true; ImGui.CloseCurrentPopup(); }
        if (!wardrobe.Items.TryGetValue(slot, out var items)) return done;
        var count = 0;
        foreach (var (itemId, itemName) in items)
        {
            if (clothesFind.Length > 0 && !itemName.Contains(clothesFind, StringComparison.OrdinalIgnoreCase)) continue;
            if (++count > MostClothesShown) { Gui.TxtDim(Words.MoreClothes); break; }
            if (ImGui.Selectable($"{itemName}##{itemId}", itemId == current)) { picked = itemId; done = true; ImGui.CloseCurrentPopup(); }
        }
        return done;
    }

    private void MeasureClothes(float width)
    {
        foreach (var (_, name) in Words.ClothesSlots) Fit.Check(name, SlotColumn - Gap);
        Fit.CheckWidth("clothes layer", SegmentedWidth(Words.LayerNaked, Words.LayerUnderwear), width);
        Fit.CheckWrapped(Words.ClothesNakedNote, width, 2);
        Fit.CheckWrapped(Words.ClothesUnderwearNote, width, 2);
        Fit.CheckWrapped(Words.UnderwearLayerOff, width, 2);
        Fit.CheckWrapped(Words.ClothesNotRead, width, 2);
        var square = ImGui.GetFrameHeight();
        Fit.Check(Words.Nothing, ComboRoom(width - SlotColumn - square * 2 - Gap * 3));
    }

    private void MeasureComesOffWith(float width)
    {
        foreach (var (_, name) in Words.ClothesSlots) Fit.Check(name, SlotColumn - Gap);
        foreach (var (_, name) in Words.ClothesPieces) Fit.Check(Words.OffWith(name), ComboRoom(width - SlotColumn));
        Fit.Check(Words.StaysOn, ComboRoom(width - SlotColumn));
    }
}
