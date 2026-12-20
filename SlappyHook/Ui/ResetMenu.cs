using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace SlappyHook.Ui;

/// <summary>the default, and how it's shown</summary>
public readonly record struct ResetTo(float Value, string Format);

/// <summary>right click on a value to put it back to slappy's default</summary>
public static class ResetMenu
{
    /// <summary>every menu drawn, for the self test</summary>
    public static readonly Dictionary<string, string> Drawn = new();

    /// <summary>call after the slider. true when reset was picked</summary>
    public static bool Draw(string id, string value, ResetTo reset) => Draw(id, value, SettingsDrawer.Show(reset.Format, reset.Value));

    /// <summary>for ticks and lists: value and shown are what the control shows now and at the default</summary>
    public static bool Draw(string id, string value, string shown)
    {
        var atDefault = value == shown;
        Drawn[id] = shown;
        var popupId = "##resetmenu" + id;
        if (ImGui.IsItemHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) ImGui.OpenPopup(popupId);
        using var popup = ImRaii.Popup(popupId);
        if (!popup) return false;
        bool picked;
        using (ImRaii.Disabled(atDefault))
            picked = ImGui.Selectable(Words.ResetToDefault(shown));
        if (atDefault) Gui.Tip(Words.AlreadyDefault);
        return picked && !atDefault;
    }
}
