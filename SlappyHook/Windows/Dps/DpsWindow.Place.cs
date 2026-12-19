using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Interface;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// where the dps settings are and how big: docked to the main window, or on their own once you drag them
/// away
/// </summary>
public sealed partial class DpsWindow
{
    public MainWindow? Main { get; set; }

    /// <summary>the default and the least</summary>
    private static float WidthUnits => 376;
    private static float WidestUnits => 720;
    /// <summary>low enough for its section, high enough for the side tabs</summary>
    private float Least => MathF.Max(160 * S, side.TabsEnd);
    private float HeightUnits => config.DpsMainButtons ? 706 : 612;

    private Glide ownHeight, ownWidth;
    private bool sizing, toDefaultWidth, capped;
    private bool? wasAuto;
    private int appearedAt;
    private float autoWant;   // what the open section needs
    private float lastHeight;
    private bool onLeft, placed;
    private bool mainWasHeld;
    private Vector2? titleGrab;
    private Vector2 lastPos;
    public Vector2 LastPos => lastPos;
    public Vector2 LastSize { get; private set; }
    private bool movedByHand;
    private readonly TitleBarButton pin;

    /// <summary>this frame</summary>
    public bool Docked { get; private set; }

    public bool DockedLeft => onLeft;

    private TitleBarButton MakePin() => new()
    {
        Icon = FontAwesomeIcon.Unlink, IconOffset = new Vector2(2, 1), Priority = 0,
        Click = _ => SetDetached(!config.DpsDetached),
        ShowTooltip = () =>
        {
            using var tip = ImRaii.Tooltip();
            ImGui.TextUnformatted(config.DpsDetached ? Words.Attach : Words.Detach);
        },
    };

    private readonly TitleBarButton autoOpen, buttonsHere;

    private static TitleBarButton MakeSwitch(FontAwesomeIcon icon, int priority, string name, string tip, Func<bool> on, Action flip) => new()
    {
        Icon = icon, IconOffset = new Vector2(2, 1), Priority = priority,
        Click = _ => flip(),
        ShowTooltip = () =>
        {
            using var box = ImRaii.Tooltip();
            ImGui.PushTextWrapPos(320 * S);
            ImGui.TextUnformatted(name + (on() ? ": on\n" : ": off\n") + tip);
            ImGui.PopTextWrapPos();
        },
    };

    private bool AutoOpens => slappy.GetSetting("DpsAutoOpen", true) is true;

    private void FlipAutoOpen()
    {
        if (!Debugging) slappy.SetSetting("DpsAutoOpen", !AutoOpens, true);
    }

    /// <summary>the cards view starts with everything closed</summary>
    public override void OnOpen()
    {
        if (config.DpsSectionView == 1) config.DpsSection = "";
    }

    private void SetDetached(bool on)
    {
        config.DpsDetached = on;
        placed = false;
        config.Save();
    }

