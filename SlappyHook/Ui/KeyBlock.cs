using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

/// <summary>an action's keys and command in its own window. the same settings as on the keybinds page</summary>
public static class KeyBlock
{
    /// <summary>slappy's number for the key, and our name if it needs another</summary>
    public readonly record struct KeyLine(int Which, string Given)
    {
        public string Label => Words.Renamed(Given);
    }

    /// <summary>for a key that couldn't be waited for</summary>
    public static Action<string>? Log { get; set; }

    private static int owner, drawnFrame;
    private static string copied = "";
    private static DateTime copiedAt;

    private static (string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip)? Find(int which) =>
        Words.Keys.Any(k => k.Which == which) ? Words.Keys.First(k => k.Which == which) : null;

    /// <summary>stops waiting when the window closed</summary>
    public static void Tick(ISlappy slappy)
    {
        if (owner == 0 || drawnFrame >= ImGui.GetFrameCount() - 1) return;
        if (slappy.CapturingKey == owner) slappy.CancelCapture();
        owner = 0;
    }

    private static float Pad => ImGui.GetStyle().FramePadding.X;
    private static float Col(KeyLine[] keys) => Pad + keys.Select(k => k.Label).Append(Words.CommandWord).Max(Fit.Width) + Gap * 2;
    private static float ModeW => ImGui.GetFrameHeight();
    /// <summary>room for a long one like "Ctrl+Shift+Numpad 0"</summary>
    private static float KeyLeast => Fit.Width(LongKey) + 12 * S;
    private const string LongKey = "Ctrl+Shift+Numpad 0";

    private static float Rest(KeyLine[] keys) => KeyLeast + (keys.Any(k => Find(k.Which)?.Toggle != null) ? ModeW + Gap : 0) + ImGui.GetFrameHeight() + Gap;

    /// <summary>names next to the keys if they fit, else above</summary>
    private static bool Beside(KeyLine[] keys, string command, float width) =>
        Col(keys) + MathF.Max(Rest(keys), Fit.Width(command) + Gap + ImGui.GetFrameHeight()) <= width;

    public static float Need(KeyLine[] keys, string command) => MathF.Max(Rest(keys), Fit.Width(command) + Gap + ImGui.GetFrameHeight());

    /// <summary>dry sets nothing. tour is the action tutorial: two keys a row, names above, no hold or toggle</summary>
    public static void Draw(ISlappy slappy, KeyLine[] keys, string command, float x0, float width, bool dry, string? noKey = null, bool tour = false)
    {
        drawnFrame = ImGui.GetFrameCount();
        if (Fit.Measuring) Measure(keys, command, width, noKey, tour);
        if (owner != 0)
        {
            if (slappy.CapturingKey != owner) owner = 0;   // a key was set, esc, or the keybinds page took over
            else slappy.CaptureTick();
        }
        var beside = Beside(keys, command, width);
        var col = beside ? Col(keys) : 0;
        var h = ImGui.GetFrameHeight();
        var shown = keys.Where(k => Find(k.Which) is { } f && slappy.HasSetting(f.Field) && (!Words.AdultKey(k.Which) || Windows.MainWindow.AdultOn)).ToArray();
        if (shown.Length == 0 && noKey != null)
        {
            ImGui.SetCursorPosX(x0 + Pad);
            ImGui.PushTextWrapPos(x0 + width - Pad);
            TxtDim(noKey);
            ImGui.PopTextWrapPos();
        }
        var grid = tour && shown.Length > 1;
        var cellW = grid ? MathF.Floor((width - Gap) / 2) : width;
        var rowY = ImGui.GetCursorPosY();
        for (var i = 0; i < shown.Length; i++)
        {
            var k = shown[i];
            var f = Find(k.Which)!.Value;
            using var id = ImRaii.PushId("key" + k.Which);
            var cx = x0;
            var cw = width;
            if (grid)
            {
                var whole = i == shown.Length - 1 && i % 2 == 0;
                cx = x0 + (whole || i % 2 == 0 ? 0 : cellW + Gap);
                cw = whole ? width : cellW;
                ImGui.SetCursorPos(new Vector2(cx + Pad, rowY));
                RowText(k.Label, dim: true);
                Tip(f.Tip);
                ImGui.SetCursorPosX(cx);
            }
            else
            {
                ImGui.SetCursorPosX(x0 + Pad);
                RowText(k.Label, dim: !beside);
                Tip(f.Tip);
                if (beside) ImGui.SameLine(x0 + col);
                else ImGui.SetCursorPosX(x0);
            }
            var cellCol = grid ? 0 : col;
            DrawKey(slappy, k, f, cx, cw, cellCol, h, dry, tour);
            if (grid && (i % 2 == 1 || i == shown.Length - 1)) rowY = ImGui.GetCursorPosY();
        }
        // no command in the tutorial's grab step
        if (command.Length == 0) return;
        ImGui.SetCursorPosX(x0 + Pad);
        RowText(Words.CommandWord, dim: !beside);
        if (beside) ImGui.SameLine(x0 + col);
        else ImGui.SetCursorPosX(x0);
        var room = width - col - h - Gap;
        var cmd = Fit.Phrase("", command, "", room, out var cmdCut);
        RowText(cmd, dim: true);
        if (cmdCut) Tip(command);
        ImGui.SameLine(x0 + width - h);
        var just = copied == command && (DateTime.UtcNow - copiedAt).TotalSeconds < 1.5;
        if (Icon("##copy" + command, just ? FontAwesomeIcon.Check : FontAwesomeIcon.Copy, just ? Words.CopiedWord : Words.CopyTip) && !dry)
        {
            ImGui.SetClipboardText(command);
            copied = command;
            copiedAt = DateTime.UtcNow;
        }
    }

