using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>a strip of the main window's buttons, only their icons, there without the main window. off by default</summary>
public sealed class QuickBarOverlay
{
    private readonly ISlappy slappy;
    private readonly Configuration config;
    private readonly MainWindow main;
    private readonly Func<bool> inCombat;

    /// <summary>the bar's own settings page, the main window, the toybox</summary>
    public Action OpenSettings { get; init; } = () => { };
    public Action OpenMain { get; init; } = () => { };
    public Func<bool> MainOpen { get; init; } = () => false;
    public Action OpenToys { get; init; } = () => { };

    private bool moving, swapped;
    private string? dragged;

    /// <summary>for the self test: every button, clicks do nothing</summary>
    public bool Testing { get; set; }

    public QuickBarOverlay(ISlappy slappy, Configuration config, MainWindow main, Func<bool> inCombat)
    {
        this.slappy = slappy;
        this.config = config;
        this.main = main;
        this.inCombat = inCombat;
    }

    private static Theme T => Theme.Current;

    private static float SideOf(int size) => MathF.Round((size switch { 1 => 32, 2 => 40, _ => 26 }) * S);
    private static float IconOf(int size) => size switch { 1 => 1.25f, 2 => 1.5f, _ => 1 };

    /// <summary>after the windows, every frame</summary>
    public void Draw()
    {
        if (!Testing && (!config.QuickBar || !slappy.Available || config.QuickBarHideInCombat && inCombat())) { moving = false; return; }
        var items = Testing ? QuickBarItems.Shown.ToList() : QuickBarItems.On(config);
        var side = SideOf(config.QuickBarSize);
        var gap = MathF.Round(3 * S);
        var pad = MathF.Round(4 * S);
        var grip = config.QuickBarLocked && items.Count > 0 && !Testing ? 0 : MathF.Round(10 * S);
        var count = Math.Max(1, items.Count);
        var along = pad * 2 + grip + count * side + (count - 1) * gap;
        var across = pad * 2 + side;
        var size = config.QuickBarColumn ? new Vector2(across, along) : new Vector2(along, across);
        var screen = ImGui.GetMainViewport();
        // a part of the screen, so it stays there at another resolution. never past the edge
        var room = Vector2.Max(screen.Size - size, Vector2.One);
        var spot = Vector2.Clamp(new Vector2(config.QuickBarX, config.QuickBarY), Vector2.Zero, Vector2.One);
        ImGui.SetNextWindowPos(screen.Pos + Round(spot * room), ImGuiCond.Always);
        ImGui.SetNextWindowSize(size, ImGuiCond.Always);
        var pushed = T.PushWindow("Quick bar");
        using var style = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero).Push(ImGuiStyleVar.WindowMinSize, Vector2.One).Push(ImGuiStyleVar.WindowRounding, 7 * S);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
            ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBringToFrontOnFocus;
        try
        {
            if (ImGui.Begin("##slappyhookquickbar", flags)) Body(items, side, gap, pad, grip, room);
            ImGui.End();
        }
        finally { Theme.PopWindowStyle(pushed); }
    }

    private static Vector2 Round(Vector2 v) => new(MathF.Round(v.X), MathF.Round(v.Y));

    private void Body(List<string> items, float side, float gap, float pad, float grip, Vector2 room)
    {
        var column = config.QuickBarColumn;
        if (grip > 0) Grip(pad, side, grip, column, room);
        Vector2 At(int i) => column ? new Vector2(pad, pad + grip + i * (side + gap)) : new Vector2(pad + grip + i * (side + gap), pad);
        if (items.Count == 0)
        {
            ImGui.SetCursorPos(At(0));
            if (Button("##quickadd", FontAwesomeIcon.Plus, null, new Vector2(side, side), accent: T.Fun)) OpenSettings();
            Tip(Words.QuickBarEmpty);
            return;
        }
        var down = ImGui.IsMouseDown(ImGuiMouseButton.Left);
        var off = !Testing && !slappy.Enabled;
        // only carry asks what's going on
        var rows = !Testing && items.Contains(nameof(SlappyAction.Carry)) ? slappy.Now() : Array.Empty<NowRow>();
        // a button let go of after it was moved isn't clicked
        var quiet = Testing || swapped;
        for (var i = 0; i < items.Count; i++)
        {
            var id = items[i];
            Item(id, At(i), new Vector2(side, side), off, rows, quiet);
            if (ImGui.IsItemActivated()) dragged = id;
        }
        if (!down)
        {
            dragged = null;
            swapped = false;
        }
        else if (dragged is { } held && !config.QuickBarLocked && !Testing && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 6 * S))
        {
            // the place under the mouse, one swap a frame
            var mouse = ImGui.GetMousePos() - ImGui.GetWindowPos();
            var to = items.FindIndex(x => x != held && At(items.IndexOf(x)) is var a && mouse.X >= a.X && mouse.Y >= a.Y && mouse.X < a.X + side && mouse.Y < a.Y + side);
            if (to >= 0)
            {
                QuickBarItems.Swap(config, held, items[to]);
                swapped = true;
            }
        }
    }

    private void Item(string id, Vector2 at, Vector2 size, bool off, IReadOnlyList<NowRow> rows, bool quiet)
    {
        var scale = IconOf(config.QuickBarSize);
        if (QuickBarItems.Action(id) is { } action)
        {
            main.QuickTile(action, at, size, off, rows, scale, quiet);
            return;
        }
        ImGui.SetCursorPos(at);
        var (icon, lit, accent, go) = Look(id);
        // the main window opens with slappy off too
        var on = !off || id == QuickBarItems.Main;
        var clicked = FlatTile("##quick" + id, icon, null, size, lit, on, accent, scale);
        Tip(Words.QuickName(id) + (id == QuickBarItems.Stop ? "\n" + Words.StopAllTip : ""));
        if (clicked && on && !quiet) go();
    }

    private (FontAwesomeIcon Icon, bool Lit, Accent Accent, Action Go) Look(string id) => id switch
    {
        QuickBarItems.Main => (FontAwesomeIcon.WindowMaximize, MainOpen(), T.Together, OpenMain),
        QuickBarItems.Dps => (FontAwesomeIcon.SlidersH, main.DpsOpen(), T.Dps, main.ToggleDps),
        QuickBarItems.Toys => (FontAwesomeIcon.Shapes, false, T.Dps, OpenToys),
        _ => (FontAwesomeIcon.Stop, false, T.Now, slappy.StopAll),
    };

    /// <summary>its icon for the settings</summary>
    public static FontAwesomeIcon IconFor(string id) => id switch
    {
        QuickBarItems.Main => FontAwesomeIcon.WindowMaximize,
        QuickBarItems.Dps => FontAwesomeIcon.SlidersH,
        QuickBarItems.Toys => FontAwesomeIcon.Shapes,
        QuickBarItems.Stop => FontAwesomeIcon.Stop,
        _ => QuickBarItems.Action(id) is { } a ? MainWindow.ActionIcon(a) : FontAwesomeIcon.Question,
    };

    private void Grip(float pad, float side, float grip, bool column, Vector2 room)
    {
        ImGui.SetCursorPos(new Vector2(pad / 2, pad / 2));
        var p = ImGui.GetCursorScreenPos();
        var size = column ? new Vector2(side + pad, grip) : new Vector2(grip, side + pad);
        ImGui.InvisibleButton("##quickgrip", size);
        var held = ImGui.IsItemActive();
        var hovered = ImGui.IsItemHovered();
        if (!held) Tip(Words.QuickBarGrip);
        if (hovered || held) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
        var draw = ImGui.GetWindowDrawList();
        var colour = Theme.U32(held ? T.Text : hovered ? T.TileText : T.TextDim);
        for (var i = -1; i <= 1; i++)
            draw.AddCircleFilled(p + size / 2 + (column ? new Vector2(i * 6 * S, 0) : new Vector2(0, i * 6 * S)), 1.5f * S, colour);
        if (Testing) return;
        if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right)) OpenSettings();
        if (held && ImGui.GetIO().MouseDelta is var d && d != Vector2.Zero)
        {
            config.QuickBarX = Math.Clamp(config.QuickBarX + d.X / room.X, 0, 1);
            config.QuickBarY = Math.Clamp(config.QuickBarY + d.Y / room.Y, 0, 1);
            moving = true;
        }
        // saved once you let go
        if (held || !moving) return;
        moving = false;
        config.Save();
    }
}
