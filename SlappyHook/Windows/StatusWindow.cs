using System;
using System.Linq;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>/slappyhook: is slappy found, does everything we use still exist in it, and a report to paste in a bug report</summary>
public sealed class StatusWindow : Window
{
    private readonly ReflectionSlappy slappy;
    private readonly SlappyBridge bridge;
    private readonly Configuration config;
    private readonly string version;
    private readonly Action openMain;

    private (int, int) pushed;
    private float left;
    private bool windowsOpen;
    private long copiedUntil;
    private object? checkedFor;
    private (string[] Missing, string[] Newer) parts = (Array.Empty<string>(), Array.Empty<string>());

    private static float W => 320 * S;
    private static float ValueX => W * 0.42f;
    private static Theme T => Theme.Current;

    public StatusWindow(ReflectionSlappy slappy, SlappyBridge bridge, Configuration config, string version, Action openMain)
        : base(Words.StatusTitle + "###SlappyHookStatus", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoCollapse)
    {
        this.slappy = slappy;
        this.bridge = bridge;
        this.config = config;
        this.version = version;
        this.openMain = openMain;
    }

    public override void PreDraw()
    {
        ImGui.SetNextWindowContentSize(new Vector2(W + CardPad * 2, 0));
        pushed = T.PushWindow(WindowName);
    }

    public override void PostDraw() => Theme.PopWindowStyle(pushed);

    public override void Draw()
    {
        // slappy can be reloaded or updated while this is open
        if (!ReferenceEquals(checkedFor, bridge.Instance))
        {
            checkedFor = bridge.Instance;
            parts = slappy.MissingMembers();
        }
        PadIn();
        left = ImGui.GetCursorPosX();
        BeginCard(T.Settings, W);
        try
        {
            Headline();
            Next();
            Facts();
            Next();
            Switches();
            if (slappy.Available)
            {
                Next();
                WindowList();
            }
            Next();
            Buttons();
        }
        finally
        {
            EndCard(rule: false, last: true);
            PadOut();
        }
        if (Fit.Measuring) Measure();
    }

    private void Next()
    {
        EndCard(rule: false);
        BeginCard(T.Settings, W);
    }

    private void Headline()
    {
        var (icon, colour, text) = !slappy.Available ? (FontAwesomeIcon.TimesCircle, T.Bad, Words.StatusNoSlappy)
            : parts.Missing.Length > 0 ? (FontAwesomeIcon.ExclamationTriangle, T.Wait, Words.StatusParts)
            : (FontAwesomeIcon.CheckCircle, T.Good, Words.StatusGood);
        ImGui.SetCursorPosX(left);
        IconText(icon, H, colour: colour);
        ImGui.SameLine(left + H + Gap);
        RowText(text);
        ImGui.SameLine(left + W - H);
        if (Icon("##look", FontAwesomeIcon.SyncAlt, Words.LookAgain))
        {
            bridge.Refresh();
            checkedFor = null;
        }
        var more = !slappy.Available ? bridge.Status : parts.Missing.Length > 0 ? Words.StatusPartsText : null;
        if (more == null) return;
        ImGui.SetCursorPosX(left);
        ImGui.PushTextWrapPos(left + W);
        TxtDim(more);
        ImGui.PopTextWrapPos();
    }

    private void Facts()
    {
        Fact("SlappyHook", version);
        Fact("Slappy", bridge.Version is { } v ? v + (bridge.IsDev ? Words.DevBuild : "") : Words.NoVersion);
        if (!slappy.Available) return;
        Fact(Words.AdultRow, MainWindow.AdultOn ? Words.StatusOn : Words.StatusOff, MainWindow.AdultOn ? null : AdultGuard.Why);
        Fact(Words.PartsRow, parts.Missing.Length == 0 ? Words.PartsNone : parts.Missing.Length.ToString(), PartsTip());
    }

    private void Fact(string label, string value, string? tip = null)
    {
        ImGui.SetCursorPosX(left);
        RowText(label, dim: true);
        ImGui.SameLine(left + ValueX);
        RowText(value);
        Fit.Check(label, ValueX - Gap);
        Fit.Check(value, W - ValueX);
        Tip(tip);
    }

    private string? PartsTip()
    {
        string Some(string head, string[] names) =>
            head + "\n" + string.Join("\n", names.Take(12)) + (names.Length > 12 ? $"\n+ {names.Length - 12}" : "");
        var lines = new[]
        {
            parts.Missing.Length > 0 ? Some(Words.PartsTipLine, parts.Missing) : null,
            parts.Newer.Length > 0 ? Some(Words.PartsNewer, parts.Newer) : null,
        }.Where(x => x != null).ToArray();
        return lines.Length == 0 ? null : string.Join("\n\n", lines);
    }

