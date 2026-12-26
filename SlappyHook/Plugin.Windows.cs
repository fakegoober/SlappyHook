using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using SlappyHook.Windows;

namespace SlappyHook;

// opening our windows: from a button, or in place of one of slappy's
public sealed partial class Plugin
{
    /// <summary>slappy's own window, once. not caught while it's open</summary>
    private void OpenSlappyOwnWindow()
    {
        Catcher.Suspend(SlappyMainId);
        Slappy.Open(SlappyWindow.Main);
    }

    private void OpenSlappyDpsWindow()
    {
        Catcher.Suspend(SlappyDpsId);
        Slappy.Open(SlappyWindow.Dps);
    }

    /// <summary>for a slappy without what our configure holes needs, slappy's is let through</summary>
    private void OpenSlappyHolesWindow()
    {
        Catcher.Suspend(SlappyHolesId);
        Slappy.Open(SlappyWindow.ConfigureHoles);
    }

    /// <summary>opened the normal way, so the real state and no sample data</summary>
    private Window Live(SmallWindow w)
    {
        if (!w.IsOpen)
        {
            w.OpenedBySlappy = true;
            places.Place(w);
        }
        w.EndDebug();
        return w;
    }

    /// <summary>ctrl+alt+click in debug mode</summary>
    private void OpenDebug(DebugTarget target)
    {
        switch (target)
        {
            case DebugTarget.Leash: leashWindow.OpenDebug(Samples.LeashIndex("One")); break;
            case DebugTarget.Balloon: balloonWindow.OpenDebug(Samples.LeashIndex("Balloon")); break;
            case DebugTarget.Carry: carryWindow.OpenDebug(1); break;
            case DebugTarget.Hold: holdWindow.OpenDebug(1); break;
            case DebugTarget.Dangle: dangleWindow.OpenDebug(0); break;
            case DebugTarget.Dps: dpsWindow.OpenDebug(1); break;
        }
    }

    /// <summary>slappy wanted to show its settings, so show ours at the same page</summary>
    private Window SettingsAsked()
    {
        var ask = Slappy.TakeSettingsAsk();
        if (ask == SettingsAsk.Dps) return dpsWindow;
        mainWindow.ShowSettings(ask == SettingsAsk.Keys ? "keys" : "general");
        return mainWindow;
    }

    private void OpenSlappySettingsWindow()
    {
        Catcher.Suspend(SlappyOptionsId);
        Slappy.Open(SlappyWindow.Settings);
    }

    /// <summary>the cog on a right now row</summary>
    private void OpenFor(NowRow row)
    {
        var target = row.Kind switch
        {
            NowKind.Leash or NowKind.LeashInHand => leashWindow,
            NowKind.Balloon => balloonWindow,
            NowKind.Carry => carryWindow,
            NowKind.Hold => holdWindow,
            NowKind.Dangle => (SmallWindow)dangleWindow,
            NowKind.KissMode => kissWindow,
            NowKind.RemoteToy => remoteWindow,
            NowKind.Props => propsWindow,
            NowKind.NameStatus => nameStatusWindow,
            NowKind.HeldToy => toyboxWindow,
            _ => null,
        };
        if (target != null) Beside(target);
        switch (row.Kind)
        {
            case NowKind.Leash: leashWindow.OpenFor(row.Who?.Actor ?? 0); break;
            case NowKind.Balloon: balloonWindow.OpenFor(row.Who?.Actor ?? 0); break;
            case NowKind.LeashInHand: leashWindow.OpenFor(0); break;
            case NowKind.Carry: carryWindow.OpenFor(row.Slot); break;
            case NowKind.Hold: holdWindow.OpenFor(row.Side); break;
            case NowKind.Dangle: dangleWindow.Open(); break;
            case NowKind.KissMode: kissWindow.Open(); break;
            case NowKind.RemoteToy: remoteWindow.Open(false); break;
            case NowKind.Props: propsWindow.IsOpen = true; break;
            case NowKind.NameStatus: nameStatusWindow.IsOpen = true; break;
            case NowKind.HeldToy: toyboxWindow.IsOpen = true; break;
        }
    }

    private SmallWindow? WindowFor(DebugTarget target) => target switch
    {
        DebugTarget.Leash => leashWindow,
        DebugTarget.Balloon => balloonWindow,
        DebugTarget.Carry => carryWindow,
        DebugTarget.Hold => holdWindow,
        DebugTarget.Dangle => dangleWindow,
        _ => null,
    };

    /// <summary>right click on an action: only its window, nothing starts</summary>
    private void ToggleSmall(SmallWindow w)
    {
        if (w.IsOpen)
        {
            w.IsOpen = false;
            return;
        }
        Beside(w);
        w.EndDebug();
        w.IsOpen = true;
    }

