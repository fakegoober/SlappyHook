using Dalamud.Bindings.ImGui;

namespace SlappyHook.Ui;

/// <summary>brings a window and what's attached to it to the front together</summary>
public struct Attached
{
    private int last;

    public void Stack(ImGuiWindowPtr window, bool focused, bool partFocused, bool appeared, params string[] parts)
    {
        if (window.IsNull || ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel)) return;   // never over an open dropdown
        var now = focused ? 1 : partFocused ? 2 : 0;
        if (now == last && !appeared) return;
        last = now;
        if (now == 0 && !appeared) return;
        if (now == 2) ImGuiP.BringWindowToDisplayFront(window);
        foreach (var name in parts)
        {
            var w = ImGuiP.FindWindowByName(name);
            if (!w.IsNull) ImGuiP.BringWindowToDisplayBehind(w, window);
        }
    }
}