    private void Place()
    {
#if SELFTEST
        const string id = "###SlappyHookDps2Test";   // so your own window keeps its place
#else
        const string id = "###SlappyHookDps2";
#endif
        WindowName = (slappy.InGpose || TestGpose ? Words.GposeTitle : Words.DpsSettingsTitle) + id   /* (an own size: the window as before keeps its own) */;
        if (!TitleBarButtons.Contains(pin)) TitleBarButtons.AddRange(new[] { pin, buttonsHere, autoOpen });
        autoOpen.IconColor = AutoOpens ? T.ColouredHeadings ? T.Fun.Colour : T.Good : T.TextOff;
        buttonsHere.IconColor = config.DpsMainButtons ? T.SwitchedOn : T.TextOff;
        pin.Icon = config.DpsDetached ? FontAwesomeIcon.Link : FontAwesomeIcon.Unlink;
        Size = new Vector2(WidthUnits, HeightUnits);
        SizeCondition = ImGuiCond.FirstUseEver;
        // imgui keeps the size you drag. our own sizes go through the limits, so you can still drag the other edge
        var (narrow, wide, low, tall) = (WidthUnits, WidestUnits, 320f, 4000f);
        if (toDefaultWidth)
        {
            narrow = wide = MathF.Round(ownWidth.Step(WidthUnits * S)) / S;
            toDefaultWidth = ownWidth.Moving;
        }
        var appeared = drawnFrame < ImGui.GetFrameCount() - 1;
        if (appeared) appearedAt = ImGui.GetFrameCount();
        var auto = config.DpsSectionView == 0 && !config.DpsFolded;
        // remember the height to come back to
        if (wasFolded != null && wasFolded != config.DpsFolded && drawnFrame >= 0)
        {
            if (config.DpsFolded)
            {
                if (config.DpsSectionView != 0) config.DpsTall = lastHeight / S;
                ownHeight.Step(lastHeight, snap: true);
            }
            else unfolded = true;
        }
        wasFolded = config.DpsFolded;
        if (config.DpsFolded && foldWant > 0)
        {
            // down to the search row, with room for the side tabs
            low = tall = MathF.Round(ownHeight.Step(MathF.Max(foldWant, side.TabsEnd), ImGui.GetFrameCount() - appearedAt < 4)) / S;
            SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(narrow, low), MaximumSize = new Vector2(wide, tall) };
            Dock();
            return;
        }
        if (auto != wasAuto && wasAuto != null && !unfolded)
        {
            if (auto)
            {
                config.DpsTall = lastHeight / S;
                config.Save();
                autoWant = 0;
            }
            else if (config.DpsTall > 0) GlideTo(config.DpsTall * S);
            else DefaultHeight();
            ownHeight.Step(lastHeight, snap: true);
        }
        else if (unfolded && !auto)
        {
            if (config.DpsTall > 0) GlideTo(config.DpsTall * S);
            else DefaultHeight();
        }
        unfolded = false;
        wasAuto = auto;
        // once, for windows from before this default
        if (!config.DpsHeightFitted && config.DpsSectionView == 1) toList = true;
        if (toList && listWant > 0 && config.DpsSectionView == 1)
        {
            toList = false;
            if (!config.DpsHeightFitted)
            {
                config.DpsHeightFitted = true;
                config.Save();
            }
            var view = ImGui.GetMainViewport();
            GlideTo(Math.Clamp(listWant, Least, MathF.Max(Least, view.Pos.Y + view.Size.Y - lastPos.Y - Gap)));
        }
        if (auto && autoWant > 0)
        {
            var view = ImGui.GetMainViewport();
            var room = MathF.Max(Least, view.Pos.Y + view.Size.Y - lastPos.Y - Gap);
            capped = autoWant > room;
            // right away when it opens, gliding when you pick another section
            low = tall = MathF.Round(ownHeight.Step(Math.Clamp(autoWant, Least, room), ImGui.GetFrameCount() - appearedAt < 4)) / S;
        }
        else if (sizing)
        {
            low = tall = MathF.Round(ownHeight.Step(wantHeight)) / S;
            sizing = ownHeight.Moving;
        }
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(narrow, low), MaximumSize = new Vector2(wide, tall) };
        Dock();
    }

    private float wantHeight, foldWant;
    private bool unfolded;
    private bool? wasFolded;

    /// <summary>keeps the height to come back to</summary>
    private void Fold(bool fold)
    {
        if (config.DpsFolded == fold) return;
        config.DpsFolded = fold;
        config.Save();
    }

    private void GlideTo(float height)
    {
        ownHeight.Step(lastHeight, snap: true);
        wantHeight = height;
        sizing = true;
    }

    private bool toList;
    private float listWant, openBody;

    /// <summary>all cards closed, or the sidebar's default</summary>
    private void DefaultHeight()
    {
        config.DpsTall = 0;
        toList = config.DpsSectionView == 1;
        listWant = 0;   // measured on the next frame
        if (config.DpsSectionView == 2) GlideTo(HeightUnits * S);
    }

    private void ResetSize()
    {
        DefaultHeight();
        config.Save();
        ownWidth.Step(LastSize.X, snap: true);
        toDefaultWidth = true;
    }

    /// <summary>or the one imgui saved, before the first draw</summary>
    private float OwnWidth()
    {
        if (LastSize.X > 0) return LastSize.X;
        var saved = ImGuiP.FindWindowSettings(ImGuiP.ImHashStr(WindowName));
        return saved.IsNull || saved.Size.X <= 0 ? WidthUnits * S : Math.Clamp(saved.Size.X, WidthUnits * S, WidestUnits * S);
    }

    /// <summary>grows the window by what the buttons need</summary>
    private void ShowMainButtons(bool on)
    {
        var before = HeightUnits;
        config.DpsMainButtons = on;
        config.Save();
        var more = HeightUnits - before;
        // the dropdown view finds its own height
        if (config.DpsSectionView != 0) GlideTo(MathF.Max(320 * S, lastHeight + more * S));
        else if (config.DpsTall > 0) config.DpsTall = MathF.Max(320, config.DpsTall + more);
    }

    private void Dock()
    {
        Docked = !config.DpsDetached && Main is { IsOpen: true } && Main.DrawnFrame == ImGui.GetFrameCount();
        if (!Docked)
        {
            placed = false;
            return;
        }
        var screen = ImGui.GetMainViewport();
        var own = OwnWidth();
        // not while the main window is being dragged
        var held = ImGui.IsMouseDown(ImGuiMouseButton.Left);
        bool Right(float room) => Main!.WindowPos.X + Main.WindowSize.X + own + room <= screen.Pos.X + screen.Size.X;
        bool Left(float room) => Main!.WindowPos.X - own - room >= screen.Pos.X;
        if (!placed || (mainWasHeld && !held))
        {
            // where it was last dropped, unless it would go off screen
            onLeft = config.DpsDockLeft ? Left(0) || !Right(0) : !Right(0) && Left(0);
            placed = true;
        }
        // switch sides if it doesn't fit here any more
        else if (!held && (onLeft ? !Left(0) && Right(0) : !Right(0) && Left(0))) onLeft = !onLeft;
        mainWasHeld = held;
        ImGui.SetNextWindowPos(new Vector2(onLeft ? Main!.WindowPos.X - own : Main!.WindowPos.X + Main.WindowSize.X, Main.WindowPos.Y), ImGuiCond.Always);
    }

    /// <summary>null if it's not close enough</summary>
    private (Vector2 At, bool Left)? DockSpot(MainWindow main, Vector2 pos, Vector2 size)
    {
        var right = MathF.Abs(pos.X - (main.WindowPos.X + main.WindowSize.X));
        var leftGap = MathF.Abs(pos.X + size.X - main.WindowPos.X);
        if (MathF.Min(right, leftGap) > 24 * S || MathF.Abs(pos.Y - main.WindowPos.Y) > 40 * S) return null;
        var left = leftGap < right;
        return (new Vector2(left ? main.WindowPos.X - size.X : main.WindowPos.X + main.WindowSize.X, main.WindowPos.Y), left);
    }

    /// <summary>letting go next to the main window docks it again</summary>
    private void Dragging()
    {
        var pos = ImGui.GetWindowPos();
        var mouse = ImGui.GetMousePos();
        var held = ImGui.IsMouseDown(ImGuiMouseButton.Left);
        if (Docked)
        {
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) &&
                mouse.Y < pos.Y + ImGui.GetFrameHeight() && mouse.Y >= pos.Y + 5 * S && mouse.X >= pos.X + 5 * S && mouse.X < pos.X + ImGui.GetWindowSize().X - 5 * S)   /* (not its edges: those resize) */
                titleGrab = mouse;
            if (!held) titleGrab = null;
            if (titleGrab is { } from && Vector2.Distance(from, mouse) > 10 * S)
            {
                titleGrab = null;
                movedByHand = true;
                SetDetached(true);   // imgui goes on moving it from here
            }
        }
        else if (config.DpsDetached)
        {
            if (held && pos != lastPos && ImGui.GetWindowSize() == LastSize) movedByHand = true;
            // shows where it would dock
            if (held && movedByHand && Main is { IsOpen: true } m && DockSpot(m, pos, ImGui.GetWindowSize()) is { } aim)
                SmallPlaces.Outline(aim.At, ImGui.GetWindowSize());
            if (!held && movedByHand)
            {
                movedByHand = false;
                if (Main is { IsOpen: true } main && main.DrawnFrame == ImGui.GetFrameCount())
                {
                    if (DockSpot(main, pos, ImGui.GetWindowSize()) is { } spot)
                    {
                        config.DpsDockLeft = spot.Left;
                        placed = false;
                        SetDetached(false);
                    }
                }
            }
        }
        Ui.Tutorial.Mark("dpstitle", pos, pos + new Vector2(ImGui.GetWindowSize().X, ImGui.GetFrameHeight()));
        lastPos = pos;
        drawnFrame = ImGui.GetFrameCount();
        LastSize = ImGui.GetWindowSize();
        self = ImGuiP.GetCurrentWindow();
        focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        side.Join(pos, LastSize);
    }
}