    private static void DrawKey(ISlappy slappy, KeyLine k, (string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip) f,
        float x0, float width, float col, float h, bool dry, bool tour)
    {
        var combo = slappy.GetSetting(f.Field, true) as int? ?? 0;
        var capturing = owner == k.Which && slappy.CapturingKey == k.Which;
        var mode = !tour && f.Toggle != null && slappy.HasSetting(f.Toggle) ? f.Toggle : null;
        var keyW = width - col - h - Gap - (mode != null ? ModeW + Gap : 0);
        var text = capturing ? (slappy.CaptureSoFar != 0 ? Windows.SettingsTab.SoFar(slappy.KeyLabel(slappy.CaptureSoFar), keyW - 12 * S)
                : Fit.Width(Words.PressKeysEsc) <= keyW - 12 * S ? Words.PressKeysEsc : Words.PressKeysShort)
            : combo == 0 ? Words.NotSet : slappy.KeyLabel(combo);
        var label = Fit.Phrase("", text, "", keyW - 12 * S, out var cut);
        var p0 = ImGui.GetCursorScreenPos();
        // a ring, not lit
        if (Button("##key", null, "", new Vector2(keyW, h), bright: combo != 0 || capturing) && !dry)
        {
            if (capturing) { slappy.CancelCapture(); owner = 0; }
            else
            {
                slappy.StartCapture(k.Which);
                owner = slappy.CapturingKey == k.Which ? k.Which : 0;
                if (owner == 0) Log?.Invoke($"[keys] capture of {k.Which} did not start (guard: {slappy.CaptureRefused}, now waiting: {slappy.CapturingKey})");
            }
        }
        if (capturing) Gui.CaptureRing(p0, new Vector2(keyW, h), Theme.Current.Settings);
        Gui.KeyWords(p0, new Vector2(keyW, h), "", label, "", combo != 0 || capturing,
            capturing || ImGui.IsItemHovered() ? Theme.Current.Settings.Colour : null);
        var fixedPart = Words.KeyFixed(k.Which, slappy.KeyLabel(slappy.GetSetting("LeftHandKey", true) as int? ?? 0));
        Tip(capturing ? Words.PressKeysTip : Words.ClickToChange + "\n" + (cut ? text + "\n" : "") +
            ((fixedPart.Before ?? fixedPart.After) is { } part ? "\n" + Words.FixedPartTip(part) : ""));
        if (mode != null)
        {
            ImGui.SameLine(0, Gap);
            var toggle = slappy.GetSetting(mode, true) is true;
            if (Icon("##mode", FontAwesomeIcon.ToggleOn, null, lit: toggle, accent: Theme.Current.Settings) && !dry)
                slappy.SetSetting(mode, !toggle, main: true);
            Tip(Words.ToggleWord + ": " + Words.ToggleTip + "\n" + (toggle ? Words.ToggleNowOn : Words.ToggleNowOff));
        }
        ImGui.SameLine(x0 + width - h);
        if (combo != 0 && f.Clearable)
        {
            if (Icon("##clear", FontAwesomeIcon.Times, Words.Clear + ": " + Words.ClearKeyTip) && !dry) slappy.SetSetting(f.Field, 0, main: true);
        }
        else ImGui.Dummy(new Vector2(h, h));
    }

    public static void Measure(KeyLine[] keys, string command, float width, string? noKey = null, bool tour = false)
    {
        var beside = Beside(keys, command, width);
        var col = beside ? Col(keys) : 0;
        var grid = tour && keys.Length > 1;
        var cell = grid ? MathF.Floor((width - Gap) / 2) : width;
        foreach (var k in keys) Fit.Check(k.Label, grid ? cell - Pad : beside ? col - Gap - Pad : width - Pad);
        Fit.Check(Words.CommandWord, beside ? col - Gap - Pad : width - Pad);
        var h = ImGui.GetFrameHeight();
        var keyW = grid ? cell - h - Gap : width - col - h - Gap - (!tour && keys.Any(k => Find(k.Which)?.Toggle != null) ? ModeW + Gap : 0);
        // half a row, so long combinations get cut. the tooltip has all of it
        foreach (var t in grid ? new[] { Words.NotSet, Words.PressKeysShort } : new[] { Words.NotSet, Words.PressKeysShort, LongKey }) Fit.Check(t, keyW - 12 * S);
        if (command.Length > 0) Fit.Check(command, width - col - h - Gap);
        if (noKey != null) Fit.CheckWrapped(noKey, width - Pad * 2, 2);
    }
}
