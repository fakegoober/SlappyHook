using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using SlappyHook.Windows;

namespace SlappyHook;

// the tutorials and the 18+ question: what they show, and the order they come in
public sealed partial class Plugin
{
    private Tutorial tutorial = null!, dpsTutorial = null!, adultAsk = null!;
    private ActionTutorial actionTutorial = null!;
    /// <summary>frames with no tour running or waiting. the action tutorial waits for a few of these</summary>
    private int toursQuiet;
    /// <summary>dps was turned on, so ask about its tutorial once the main one is done</summary>
    private bool dpsAskWaiting;
#if !SELFTEST
    private bool sawDpsOff;
#endif

    private void BuildTours()
    {
        // the window tour. with dps on it goes on into the dps settings
        var frame = () => ImGui.GetFrameCount();
        (Vector2, Vector2, bool) HostOf(bool inDps, bool mainTab) =>
            inDps && dpsWindow.IsOpen && dpsWindow.DrawnFrame == frame() ? (dpsWindow.LastPos, dpsWindow.LastSize, true)
            : inDps ? (default, default, false)
            : (mainWindow.WindowPos, mainWindow.WindowSize, mainWindow.IsOpen && mainWindow.DrawnFrame == frame() && (!mainTab || mainWindow.Tab == 0));
        TourLook.Group = () =>
        {
            var rects = new List<(Vector2, Vector2)>();
            if (HostOf(false, false) is { Item3: true } m) rects.Add((m.Item1, m.Item1 + m.Item2));
            if (HostOf(true, false) is { Item3: true } d) rects.Add((d.Item1, d.Item1 + d.Item2));
            return rects;
        };
        var dpsSteps = new List<Tutorial.Step>
        {
            new("dpstitle", Words.DpsTourDockTitle, Words.DpsTourDockText, InDps: true, Also: "dpsopen"),
            new("dpsbuttons", Words.DpsTourButtonsTitle, Words.DpsTourButtonsText, () => Configuration.DpsMainButtons && !Slappy.SelfLalafell, InDps: true),
            new("dpssearch", Words.DpsTourFindTitle, Words.DpsTourFindText, InDps: true, Also: "dpsstyle", Demo: "dpsinuse"),
            new("dpsactors", Words.DpsTourActorsTitle, Words.DpsTourActorsText, () => Slappy.HasActors, InDps: true, Also: "dpsactorsslab"),
        };
        var mainSteps = new List<Tutorial.Step>
        {
            new("actions", Words.TutorialActionsNowTitle, Words.TutorialActionsNowText, Also: "now", Demo: "now"),
            new("dps", Words.TutorialDpsTitle, Words.TutorialDpsText, () => MainWindow.AdultOn && !Slappy.SelfLalafell),
            new("sync", Words.TutorialSyncTitle, Words.TutorialSyncText),
            new("size", Words.TutorialSizeTitle, Words.TutorialSizeText, Note: () =>
                MainWindow.AdultOn || AdultGuard.Why != Words.Lalafell ? null : Words.TutorialAdultLalafell),
        };
        void OpenDps() { if (!dpsWindow.IsOpen) dpsWindow.Open(); }
        tutorial = new Tutorial(Configuration, "main", Words.TutorialAsk, Words.TutorialAskText,
            () => Configuration.TutorialAsked, on => Configuration.TutorialAsked = on,
            mainSteps)
        {
            Notes = new[] { Words.TutorialAdultLalafell },
            Host = inDps => HostOf(inDps, true),
            OpenDps = OpenDps,
            // order: window tour, action tutorial, 18+ question, dps tour
            Finished = _ => { if (!Configuration.ActionTutorialAsked) actionTutorial.Offer(); else AfterActions(); },
        };
        adultAsk = new Tutorial(Configuration, "adult", "", "", () => Configuration.AdultQuestionAsked, on => Configuration.AdultQuestionAsked = on,
            new List<Tutorial.Step>())
        {
            EndQuestion = new Tutorial.Question(Words.AdultAskTitle, Words.AdultAskText,
                () => !MainWindow.AdultOn && AdultGuard.Allowed,
                yes => { if (yes && AdultGuard.Check(Objects, Slappy)) Slappy.SetSetting("DpsOn", true, true); }),
            Host = _ => HostOf(false, false),
            // yes: the dps tour comes next, once 18+ is really on
            Finished = _ => { if (!Configuration.DpsTutorialAsked) dpsAskWaiting = true; },
        };
        mainWindow.AdultAsk = adultAsk;
        // 18+ off: ask to turn it on. on: offer the dps tour
        void AfterActions()
        {
            if (!MainWindow.AdultOn && AdultGuard.Allowed && !Configuration.AdultQuestionAsked) adultAsk.AskQuestion();
            else if (MainWindow.AdultOn && !Configuration.DpsTutorialAsked) dpsAskWaiting = true;
        }
        mainWindow.Tutorial = tutorial;
        mainWindow.Settings.ShowTutorial = () =>
        {
            dpsTutorial?.Reset();
            Configuration.ActionTutorialAsked = false;
            Configuration.AdultQuestionAsked = false;
            tutorial.Reset();
            mainWindow.SelectTab(0);
        };
        dpsTutorial = new Tutorial(Configuration, "dps", Words.DpsTutorialAsk, Words.DpsTutorialAskText,
            () => Configuration.DpsTutorialAsked, on => Configuration.DpsTutorialAsked = on, dpsSteps)
        {
            // point at the dps settings if they show, else the main window
            Host = inDps => inDps ? HostOf(true, false) : HostOf(false, false) is { Item3: true } main ? main : HostOf(true, false),
            OpenDps = OpenDps,
            // its first step is on the slappy tab
            OnBegin = () => mainWindow.SelectTab(0),
        };
        mainWindow.DpsTutorial = dpsTutorial;
        // the action tutorial, tried on a clone of you
        KeyBlock.KeyLine K(int which, string? label = null) => new(which, label ?? Words.Keys.First(k => k.Which == which).Label);
        var actionSteps = new List<ActionTutorial.Step>
        {
            new(Words.TourGrabTitle, Words.TourGrabText, new[] { K(1), K(3), K(6), K(2), K(4) }, "", Hint: Words.TourKeysHint),
            new(Words.TourUndressTitle, Words.TourUndressText, new[] { K(7) }, "", OnClone: false, Shown: () => MainWindow.AdultOn, Hint: Words.TourOwnBodyNote),
            new(Words.TourCrouchTitle, Words.TourCrouchText, new[] { K(9) }, "", OnClone: false),
            new(Words.TourHandsKissTitle, Words.TourHandsKissText, new[] { K(5), K(15, Words.KeyOnLips), K(8, Words.KeyAnywhere) }, "", Window: (() => kissWindow.IsOpen, on => { if (on != kissWindow.IsOpen) ToggleSmall(kissWindow); }), Part: "actHoldHands", Also: "actKiss", WindowName: Words.TourKissTitle),
            new(Words.TourHugCarryTitle, Words.TourHugCarryText, new[] { K(16), K(13) }, "", Window: (() => carryWindow.IsOpen, on => { if (on != carryWindow.IsOpen) ToggleSmall(carryWindow); }), Part: "actHug", Also: "actCarry", WindowName: Words.TourCarryTitle),
            // leash never shares a page with fight. the second of each is for an older slappy, where both need a pair
            new(Words.TourLeashBalloonTitle, Words.TourLeashCloneText, new[] { K(14) }, "/slappy balloon", Shown: () => MainWindow.AdultOn && Slappy.ClonesLeash, Window: (() => leashWindow.IsOpen, on => { if (on != leashWindow.IsOpen) ToggleSmall(leashWindow); }), Part: "actLeash", Also: "actBalloon", Hint: Words.TourLeashCloneHint, WindowName: Words.TourLeashTitle),
            new(Words.TourLeashBalloonTitle, Words.TourLeashBalloonText, new[] { K(14) }, "/slappy balloon", OnClone: false, Shown: () => MainWindow.AdultOn && !Slappy.ClonesLeash, Window: (() => leashWindow.IsOpen, on => { if (on != leashWindow.IsOpen) ToggleSmall(leashWindow); }), Part: "actLeash", Also: "actBalloon", Hint: Words.TourPairNote, WindowName: Words.TourLeashTitle),
            new(Words.TourFightTitle, Words.TourFightCloneText, Array.Empty<KeyBlock.KeyLine>(), "/slappy fight", Shown: () => MainWindow.AdultOn && Words.SlappyClonesFight, Part: "actFight", Hint: Words.TourFightCloneHint),
            new(Words.TourFightBalloonTitle, Words.TourFightBalloonCloneText, Array.Empty<KeyBlock.KeyLine>(), "/slappy balloon", Shown: () => !MainWindow.AdultOn && FightAndFloat(), Window: (() => balloonWindow.IsOpen, on => { if (on != balloonWindow.IsOpen) ToggleSmall(balloonWindow); }), Part: "actFight", Also: "actBalloon", Hint: Words.TourFightCloneHint, WindowName: Words.TourBalloonTitle),
            new(Words.TourFightBalloonTitle, Words.TourFightBalloonText, Array.Empty<KeyBlock.KeyLine>(), "/slappy balloon", OnClone: false, Shown: () => !MainWindow.AdultOn && !FightAndFloat(), Window: (() => balloonWindow.IsOpen, on => { if (on != balloonWindow.IsOpen) ToggleSmall(balloonWindow); }), Part: "actFight", Also: "actBalloon", Hint: Words.TourPairNote, WindowName: Words.TourBalloonTitle),
            new(Words.TourPhoneDangleTitle, Words.TourPhoneDangleText, new[] { K(18) }, "", OnClone: false, Window: (() => dangleWindow.IsOpen, on => { if (on != dangleWindow.IsOpen) ToggleSmall(dangleWindow); }), Part: "actPhone", Also: "actDangle", WindowName: Words.TourDangleTitle),
            // what you can try follows your body, the clone copies it
            new(Words.TourDpsOneTitle, Words.TourDpsOneText, Array.Empty<KeyBlock.KeyLine>(), "", Shown: DpsTour, Part: "dpsspots", Also: "dpsspeed",
                Note: () => Slappy.Self is { } me && Slappy.Body(me.Actor) is { Read: true } body
                    ? body.Penis == true ? Words.TourDpsCloneAll : Words.TourDpsCloneMouth : null,
                Notes: new[] { Words.TourDpsCloneAll, Words.TourDpsCloneMouth }),
        };
        bool FightAndFloat() => Words.SlappyClonesFight && Slappy.ClonesLeash;
        bool DpsTour() => MainWindow.AdultOn && !Slappy.SelfLalafell;
        actionTutorial = new ActionTutorial(Configuration, Slappy, () => HostOf(false, false), actionSteps)
        {
            Finished = AfterActions,
            Beside = () => HostOf(true, false),
            // the actions are on the slappy tab
            OnBegin = () => mainWindow.SelectTab(0),
        };
        mainWindow.ActionTutorial = actionTutorial;
        mainWindow.Settings.ShowActionTutorial = () => actionTutorial.Ask();
        mainWindow.Settings.ShowDpsTutorial = () =>
        {
            dpsTutorial.Ask();
            if (!dpsWindow.IsOpen) dpsWindow.Open();
        };
    }