    /// <summary>a window you open yourself stays open when it empties, and opens where nothing covers it</summary>
    private void Beside(SmallWindow w)
    {
        w.OpenedBySlappy = false;
        if (!w.IsOpen) places.Place(w);
    }

    /// <summary>asking for the dps window with 18+ off turns 18+ on. a lalafell gets told why not</summary>
    private DpsWindow DpsAsked(string? section)
    {
        // slappy opens its dps window going into gpose, that's not a reason to turn 18+ on
        if (ClientState.IsGPosing && !MainWindow.AdultOn) return GposeForm();
        dpsWindow.EndDebug();
        TurnAdultOn();
        section ??= ClientState.IsGPosing ? "gpose" : null;
        if (section != null) dpsWindow.SelectSection(section);
        return dpsWindow;
    }

    private bool KissModeOn() => Slappy.Now().Any(r => r.Kind == NowKind.KissMode);

    /// <summary>
    /// slappy's gpose panel: our dps window at Grab & Kiss. outside gpose with 18+ off there's nothing to
    /// show, so say it in chat
    /// </summary>
    private Window GposeAsked()
    {
        if (ClientState.IsGPosing) return GposeForm();
        if (!MainWindow.AdultOn)
        {
            Chat.Print(Words.GposeOnlyChat);
            return mainWindow;
        }
        return DpsAsked("gpose");
    }

    private DpsWindow GposeForm()
    {
        dpsWindow.EndDebug();
        dpsWindow.SelectSection(MainWindow.AdultOn && Slappy.PoseCharacters().Count >= 2 ? "gpose" : "gposegrab");
        return dpsWindow;
    }

    /// <summary>slappy's permissions window for one pair: that pair's popup in settings, sync</summary>
    private Window PairWindowAsked()
    {
        var pair = SlappyWindowById(SlappyPairId) is { } w ? Slappy.PairWindowTarget(w) : null;
        mainWindow.ShowSettings("sync");
        if (pair is { } p) mainWindow.Sync.OpenChoicesFor(p.Key, p.Auto);
        return mainWindow;
    }

    private bool remotePreviewOpened;

    /// <summary>
    /// slappy only shows your toys on you while its remote window is open (RemoteToy.cs:72), so that window is kept open
    /// out of sight while My toys shows them. not while your remote is on: its hidden buzz button would let go of ours
    /// </summary>
    private void RemotePreviewTick()
    {
        if (!Slappy.RemoteToyHere) return;
        var drawn = ImGui.GetFrameCount() - DpsSections.RemotePreviewFrame <= 2;
        // ends with the section, as see-through does (decision 204)
        if (!drawn && Slappy.RemoteToyPreview && (remotePreviewOpened || SlappyWindowById(SlappyRemoteId) is not { IsOpen: true })) Slappy.RemoteToyPreview = false;
        var want = drawn && Slappy.RemoteToyPreview && Slappy.RemoteToy() == null;
        if (!want && !remotePreviewOpened || SlappyWindowById(SlappyRemoteId) is not { } w) return;
        if (want)
        {
            if (!w.IsOpen)
            {
                Catcher.Suspend(SlappyRemoteId);
                w.IsOpen = true;
                remotePreviewOpened = true;
            }
            if (remotePreviewOpened) ImGui.SetWindowPos(w.WindowName, new Vector2(-20000, -20000));
        }
        else if (remotePreviewOpened)
        {
            remotePreviewOpened = false;
            // its own closing turns the preview off, so it's kept
            var keep = Slappy.RemoteToyPreview;
            w.IsOpen = false;
            Slappy.RemoteToyPreview = keep && drawn;
        }
    }

    private void KissTick()
    {
        if (!Configuration.ReplaceMainWindow) return;
        ImGui.SetWindowPos("Kissing###GrabbySlappyKiss", new Vector2(-20000, -20000));
        var on = KissModeOn();
        if (on && !kissWas) { Beside(kissWindow); kissWindow.Open(); }
        else if (!on && kissWas && kissWindow.IsOpen) { kissWindow.ClosingForMode = true; kissWindow.IsOpen = false; }
        kissWas = on;
    }

    private Window AdultAsked(SmallWindow w)
    {
        TurnAdultOn();
        return Live(w);
    }

    private void TurnAdultOn()
    {
        if (Slappy.GetSetting("DpsOn", true) is not false) return;
        if (AdultGuard.Check(Objects, Slappy))
        {
            Slappy.SetSetting("DpsOn", true, true);
            Chat.Print(Words.AdultTurnedOn);
        }
        else Chat.Print(Words.AdultNotHere(AdultGuard.Why));
    }

