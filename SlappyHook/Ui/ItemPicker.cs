using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

/// <summary>
/// a gear piece for one body part, picked from slappy's list with a search: the undress page and the chastity cages.
/// long names get cut, hover shows all of it
/// </summary>
public static class ItemPicker
{
    public const int MostShown = 150;
    private static string find = "";

    /// <summary>shown is what the closed dropdown says, placeholder greys it. right click picks nothing</summary>
    public static bool Draw(string id, int slot, uint current, string shown, bool placeholder, float width, Wardrobe wardrobe, out uint picked,
        bool rightClickNothing = true)
    {
        picked = current;
        var done = false;
        var text = Fit.Phrase("", shown, "", ComboRoom(width), out var cut);
        ImGui.SetNextItemWidth(width);
        // the search stays on top
        ImGui.SetNextWindowSizeConstraints(Vector2.Zero, new Vector2(float.MaxValue, 360 * S));
        using var combo = Gui.Combo(id, text, placeholder: placeholder);
        var clears = rightClickNothing && current != 0;
        if (ImGui.IsItemHovered() && (cut || clears)) Gui.Tip(((cut ? shown + "\n" : "") + (clears ? Words.RightClickNothing : "")).TrimEnd());
        if (clears && ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            picked = 0;
            return true;
        }
        if (!combo) return false;
        if (ImGui.IsWindowAppearing()) { find = ""; ImGui.SetKeyboardFocusHere(); }
        var listW = MathF.Max(width, 260 * S);
        Gui.Input("##findclothes", Words.SearchClothes, ref find, 64, listW);
        using var list = ImRaii.Child("##clothes", new Vector2(listW, 300 * S), false);
        if (!list) return false;
        if (rightClickNothing && ImGui.Selectable(Words.Nothing, current == 0)) { picked = 0; done = true; ImGui.CloseCurrentPopup(); }
        if (!wardrobe.Items.TryGetValue(slot, out var items)) return done;
        var count = 0;
        foreach (var (itemId, itemName) in items)
        {
            if (find.Length > 0 && !itemName.Contains(find, StringComparison.OrdinalIgnoreCase)) continue;
            if (++count > MostShown) { Gui.TxtDim(Words.MoreClothes); break; }
            if (ImGui.Selectable($"{itemName}##{itemId}", itemId == current)) { picked = itemId; done = true; ImGui.CloseCurrentPopup(); }
        }
        return done;
    }
}