    private void DrawTours()
    {
        tutorial.Draw();
        adultAsk.Draw();
        dpsTutorial.Draw();
        // wait until nothing else is running
        if (!Configuration.ActionTutorialAsked && Configuration.TutorialAsked && !tutorial.Running && !dpsTutorial.Running && !dpsAskWaiting
            && !actionTutorial.Running && !adultAsk.Running)
        {
            if (++toursQuiet > 60) actionTutorial.Offer();
        }
        else toursQuiet = 0;
        actionTutorial.Draw();
    }

    /// <summary>18+ starts off on a new install. off hides dps and the leash</summary>
    private void AdultTick()
    {
        var on = Slappy.GetSetting("DpsOn", true);   // null until slappy answers
        // never for a lalafell, so slappy's own switch goes off too
        AdultGuard.Tick(Objects, Slappy);
        if (!AdultGuard.Allowed && AdultGuard.Why == Words.Lalafell && on is true)
        {
            Slappy.SetSetting("DpsOn", false, true);
            on = false;
        }
        if (!Configuration.DpsDefaultDone && on is bool)
        {
            Configuration.DpsDefaultDone = true;
            Configuration.Save();
            if (on is true) Slappy.SetSetting("DpsOn", false, true);
            on = false;
        }
#if SELFTEST
        MainWindow.AdultOn = true;   // the test measures every part
#else
        MainWindow.AdultOn = on is not false && AdultGuard.Allowed;
        if (dpsAskWaiting && !tutorial.Running && !actionTutorial.Running && !adultAsk.Running && MainWindow.AdultOn)
        {
            dpsAskWaiting = false;
            if (!Configuration.DpsTutorialAsked) dpsTutorial.Ask();
        }
        if (on is false) sawDpsOff = true;
        else if (on is true && sawDpsOff)
        {
            sawDpsOff = false;
            if (!Configuration.DpsTutorialAsked) dpsAskWaiting = true;
        }
        // in gpose the window stays, showing only what isn't 18+
        if ((on is false || !AdultGuard.Allowed) && dpsWindow.IsOpen && !ClientState.IsGPosing) dpsWindow.IsOpen = false;
        if ((on is false || !AdultGuard.Allowed) && leashWindow.IsOpen) leashWindow.IsOpen = false;
        adultLock.Tick(on as bool?, AdultGuard.Allowed);
#endif
    }

#if SELFTEST
    private int firstRunFrame;
    private (bool, bool, bool, bool) firstRunSaved;

