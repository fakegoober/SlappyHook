using System.Linq;
using System.Collections.Generic;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using SlappyHook.Slappy;
using SlappyHook.Windows;

namespace SlappyHook;

public sealed partial class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static ITargetManager Targets { get; private set; } = null!;
    [PluginService] internal static IObjectTable Objects { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static ITextureProvider Textures { get; private set; } = null!;
    [PluginService] internal static IChatGui Chat { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;

    private const string CommandName = "/slappyhook";
    private const string SlappyMainId = "###GrabbySlappy";
    private const string SlappyDpsId = "###GrabbySlappyDpsWindow";
    private const string SlappyLeashesId = "###GrabbySlappyLeashes";
    private const string SlappyBalloonsId = "###GrabbySlappyBalloons";
    private const string SlappyLeashPickId = "###GrabbySlappyLeashPick";
    private const string SlappyCarryId = "###GrabbySlappyCarry";
    private const string SlappyHoldHandsId = "###GrabbySlappyHoldHands";
    private const string SlappyDangleId = "###GrabbySlappyDangle";
    private const string SlappyFaceId = "###GrabbySlappyIdleFace";
    private const string SlappySignsId = "###GrabbySlappySigns";
    private const string SlappyPropsId = "###GrabbySlappyRpProps";
    private const string SlappyNameStatusId = "###GrabbySlappyStatus";
    private const string SlappyOptionsId = "###GrabbySlappyOptions";
    private const string SlappyIntroId = "###GrabbySlappyIntro";
    private const string SlappyHolesId = "###GrabbySlappyDpsConfig";
    private const string SlappyGposeId = "###GrabbySlappyGpose";
    private const string SlappyStatsId = "###GrabbySlappyStats";
    private const string SlappyCagesId = "###GrabbySlappyCages";
    private const string SlappyRemoteId = "###GrabbySlappyRemoteToy";
    private const string SlappyToyboxId = "###GrabbySlappyToybox";
    private const string SlappyPairId = "###SlappyPairPermissions";

    public Configuration Configuration { get; }
    public SlappyBridge Bridge { get; } = new();
    public ReflectionSlappy Slappy { get; }
    public SyncMemory SyncMemory { get; }

    private readonly WindowSystem windowSystem = new("SlappyHook");
    private readonly StatusWindow statusWindow;
    private readonly MainWindow mainWindow;
    private readonly DpsWindow dpsWindow;
    private readonly HeartOverlay heart;
    private readonly QuickBarOverlay quickBar;
    private readonly LeashWindow leashWindow, balloonWindow;
    private readonly CarryWindow carryWindow;
    private readonly SmallPlaces places;
    private readonly HoldHandsWindow holdWindow;
    private readonly DangleWindow dangleWindow;
    private readonly KissWindow kissWindow;
    private readonly IdleFaceWindow faceWindow;
    private readonly SignsWindow signsWindow;
    private readonly PropsWindow propsWindow;
    private readonly NameStatusWindow nameStatusWindow;
    private readonly RemoteToyWindow remoteWindow;
    private readonly ToyboxWindow toyboxWindow;
    private readonly ActionWindow hugWindow, fightWindow;
    private readonly PhoneWindow phoneWindow;
    private readonly AdultLock adultLock;
    private bool kissWas;
    public WindowCatcher Catcher { get; }
#if SELFTEST
    private readonly SelfTest selfTest;
#endif

    public Plugin()
    {
#if SELFTEST
        Log = SelfTestLog.Over(Log, PluginInterface.AssemblyLocation.DirectoryName!);
#endif
        var saved = PluginInterface.GetPluginConfig() as Configuration;
        // only a new install starts with 18+ off
        Configuration = saved ?? new Configuration();
        if (saved != null && !saved.DpsDefaultDone) saved.DpsDefaultDone = true;
        // from before the layout had its own settings
        if (Configuration.OriginalLook)
        {
            Configuration.UseLayout(true);
            Configuration.OriginalLook = false;
            Configuration.Save();
        }
        if (Configuration.UseDalamudTheme)
        {
            Configuration.Theme = Ui.ThemeChoice.Dalamud;
            Configuration.UseDalamudTheme = false;
            Configuration.Save();
        }
        Ui.Theme.Choice = Configuration.Theme;
        Ui.DebugMode.On = Configuration.DebugMode;
        Ui.LetterFont.Create(PluginInterface.UiBuilder);
        Ui.HeartFont.Create(PluginInterface.UiBuilder);
        Ui.ButtonScale.Create(PluginInterface.UiBuilder);

        Slappy = new ReflectionSlappy(Bridge, () => Objects.LocalPlayer?.Address ?? 0, () => Targets.Target,
            command => CommandManager.ProcessCommand(command), () => ClientState.IsGPosing);
        dpsWindow = new DpsWindow(Slappy, Configuration, OpenSlappyDpsWindow, OpenSlappyHolesWindow);
        heart = new HeartOverlay(Slappy, () => { var w = DpsAsked("climax"); w.IsOpen = !w.IsOpen; });
        leashWindow = new LeashWindow(Slappy, OpenSlappyLeashWindow);
        balloonWindow = new LeashWindow(Slappy, OpenSlappyLeashWindow, balloons: true);
        carryWindow = new CarryWindow(Slappy);
        holdWindow = new HoldHandsWindow(Slappy);
        dangleWindow = new DangleWindow(Slappy);
        kissWindow = new KissWindow(Slappy) { ClosedByHand = () => { if (KissModeOn()) Slappy.RunSlappy("kiss"); } };
        faceWindow = new IdleFaceWindow(Slappy);
        signsWindow = new SignsWindow(Slappy, OpenSlappySignsWindow);
        propsWindow = new PropsWindow(Slappy, OpenSlappyPropsWindow);
        nameStatusWindow = new NameStatusWindow(Slappy);
        remoteWindow = new RemoteToyWindow(Slappy);
        toyboxWindow = new ToyboxWindow(Slappy);
        adultLock = new AdultLock(Slappy, Configuration);
        hugWindow = new ActionWindow(Slappy, SlappyAction.Hug, () => Ui.Words.HugAbout, new Ui.KeyBlock.KeyLine[] { new(16, Ui.Words.KeyWord) }, "/slappy hug");
        fightWindow = new ActionWindow(Slappy, SlappyAction.Fight, () => Ui.Words.FightAbout, System.Array.Empty<Ui.KeyBlock.KeyLine>(), "/slappy fight");
        phoneWindow = new PhoneWindow(Slappy);
        dpsWindow.Dangle = dangleWindow;
        SyncMemory = new SyncMemory(Slappy, Configuration,
            () => Objects.LocalPlayer is { } me ? $"{me.Name.TextValue}@{me.HomeWorld.RowId}" : null);
        mainWindow = new MainWindow(Slappy, Configuration, SyncMemory, OpenSlappyOwnWindow, dpsWindow.Open, OpenFor,
            OpenSlappySettingsWindow, OpenDebug);
        dpsWindow.Main = mainWindow;
        mainWindow.WindowFor = WindowFor;
        mainWindow.ToggleWindow = ToggleSmall;
        mainWindow.ActionWindowFor = a => a switch
        {
            SlappyAction.Kiss => kissWindow,
            SlappyAction.Hug => hugWindow,
            SlappyAction.Fight => fightWindow,
            SlappyAction.Phone => phoneWindow,
            SlappyAction.Face => faceWindow,
            SlappyAction.Signs => signsWindow,
            SlappyAction.Props => propsWindow,
            SlappyAction.Status => nameStatusWindow,
            _ => null,
        };
        mainWindow.DpsOpen = () => dpsWindow.IsOpen;
        mainWindow.OpenRemote = keys => { Beside(remoteWindow); remoteWindow.Open(keys); };
        mainWindow.OpenToybox = () => { Beside(toyboxWindow); toyboxWindow.IsOpen = !toyboxWindow.IsOpen; };
        mainWindow.OpenPlappy = () => PluginLinks.Open(PluginLinks.Plappy);
        quickBar = new QuickBarOverlay(Slappy, Configuration, mainWindow, () => Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat])
        {
            OpenSettings = () => mainWindow.ShowSettings("interface"),
            OpenMain = OpenMain,
            MainOpen = () => mainWindow.IsOpen,
            OpenToys = () => { Beside(toyboxWindow); toyboxWindow.IsOpen = !toyboxWindow.IsOpen; },
        };
        mainWindow.DpsButtonsElsewhere = () => dpsWindow.ShowsButtons;
        mainWindow.ToggleDps = () =>
        {
            if (dpsWindow.IsOpen) dpsWindow.IsOpen = false;
            else dpsWindow.Open();
        };
        mainWindow.Closed = () =>
        {
            if (!Configuration.DpsMainButtons) dpsWindow.IsOpen = false;
        };
        BuildTours();
        Ui.KeyBlock.Log = line => Log.Information(line);
        places = new SmallPlaces(OpenWindows)
        {
            UnderHost = dpsWindow,
            Blocked = (at, size) => dpsWindow.IsOpen ? dpsWindow.Side.Out(at, size) : null,
            Log = line => Log.Information("[places] " + line),

            GameUi = GameWindows,
            ScreenOf = MonitorOf,
        };
        leashWindow.Covered = (at, size) => places.Covered(leashWindow, at, size);
        balloonWindow.Covered = (at, size) => places.Covered(balloonWindow, at, size);
        phoneWindow.Covered = (at, size) => places.Covered(phoneWindow, at, size);
        toyboxWindow.Covered = (at, size) => places.Covered(toyboxWindow, at, size);
        propsWindow.Covered = (at, size) => places.Covered(propsWindow, at, size);
        // ids match by ending, so longer ones first
        Catcher = new WindowCatcher(Bridge,
            (SlappyDpsId, () => DpsAsked(null)), (SlappyHolesId, () => DpsAsked("holecfg")), (SlappyCagesId, () => DpsAsked("cages")), (SlappyRemoteId, () => AdultAsked(remoteWindow)), (SlappyToyboxId, () => AdultAsked(toyboxWindow)), (SlappyPairId, PairWindowAsked), (SlappyGposeId, GposeAsked),
            (SlappyLeashesId, () => AdultAsked(leashWindow)), (SlappyBalloonsId, () => Live(balloonWindow)), (SlappyLeashPickId, () => AdultAsked(leashWindow)),
            // /slappy intro asks for our tutorial again
            (SlappyIntroId, () => { tutorial.Reset(); return mainWindow; }),
            (SlappyStatsId, () => { mainWindow.ShowSettings("stats"); return mainWindow; }), (SlappyCarryId, () => Live(carryWindow)),
            (SlappyHoldHandsId, () => Live(holdWindow)), (SlappyDangleId, () => Live(dangleWindow)), (SlappyFaceId, () => Live(faceWindow)), (SlappySignsId, () => Live(signsWindow)), (SlappyPropsId, () => { propsWindow.At(Slappy.PropWindowHand); return Live(propsWindow); }), (SlappyNameStatusId, () => Live(nameStatusWindow)), (SlappyOptionsId, SettingsAsked),
            (SlappyMainId, () => mainWindow));

        statusWindow = new StatusWindow(Slappy, Bridge, Configuration, PluginInterface.Manifest.AssemblyVersion.ToString(), OpenMain);
        windowSystem.AddWindow(statusWindow);
        windowSystem.AddWindow(mainWindow);
        windowSystem.AddWindow(dpsWindow);
        windowSystem.AddWindow(leashWindow);
        windowSystem.AddWindow(leashWindow.Panel);   // right after its window, so it follows without a frame's delay
        windowSystem.AddWindow(balloonWindow);
        windowSystem.AddWindow(carryWindow);
        windowSystem.AddWindow(holdWindow);
        windowSystem.AddWindow(dangleWindow);
        windowSystem.AddWindow(kissWindow);
        windowSystem.AddWindow(hugWindow);
        windowSystem.AddWindow(fightWindow);
        windowSystem.AddWindow(phoneWindow);
        windowSystem.AddWindow(faceWindow);
        windowSystem.AddWindow(signsWindow);
        windowSystem.AddWindow(propsWindow);
        windowSystem.AddWindow(nameStatusWindow);
        windowSystem.AddWindow(remoteWindow);
        windowSystem.AddWindow(toyboxWindow);
        // esc cancels picking and key setting, and the game uses it too
        foreach (var w in windowSystem.Windows) w.RespectCloseHotkey = false;
#if SELFTEST
        selfTest = new SelfTest(Slappy, mainWindow, () => SlappyMain()?.IsOpen == true,
            open => { if (SlappyMain() is { } w) w.IsOpen = open; }, OpenSlappyOwnWindow, () => Configuration.ReplaceMainWindow,
            dpsWindow, () => SlappyWindowById(SlappyDpsId)?.IsOpen == true, open => { if (SlappyWindowById(SlappyDpsId) is { } w) w.IsOpen = open; },
            Configuration, new SelfTest.SmallWindows(leashWindow, carryWindow, holdWindow, dangleWindow,
                id => SlappyWindowById(id)?.IsOpen == true, (id, open) => { if (SlappyWindowById(id) is { } w) w.IsOpen = open; })
            {
                CatchNow = () => Catcher.Tick(),
                Dps = dpsWindow,
                ActionWindows = new SmallWindow[] { kissWindow, hugWindow, fightWindow, phoneWindow, balloonWindow, remoteWindow, faceWindow, signsWindow, toyboxWindow, propsWindow, nameStatusWindow },
                Remote = remoteWindow,
                Balloon = balloonWindow,
                Status = statusWindow,
                Heart = heart,
                Bar = quickBar,
            });
#endif

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Opens the SlappyHook status window. /slappyhook bar shows or hides the quick bar, /slappyhook debug turns debug mode on or off."
        });

        PluginInterface.UiBuilder.Draw += Draw;
        Framework.Update += AskSyncPlugins;
        PluginInterface.UiBuilder.OpenMainUi += OpenMain;
        PluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
    }

    private static void AskSyncPlugins(IFramework _) => SlappyHook.Slappy.SyncSources.Tick(PluginInterface, Objects);

    public void Dispose()
    {
        Framework.Update -= AskSyncPlugins;
        PluginInterface.UiBuilder.Draw -= Draw;
        PluginInterface.UiBuilder.OpenMainUi -= OpenMain;
        PluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;
        dpsWindow.HolesCleanup();
        // slappy's own heart back, and nothing left to restore after a crash
        Configuration.HeartClimaxUi = Slappy.HeartTick(false, Configuration.HeartClimaxUi);
        Configuration.Save();
        windowSystem.RemoveAllWindows();
        Ui.LetterFont.Dispose();
        Ui.HeartFont.Dispose();
        Ui.ButtonScale.Dispose();
        Ui.Logo.Dispose();
        CommandManager.RemoveHandler(CommandName);
    }

    private void Draw()
    {
        Slappy.Tick();
#if !SELFTEST
        Ui.Theme.Choice = Configuration.Theme;
        Ui.DebugMode.On = Configuration.DebugMode;
        Ui.NoTarget.Greys = Configuration.GreyNoTarget;
        SmallPlaces.Shown = Configuration.DockOutlines;
        Ui.ButtonScale.From(Configuration);
#endif
        Catcher.Enabled = Configuration.ReplaceMainWindow;
        Catcher.Tick();
        KissTick();
        RemotePreviewTick();
        Ui.KeyBlock.Tick(Slappy);
        Slappy.CaptureGuardTick();
        SyncMemory.Tick();
        if (Configuration.ReplaceMainWindow) dpsWindow.WatchAlign();
        places.Follow();
        AdultTick();
        HeartTick();
        windowSystem.Draw();
        dpsWindow.AfterFrame();
        heart.Draw();
        quickBar.Draw();
        DrawTours();
        mainWindow.Settings.AfterFrame();
#if SELFTEST
        FirstRunCheck();
        // the window checks (stacking, catching slappy's windows) only run when asked for
        if (!SelfTest.WindowChecks || StackCheck()) selfTest.Tick();
#endif
    }

    /// <summary>ours instead of slappy's climax heart while slappy's windows are replaced</summary>
    private void HeartTick()
    {
#if SELFTEST
        var take = SelfTest.HeartHold;   // never the real setting: the self test build saves nothing
#else
        var take = Configuration.ReplaceMainWindow;
#endif
        var held = Slappy.HeartTick(take, Configuration.HeartClimaxUi);
        if (held == Configuration.HeartClimaxUi) return;
        Configuration.HeartClimaxUi = held;
        Configuration.Save();
    }

    private void OpenMain()
    {
        mainWindow.SelectTab(0);
        mainWindow.Toggle();
    }

    private void OpenSettings() => mainWindow.ShowSettings("general");