    /// <summary>with the main window outside the game (dalamud allows that with several monitors): the monitor it's on</summary>
    private static unsafe (Vector2 At, Vector2 Size)? MonitorOf(Vector2 at, Vector2 size)
    {
        if ((ImGui.GetIO().ConfigFlags & ImGuiConfigFlags.ViewportsEnable) == 0) return null;
        var middle = at + size / 2;
        bool On(Vector2 a, Vector2 s) => middle.X >= a.X && middle.Y >= a.Y && middle.X < a.X + s.X && middle.Y < a.Y + s.Y;
        var game = ImGui.GetMainViewport();
        if (On(game.Pos, game.Size)) return null;
        ref var monitors = ref ImGui.GetPlatformIO().Monitors;
        for (var i = 0; i < monitors.Size; i++)
            if (On(monitors[i].MainPos, monitors[i].MainSize)) return (monitors[i].WorkPos, monitors[i].WorkSize);
        return null;
    }

    /// <summary>game windows our small ones keep clear of</summary>
    private static readonly string[] GameWindowNames =
    {
        "_PartyList", "_ActionBar", "_ActionBar01", "_ActionBar02", "_ActionBar03", "_ActionBar04", "_ActionBar05", "_ActionBar06",
        "_ActionBar07", "_ActionBar08", "_ActionBar09", "_ActionCross", "ChatLog", "_NaviMap", "_TargetInfo", "_TargetInfoMainTarget",
        "_ParameterWidget",
    };

    private readonly List<(Vector2, Vector2)> gameWindows = new();
    private int gameWindowsFrame = -100;

    /// <summary>read twice a second</summary>
    private unsafe IEnumerable<(Vector2, Vector2)> GameWindows()
    {
        var frame = ImGui.GetFrameCount();
        if (frame - gameWindowsFrame < 30) return gameWindows;
        gameWindowsFrame = frame;
        gameWindows.Clear();
        var view = ImGui.GetMainViewport().Pos;
        foreach (var name in GameWindowNames)
        {
            var ptr = GameGui.GetAddonByName(name);
            if (ptr.IsNull) continue;
            var a = (FFXIVClientStructs.FFXIV.Component.GUI.AtkUnitBase*)ptr.Address;
            if (!a->IsVisible || a->RootNode == null) continue;
            var size = new Vector2(a->RootNode->Width, a->RootNode->Height) * a->Scale;
            if (size.X < 1 || size.Y < 1) continue;
            gameWindows.Add((view + new Vector2(a->X, a->Y), size));
        }
        return gameWindows;
    }

    /// <summary>
    /// how far a window moved since it last drew. imgui moves it before drawing, so anything attached would
    /// trail a frame behind
    /// </summary>
    private static Vector2 Moved(Window w, Vector2 drawnAt)
    {
        var now = ImGuiP.FindWindowByName(w.WindowName);
        return now.IsNull || drawnAt == default ? default : now.Pos - drawnAt;
    }

    private IEnumerable<(object, Vector2, Vector2)> OpenWindows()
    {
        var main = mainWindow.WindowPos + Moved(mainWindow, mainWindow.WindowPos);
        if (mainWindow.IsOpen) yield return (mainWindow, main, mainWindow.WindowSize);
        if (dpsWindow.IsOpen)
        {
            // docked, it only gets its place when it draws, so work out where that'll be
            var size = dpsWindow.LastSize;
            var at = dpsWindow.Docked && mainWindow.IsOpen
                ? new Vector2(dpsWindow.DockedLeft ? main.X - size.X : main.X + mainWindow.WindowSize.X, main.Y)
                : dpsWindow.LastPos + Moved(dpsWindow, dpsWindow.LastPos);
            yield return (dpsWindow, at, size);
        }
        foreach (var w in new SmallWindow[] { leashWindow, balloonWindow, carryWindow, holdWindow, dangleWindow, kissWindow, hugWindow, fightWindow, phoneWindow, faceWindow, signsWindow, propsWindow, nameStatusWindow })
            if (w.IsOpen) yield return (w, w.LastPos + Moved(w, w.LastPos), w.LastSize);
    }

    /// <summary>slappy's own signs window: the handles that move your hand only show while it's open</summary>
    private void OpenSlappySignsWindow()
    {
        Catcher.Suspend(SlappySignsId);
        Slappy.Open(SlappyWindow.Signs);
    }

    /// <summary>slappy's own props window, for the same reason</summary>
    private void OpenSlappyPropsWindow()
    {
        Catcher.Suspend(SlappyPropsId);
        Slappy.Open(SlappyWindow.Props);
    }

    /// <summary>slappy's own leash window, the one that can set leashes in gpose</summary>
    private void OpenSlappyLeashWindow()
    {
        Catcher.Suspend(SlappyLeashesId);
        Slappy.Open(SlappyWindow.Leash);
    }
}