    /// <summary>checks the first run order, ending every tour the way "Not now" does</summary>
    private void FirstRunCheck()
    {
        // wait a second, in case the test build reloads twice
        var f = ++firstRunFrame - 150;
        if (f == -149) Log.Information("SelfTest first run: check loaded");
        void Say(string what) => Log.Information("SelfTest first run: " + what);
        switch (f)
        {
            case 5:
                firstRunSaved = (Configuration.TutorialAsked, Configuration.ActionTutorialAsked, Configuration.AdultQuestionAsked, Configuration.DpsTutorialAsked);
                mainWindow.IsOpen = true;
                mainWindow.Settings.ShowTutorial?.Invoke();
                tutorial.Offer();
                break;
            case 15:
                Say($"window tour running {tutorial.Running}, drawn {tutorial.Drawn}");
                tutorial.EndNow();
                break;
            case 25:
                Say($"action tutorial running {actionTutorial.Running}, drawn {actionTutorial.Drawn}" + (actionTutorial.Running && actionTutorial.Drawn > 0 ? "" : " FAILED"));
                actionTutorial.EndNow();
                break;
            case 35:
                var adult = MainWindow.AdultOn;
                Say($"18+ on {adult}, question running {adultAsk.Running} (drawn {adultAsk.Drawn}), DPS offer waiting {dpsAskWaiting}, DPS tour running {dpsTutorial.Running}" +
                    ((adult ? dpsAskWaiting || dpsTutorial.Running : adultAsk.Running || !AdultGuard.Allowed) ? "" : " FAILED"));
                adultAsk.EndNow();
                dpsTutorial.EndNow();
                break;
            case 40:
                dpsAskWaiting = false;
                dpsTutorial.EndNow();
                actionTutorial.EndNow();
                (Configuration.TutorialAsked, Configuration.ActionTutorialAsked, Configuration.AdultQuestionAsked, Configuration.DpsTutorialAsked) = firstRunSaved;
                Configuration.Save();
                break;
        }
    }
#endif
}