#if DEBUG
    /// <summary>for ui-sweep: "debug pages" writes every page and its window to the log, "debug page name" opens one, "debug page none" closes them</summary>
    private bool DebugPage(string args)
    {
        var shown = mainWindow.Settings.Pages.Where(p => !p.Adult || AdultGuard.Allowed).ToList();
        if (args == "debug pages")
        {
            var pages = new Dictionary<string, string> { ["Slappy"] = "SlappyHookMain" };
            foreach (var p in shown) pages[p.Name] = "SlappyHookMain";
            // not the dps window: it saves its height when it's resized
            Log.Information("ui-pages " + System.Text.Json.JsonSerializer.Serialize(pages));
            return true;
        }
        if (!args.StartsWith("debug page ", System.StringComparison.Ordinal)) return false;
        var name = args["debug page ".Length..];
        if (name == "none") mainWindow.IsOpen = false;
        else if (name == "Slappy")
        {
            mainWindow.SelectTab(0);
            mainWindow.IsOpen = true;
        }
        else if (shown.Find(p => p.Name == name) is { } page) mainWindow.ShowSettings(page.Id);
        return true;
    }
#endif

    private void OnCommand(string command, string args)
    {
#if DEBUG
        if (DebugPage(args.Trim())) return;
#endif
        if (args.Trim().Equals("debug", System.StringComparison.OrdinalIgnoreCase))
        {
            Configuration.DebugMode = !Configuration.DebugMode;
            Ui.DebugMode.On = Configuration.DebugMode;
            Configuration.Save();
            Chat.Print(Configuration.DebugMode ? Ui.Words.DebugOnChat : Ui.Words.DebugOffChat);
            return;
        }
        if (args.Trim().Equals("bar", System.StringComparison.OrdinalIgnoreCase))
        {
            Configuration.QuickBar = !Configuration.QuickBar;
            Configuration.Save();
            return;
        }
        statusWindow.Toggle();
    }

#if SELFTEST
    private IWindow? SlappyMain() => SlappyWindowById(SlappyMainId);
#endif

    private IWindow? SlappyWindowById(string id)
    {
        foreach (var (_, w) in Bridge.Windows())
            if (w.WindowName.EndsWith(id, System.StringComparison.Ordinal)) return w;
        return null;
    }
}