    private void Switches()
    {
        ImGui.SetCursorPosX(left);
        var replace = config.ReplaceMainWindow;
        if (Check(Words.ReplaceWindows, ref replace))
        {
            config.ReplaceMainWindow = replace;
            config.Save();
        }
        Tip(Words.ReplaceWindowsTip);
        ImGui.SetCursorPosX(left);
        var debug = config.DebugMode;
        if (Check(Words.DebugModeLabel, ref debug))
        {
            config.DebugMode = DebugMode.On = debug;
            config.Save();
        }
        Tip(Words.DebugModeTip);
    }

    private void WindowList()
    {
        ImGui.SetCursorPosX(left);
        if (Opener("##windows", Words.SlappyWindows, new Vector2(W, H), windowsOpen)) windowsOpen = !windowsOpen;
        Tip(Words.SlappyWindowsTip);
        if (!windowsOpen) return;
        ImGui.SetCursorPosX(left);
        using var list = ImRaii.Child("##list", new Vector2(W, 160 * S), false, ImGuiWindowFlags.NoBackground);
        if (!list) return;
        var end = ImGui.GetContentRegionAvail().X;
        var room = end - Fit.Width(Words.WindowOpen) - Gap * 2;
        foreach (var (_, w) in bridge.Windows().OrderByDescending(x => x.Window.IsOpen).ThenBy(x => x.Window.WindowName))
        {
            var name = w.WindowName.Split("###")[0];
            if (name.Length == 0) name = w.WindowName.TrimStart('#');
            RowText(Fit.Phrase("", name, "", room, out var cut), dim: !w.IsOpen);
            if (cut) Tip(name);
            if (!w.IsOpen) continue;
            ImGui.SameLine(end - Fit.Width(Words.WindowOpen));
            RowText(Words.WindowOpen, colour: T.Good);
        }
    }

    private void Buttons()
    {
        var size = new Vector2((W - Gap) / 2, H);
        ImGui.SetCursorPosX(left);
        if (Button("##copy", null, Environment.TickCount64 < copiedUntil ? Words.ReportCopied : Words.CopyReport, size))
        {
            ImGui.SetClipboardText(Report());
            copiedUntil = Environment.TickCount64 + 2000;
        }
        Tip(Words.CopyReportTip);
        ImGui.SameLine(0, Gap);
        if (Button("##open", null, Words.OpenSlappyHook, size)) openMain();
    }

    /// <summary>goes in public bug reports, so never character names, sync codes or folders in here</summary>
    private string Report()
    {
        var text = new StringBuilder();
        text.AppendLine($"SlappyHook {version}");
        text.AppendLine($"Slappy {bridge.Version ?? "not found"}{(bridge.IsDev ? " (dev build)" : "")}, {(slappy.Available ? slappy.Enabled ? "on" : "off" : "not loaded")}");
        text.AppendLine($"18+ {(MainWindow.AdultOn ? "on" : "off")}, replacing windows {(config.ReplaceMainWindow ? "on" : "off")}, dalamud theme {(config.UseDalamudTheme ? "on" : "off")}, ui scale {S:0.##}");
        text.AppendLine("missing: " + (parts.Missing.Length == 0 ? "none" : string.Join(", ", parts.Missing)));
        if (parts.Newer.Length > 0) text.AppendLine("needs a newer slappy: " + string.Join(", ", parts.Newer));
        var open = bridge.Windows().Where(x => x.Window.IsOpen).Select(x => x.Window.WindowName.Split("###")[^1]).ToArray();
        text.Append("slappy windows open: " + (open.Length == 0 ? "none" : string.Join(", ", open)));
        return text.ToString();
    }

    private static void Measure()
    {
        foreach (var t in new[] { Words.StatusGood, Words.StatusParts, Words.StatusNoSlappy }) Fit.Check(t, W - H * 2 - Gap * 2);
        foreach (var t in new[] { Words.CopyReport, Words.ReportCopied, Words.OpenSlappyHook }) Fit.Check(t, (W - Gap) / 2 - Pad * 2);
        foreach (var t in new[] { Words.ReplaceWindows, Words.DebugModeLabel }) Fit.Check(t, W - SettingsDrawer.BoxWidth);
        Fit.Check("0.1.99999.99" + Words.DevBuild, W - ValueX);
        Fit.CheckWrapped(Words.StatusPartsText, W, 3);
        Fit.CheckWrapped(Words.CopyReportTip, 320 * S, 2);
    }
}
