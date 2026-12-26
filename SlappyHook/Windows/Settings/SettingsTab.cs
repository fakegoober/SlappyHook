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

/// <summary>
/// the settings tab. pages are lists of <see cref="Ctrl"/>, drawn by <see cref="SettingsDrawer"/>. consent,
/// keys, toys, stats and sync draw themselves
/// </summary>
public sealed partial class SettingsTab
{
    public sealed record Page(string Id, string Name, string? Group, Ctrl[] Controls, bool NeedsSlappyOn = true, bool Adult = false);

    /// <summary>no 18+ pages with 18+ off</summary>
    private IEnumerable<Page> Shown => Pages.Where(p => (!p.Adult || MainWindow.AdultOn) && p.Controls.Any(drawer.Visible));

    private readonly ISlappy slappy;
    private readonly Configuration config;
    private readonly SettingsDrawer drawer;
    private readonly Action openSlappyOwn;
    private readonly Action openSlappySettings;
    private readonly SyncView sync;
    private string page = "general";
    private string query = "";
    private bool eachSoundOpen;
    private bool ourCapture;
    /// <summary>asks on the next frame</summary>
    private bool askAdult;
    private int drawnFrame = -1;
    private string? urlEdit;
    private bool askReset;

    /// <summary>for the self test, null is the normal way</summary>
    public string? TestPage { get; set; }
    public string? TestQuery { get; set; }

    public IReadOnlyList<Page> Pages { get; }

    public Action? ShowTutorial { get; set; }

    public Action? ShowDpsTutorial { get; set; }

    public Action? ShowActionTutorial { get; set; }

    public SettingsTab(ISlappy slappy, Configuration config, Action openSlappyOwn, Action openSlappySettings, SyncView sync)
    {
        this.slappy = slappy;
        this.config = config;
        this.openSlappyOwn = openSlappyOwn;
        this.openSlappySettings = openSlappySettings;
        this.sync = sync;
        drawer = new SettingsDrawer(slappy) { AllMain = true, HeadingAbove = 16, HeadingBelow = 6, KeepOrder = true, IndentDependants = true, ResetIcons = true };
        Pages = MakePages();
    }

    /// <summary>the sync page with sample data, nothing is written</summary>
    public bool SyncDebugging { get; private set; }
    private int syncDebugState;
    private List<(string Name, SyncView.TestState State)>? syncSamples;

    /// <summary>for the self test</summary>
    public int SyncDebugLinesDrawn { get; private set; }

    /// <summary>so the self test can put it back</summary>
    public (string Page, string Query) View
    {
        get => (page, query);
        set => (page, query) = value;
    }

    public void OpenSyncDebug(int index)
    {
        syncSamples ??= Samples.Sync();
        SyncDebugging = true;
        SyncDebugLinesDrawn = 0;
        ShowSyncSample(index);
        drawer.DryRun = true;
        page = "sync";
        query = "";
    }

    private void ShowSyncSample(int index)
    {
        syncDebugState = Math.Clamp(index, 0, syncSamples!.Count - 1);
        sync.Test = syncSamples[syncDebugState].State;
    }

    /// <summary>the real page again</summary>
    public void EndSyncDebug()
    {
        if (!SyncDebugging) return;
        SyncDebugging = false;
        sync.Test = null;
        drawer.DryRun = false;
    }

    public void Select(string id)
    {
        if (Pages.Any(p => p.Id == id)) page = id;
        query = "";
    }

    /// <summary>every frame. stops waiting for a key when its page is gone</summary>
    public void AfterFrame()
    {
        if (!ourCapture) return;
        if (slappy.CapturingKey == 0) { ourCapture = false; return; }
        if (drawnFrame < ImGui.GetFrameCount() - 1)
        {
            slappy.CancelCapture();
            ourCapture = false;
        }
    }

    /// <summary>slappy uses the preview colours for both previews</summary>
    private static string? NeedsPreview(ISlappy s) =>
        s.GetSetting("ShowHandPreview", true) is true || s.GetSetting("ShowPosePreview", true) is true ? null : Words.TurnOnFirst(Words.ShowHandPreview);

    private string? NeedsBar(ISlappy s) => config.QuickBar ? null : Words.QuickBarOffFirst;

    private static string? NeedsOn(ISlappy s) => s.Enabled ? null : Words.TurnSlappyOnFirst;
    /// <summary>dps and leash settings need 18+</summary>
    private static string? NeedsDps(ISlappy s) => !AdultGuard.Allowed ? AdultGuard.Why : s.GetSetting("DpsOn", true) is false ? Words.TurnDpsOnFirst : null;

    private Ctrl Custom(string label, Action<float> draw, Action<float> measure, params string[] words) => Custom(false, label, draw, measure, words);

    private Ctrl Custom(bool adult, string label, Action<float> draw, Action<float> measure, params string[] words) => new()
    {
        Adult = adult, Kind = CtrlKind.Custom, Label = label, Words = words, Custom = (_, w) => draw(w), MeasureCustom = (_, w) => measure(w),
    };

    private Page[] MakePages()
    {
        var keyWords = Words.Keys.Select(k => k.Label).Concat(new[] { "Keybind", "Key", "Hotkey", Words.ToggleWord, Words.StatusNote, Words.NoteToast, Words.NoteInfoBar, Words.MoveNotes }).ToArray();
        var soundDistances = DpsSections.SoundDistances;
        return new[]
        {
            new Page("general", "General", null, new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupSlappy },
                new Ctrl
                {
                    MainSwitch = true, Kind = CtrlKind.Check, Label = Words.SlappyOn, Tip = Words.SlappyOnTip, Words = new[] { "Enabled", "Power" },
                    GetBool = s => s.Enabled, SetBool = (s, on) => s.SetEnabled(on),
                },
                new Ctrl
                {
                    // turning it on asks first
                    Kind = CtrlKind.Check, Label = Words.DpsOn, Field = "DpsOn", Tip = Words.DpsOnTip, Words = new[] { "18+", "Adult", "NSFW", "DPS" },
                    When = _ => AdultGuard.Allowed ? null : AdultGuard.Why,
                    GetBool = s => s.GetSetting("DpsOn", true) is true,
                    SetBool = (s, on) => { if (on) askAdult = true; else s.SetSetting("DpsOn", false, true); },
                },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.AlsoWorksIn },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.Gpose, Field = "InGpose", Tip = Words.GposeTip, When = NeedsOn },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.GposeAutoOpenLabel, Field = "GposeAutoOpen", Tip = Words.GposeAutoOpenTip, Words = new[] { "GPose", "Auto Open", "Pose" }, When = NeedsOn },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.Duties, Field = "InDuty", Tip = Words.DutiesTip, When = NeedsOn },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.ChatAndInfoBar },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.ChatMessages, Field = "ChatMuted", Tip = Words.ChatMessagesTip, Words = new[] { "Chat" },
                    GetBool = s => s.GetSetting("ChatMuted", true) is false, SetBool = (s, on) => s.SetChatMuted(!on),
                },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.InfoBar, Field = "ServerInfoBar", Words = new[] { "DTR", "Server info bar" } },
            }, NeedsSlappyOn: false),

            new Page("sync", "Sync", Words.GroupConnection, new[]
            {
                new Ctrl
                {
                    MainSwitch = true, Kind = CtrlKind.Check, Label = Words.SyncWithPlayers, Field = "SyncEnabled", Tip = Words.SyncWithPlayersTip,
                    GetBool = s => s.GetSetting("SyncEnabled", true) is true, SetBool = (s, on) => s.SetSync(on),
                },
                Custom("Sync", SyncBody, MeasureSync, "Pairs", "Code", "Auto pair", "Lightless", "Snowcloak", Words.YourCode, Words.Status),
            }),

            new Page("consent", "Consent", Words.GroupConnection, new[]
            {
                // slappy 0.1.1514
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Dropdown = true, Label = Words.PermissionRequests, Choices = new[] { Words.ToastRequests, Words.WindowRequests },
                    Since = DpsSections.V1514, Tip = Words.PermissionRequestsTip, Words = new[] { "Toast", "Notification", "Request", "Ask", "Popup" },
                    GetChoice = s => s.GetSetting("ConsentNotifications", true) is Enum e ? Convert.ToInt32(e) : 0,
                    SetChoice = (s, i) => s.SetSetting("ConsentNotifications", i, true),
                    When = s => s.HasSetting("ConsentNotifications") ? null : Words.MissingSetting,
                },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Dropdown = true, Label = Words.RequestSound, Choices = Words.RequestSounds,
                    Since = DpsSections.V1660, Tip = Words.RequestSoundTip, Words = new[] { "Sound", "Notification", "Request", "Ping" },
                    GetChoice = s => s.GetSetting("ConsentSound", true) is int i ? i : 0,
                    SetChoice = (s, i) => s.SetSetting("ConsentSound", i, true),
                    When = s => s.HasSetting("ConsentSound") ? null : Words.MissingSetting,
                },
                // slappy 0.1.1933. also in the props window
                new Ctrl { Kind = CtrlKind.Group, Label = Words.PropsTitle, Since = DpsSections.V1933 },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.PropShare, Field = "RpShare", Since = DpsSections.V1933, Words = new[] { "Props" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.PropLetIn, Field = "RpLetIn", Since = DpsSections.V1933, Tip = Words.PropLetInTip, Words = new[] { "Props", "Drink", "Smoke", "Lighter" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.PropCatch, Field = "RpCatch", Since = DpsSections.V1933, Tip = Words.PropCatchTip, Words = new[] { "Props", "Ball" } },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Dropdown = true, Label = Words.PropFedShort, Field = "RpFed", Choices = Words.PropFedWays, Since = DpsSections.V1933, Tip = Words.PropFedTip,
                    Words = new[] { "Props", "Drink", "Smoke", "Feed" },
                },
                Custom("Consent", ConsentBody, MeasureConsent, Words.ConsentRows.Select(r => r.Label).Concat(new[] { Words.Allow, Words.Ask, Words.Deny, "Whitelist", "Pair Emotes", "Animation Sync", "Plappy" }).ToArray()),
            }),

            new Page("keys", "Keybinds", Words.GroupGameplay, new[]
            {
                Custom("Keybinds", KeysBody, MeasureKeys, keyWords.Concat(new[] { Words.Jobs, Words.HudLayouts, Words.WithWeapon, Words.OverrideGameKeybinds }).ToArray()),
            }),

            new Page("grab", "Grab & Kiss", Words.GroupGameplay, new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupGrab },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.CrouchReach, Field = "GrabCrouchOn", Tip = Words.CrouchReachTip, Words = new[] { "Crouch" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.KissCrouch, Field = "KissCrouch", Tip = Words.KissCrouchTip, Words = new[] { "Crouch" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.GrabObjects, Field = "GrabObjects", Since = DpsSections.V1885, Tip = Words.GrabObjectsTip, Words = new[] { "Wall", "Table", "Furniture", "Surface", "Bend over", "Legs" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.WalkOver, Field = "GrabApproach", Tip = Words.WalkOverTip, Words = new[] { "Approach" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.TurnToward, Field = "GrabTwist", Words = new[] { "Twist" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.GrabHair, Field = "HairOff", Invert = true, Tip = Words.GrabHairTip, Words = new[] { "Hair" } },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupPreview },
                new Ctrl
                {
                    Flat = true, Kind = CtrlKind.Check, Label = Words.ShowHandPreview, Field = "ShowHandPreview", Tip = Words.ShowHandPreviewTip,
                    Words = new[] { "Ghost", "Hover", "Grab", "Slap" }, EnabledBy = "UseHands", EnabledByLabel = Words.GrabWithHands,
                },
                new Ctrl
                {
                    Flat = true, Kind = CtrlKind.Check, Label = Words.ShowPosePreview, Field = "ShowPosePreview", Since = DpsSections.V1885, Tip = Words.ShowPosePreviewTip,
                    Words = new[] { "Ghost", "Hover", "Sign", "Toy", "Handle", "Circle" },
                },
                new Ctrl
                {
                    // gone in slappy 0.1.1885, which always draws it that way
                    Gone = true, Flat = true, Kind = CtrlKind.Check, Label = Words.PreviewGpu, Field = "HandPreviewGpu", Tip = Words.PreviewGpuTip,
                    Words = new[] { "Ghost", "Graphics card", "Renderer", "Hand preview" }, EnabledBy = "ShowHandPreview", EnabledByLabel = Words.ShowHandPreview,
                },
                new Ctrl { Flat = true, Kind = CtrlKind.Colour, Label = Words.PreviewColour, Field = "HandPreviewColor", Words = new[] { "Hand preview", "Color", "Ghost", "Blue" }, When = NeedsPreview },
                new Ctrl { Flat = true, Kind = CtrlKind.Colour, Label = Words.PreviewFarColour, Field = "HandPreviewFarColor", Tip = Words.PreviewFarColourTip, Words = new[] { "Hand preview", "Color", "Ghost", "Red" }, When = NeedsPreview },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupBodyFit, Since = DpsSections.V1885 },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.MeasuredSpots, Field = "MeasuredSpots", Since = DpsSections.V1885, Tip = Words.MeasuredSpotsTip, Words = new[] { "Measured", "Body mod", "Clamps", "DPS", "Lips" } },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.Kiss },
                new Ctrl { Kind = CtrlKind.Choice, Label = Words.KissSound, Field = "KissSounds", Choices = Words.KissSounds, Words = new[] { "Sound" } },
                new Ctrl
                {
                    Kind = CtrlKind.Button, Label = Words.SetLips, Text = Words.SetLips, Tip = Words.SetLipsTip, Words = new[] { "Lips" },
                    DynamicText = s => s.LipsPicking ? Words.PickingLips : Words.SetLips, Click = s => s.ToggleLipsPicking(),
                    When = s => s.SelfLalafell ? Words.KissLalafell : null,
                },
                new Ctrl
                {
                    Kind = CtrlKind.Button, Label = Words.ResetLips, Text = Words.ResetLips, Words = new[] { "Lips" },
                    When = s => s.GetSetting("LipsOffsetSet", true) is true ? null : Words.LipsDefault,
                    Click = s => { s.SetSetting("LipsOffsetSet", false, main: true); s.SetSetting("LipsOffset", Vector3.Zero, main: true); },
                },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupWalking },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.FollowBeat, Field = "DelayedFollowing", Tip = Words.FollowBeatTip, Words = new[] { "Delayed following" } },
                new Ctrl
                {
                    Kind = CtrlKind.Slider, Label = Words.Delay, Field = "DelayedFollowSeconds", Min = 0.05f, Max = 1, Format = "%.2f s", Tip = Words.DelayTip,
                    EnabledBy = "DelayedFollowing", EnabledByLabel = Words.FollowBeat,
                },
                // slappy 0.1.1500
                new Ctrl { Kind = CtrlKind.Group, Label = Words.FirstPerson },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.HideHead, Field = "PovHead", Tip = Words.HideHeadTip, Words = new[] { "POV", "POV+", "First person", "Head" } },
                new Ctrl
                {
                    Kind = CtrlKind.Slider, Label = Words.HeadDown, Field = "PovHeadSink", Min = -50, Max = 100, Format = "%.0f cm", Reset = 15,
                    EnabledBy = "PovHead", EnabledByLabel = Words.HideHead, Words = new[] { "POV", "Head" },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Slider, Label = Words.HeadSize, Field = "PovHeadSize", Min = 1, Max = 100, Format = "%.0f%%", Reset = 1,
                    EnabledBy = "PovHead", EnabledByLabel = Words.HideHead, Words = new[] { "POV", "Head" },
                },
            }),

            new Page("sound", "Sound", Words.GroupGameplay, new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = Words.PlaySoundsOf },
                new Ctrl { Adult = true, When = NeedsDps, Kind = CtrlKind.Check, Label = Words.LeashesChains, Field = "SoundLeash" },
                new Ctrl { Adult = true, When = s => NeedsDps(s) ?? (s.HasSetting("SoundChainMoving") ? null : Words.MissingSetting), Since = DpsSections.V1660, Kind = CtrlKind.Check, Label = Words.ChainMoving, Field = "SoundChainMoving", Tip = Words.ChainMovingTip, EnabledBy = "SoundLeash", EnabledByLabel = Words.LeashesChains },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.Slaps, Field = "SoundSlaps" },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.PropsTitle, Field = "RpSounds", Since = DpsSections.V1885, Tip = Words.PropSoundsTip, Words = new[] { "Lighter", "Smoke", "Props" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.Kisses, Field = "SoundKiss" },
                new Ctrl { Adult = true, When = NeedsDps, Kind = CtrlKind.Check, Label = Words.DpsSounds, Field = "SoundDps", Tip = Words.DpsSoundsTip },
                new Ctrl { Adult = true, When = NeedsDps, Kind = CtrlKind.Check, Label = Words.OthersDps, Field = "SoundDpsOthers", Tip = Words.OthersDpsTip, EnabledBy = "SoundDps", EnabledByLabel = Words.DpsSounds },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.PairSounds, Field = "PairAudio.All", Tip = Words.PairSoundsAbout, When = s => s.HasSetting("PairAudio.All") ? null : Words.MissingSetting, Words = new[] { "Mute", "Sync" } },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupVolumeRange },
                new Ctrl { Kind = CtrlKind.Slider, Label = Words.Volume, Field = "SoundVolume", Min = 0, Max = 200, Scale = 100, Format = "%.0f%%", Tip = Words.VolumeTip },
                new Ctrl { Adult = true, When = s => NeedsDps(s) ?? (s.HasSetting("SoundLeashVolume") ? null : Words.MissingSetting), Since = DpsSections.V1660, Kind = CtrlKind.Slider, Label = Words.LeashVolume, Field = "SoundLeashVolume", Min = 0, Max = 200, Scale = 100, Format = "%.0f%%", Tip = Words.LeashVolumeTip },
                new Ctrl { Kind = CtrlKind.Slider, Label = Words.HeardWithin, Field = "SoundDistance", Min = 5, Max = 35, Format = "%.0f m", Tip = Words.HeardWithinTip, Words = new[] { "Distance" } },
                Custom(true, Words.EachDpsSound, w => EachSound(w, soundDistances), w => MeasureEachSound(w, soundDistances),
                    soundDistances.Select(c => c.Label).Append("Distance").ToArray()),
            }),

            new Page("dps", Words.PageDps, Words.GroupAdult, new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupYourBody },
                DpsSections.HaveOne("I have a penis", "IHavePenis", "IHavePussy", Words.HavePenisTip, main: true),
                DpsSections.HaveOne("I have a pussy", "IHavePussy", "IHavePenis", Words.HavePussyTip, main: true),
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupDpsButtons },
                new Ctrl
                {
                    Adult = true, When = NeedsDps, Kind = CtrlKind.Check, Label = Words.HideDps, Tip = Words.HideDpsTip, Words = new[] { "Segment", "Main window", "DPS buttons" },
                    GetBool = _ => config.HideDpsInMain, SetBool = (_, on) => { config.HideDpsInMain = on; config.Save(); },
                },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupDpsSettings },
                new Ctrl
                {
                    Adult = true, When = NeedsDps, Kind = CtrlKind.Check, Label = Words.BodyIcons, Tip = Words.BodyIconsTip, Words = new[] { "Letter", "Icon", "Picture", "PAMTLR", "DPS buttons" },
                    GetBool = _ => config.DpsIcons, SetBool = (_, on) => { config.DpsIcons = on; config.Save(); },
                },
                new Ctrl
                {
                    Adult = true, When = NeedsDps, Kind = CtrlKind.Check, Label = Words.ColourDps, Tip = Words.ColourDpsTip, Words = new[] { "Color", "Colour", "Colors", "DPS settings" },
                    GetBool = _ => config.ColourDps, SetBool = (_, on) => { config.ColourDps = on; config.Save(); },
                },
                new Ctrl
                {
                    Adult = true, When = NeedsDps, Kind = CtrlKind.Choice, Label = Words.ShowSectionsAsLabel, Choices = Words.SectionOrder.Select(v => Words.SectionViews[v]).ToArray(), Words = new[] { "DPS window" },
                    GetChoice = _ => Array.IndexOf(Words.SectionOrder, Math.Clamp(config.DpsSectionView, 0, 2)),
                    SetChoice = (_, i) => { config.DpsSectionView = Words.SectionOrder[i]; config.Save(); },
                },
            }, Adult: true),

            new Page("undress", "Undress", Words.GroupAdult, new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupWhileUndressing },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.UndressInParts, Field = "PartialUndress", Tip = Words.UndressInPartsTip },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.UnderwearFirst, Field = "UnderwearOn", Tip = Words.UnderwearFirstTip, Words = new[] { "Underwear" } },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupClothes },
                Custom(true, Words.GroupClothes, ClothesBody, MeasureClothes, "Clothes", "Wardrobe", "Slot", "Dye", "Glamourer", "Naked", "Underwear", "Layer"),
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupComesOffWith },
                Custom(true, Words.GroupComesOffWith, ComesOffWithBody, MeasureComesOffWith, "Accessories", "Earrings", "Necklace", "Ring", "Stays on"),
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupDressAgain },
                new Ctrl { Kind = CtrlKind.Button, Label = Words.GetDressed, Text = Words.GetDressed, Tip = Words.GetDressedTip, Words = new[] { "Redress" }, Click = s => s.RunSlappy("redress") },
                new Ctrl
                {
                    Kind = CtrlKind.Button, Label = Words.AskToDress(null), Text = Words.AskToDress(Fit.ShortestName), Tip = Words.AskToDressTip,
                    DynamicText = s => Words.AskToDress(s.PlayerTarget is { } t ? Fit.Phrase("", t.First, "", 140 * S, out _) : null),
                    When = s => NoTarget.Ready(s.PlayerTarget != null) ? null : Words.TargetFirst,
                    Click = s => { if (s.PlayerTarget != null) s.RunSlappy("dress target"); },
                },
            }, Adult: true),

            new Page("toys", "Toys", Words.GroupAdult, new[]
            {
                Custom("Toys", ToysBody, MeasureToys, "Intiface", "Buttplug", "Vibrator", Words.MaxStrength, Words.FindToys, Words.BuzzOnce, Words.StopAllToys, "Impacts", "Depth", "Slaps"),
            }, Adult: true),

            new Page("interface", "Interface", Words.GroupPlugin, new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupWindowLook },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Dropdown = true, Label = Words.ThemeLabel, Choices = Words.Themes, Tip = Words.ThemeTip,
                    Words = new[] { "Colour", "Color", "Look", "Dalamud", "Catppuccin" },
                    GetChoice = _ => (int)config.Theme, SetChoice = (_, i) => { config.Theme = (ThemeChoice)i; Theme.Choice = config.Theme; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.ReplaceWindows, Tip = Words.ReplaceWindowsTip,
                    GetBool = _ => config.ReplaceMainWindow, SetBool = (_, on) => { config.ReplaceMainWindow = on; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.DockOutlines, Tip = Words.DockOutlinesTip, Words = new[] { "Outline", "Attach", "Dock", "Snap", "Drag" },
                    GetBool = _ => config.DockOutlines, SetBool = (_, on) => { config.DockOutlines = on; config.Save(); },
                },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupMainWindow },
                new Ctrl
                {
                    // custom when it's neither
                    Kind = CtrlKind.Choice, Dropdown = true, Label = Words.PresetLabel, Choices = new[] { Words.PresetDefault, Words.PresetOriginal },
                    NoneText = Words.PresetCustom, Tip = Words.PresetTip, Words = new[] { "Preset", "Original", "Classic", "Default", "Layout", "Slappy" },
                    GetChoice = _ => config.LayoutIs(false) ? 0 : config.LayoutIs(true) ? 1 : -1,
                    SetChoice = (_, i) => { config.UseLayout(i == 1); config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Label = Words.BoxModeLabel, Choices = new[] { Words.Bars, Words.Boxes }, Tip = Words.BoxModeTip,
                    Words = new[] { "Box", "Boxes", "Bars", "Icon", "Big", "Original", "Box mode" },
                    GetChoice = _ => config.BoxMode ? 1 : 0, SetChoice = (_, i) => { config.BoxMode = i == 1; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Label = Words.TogetherFunLabel, Choices = new[] { Words.OneCard, Words.TwoCards }, Tip = Words.TogetherFunTip,
                    Words = new[] { "Grouped", "Group", "Original", "Boxes", "Side by side" },
                    GetChoice = _ => config.ActionsGrouped ? 1 : 0, SetChoice = (_, i) => { config.ActionsGrouped = i == 1; config.Save(); },
                },
                new Ctrl
                {
                    Adult = true, When = NeedsDps, Kind = CtrlKind.Choice, Label = Words.GiveReceiveLabel, Choices = new[] { Words.OneRowSwitch, Words.TwoRows }, Tip = Words.GiveReceiveTip,
                    Words = new[] { "DPS", "Original", "Rows" },
                    GetChoice = _ => config.DpsTwoRows ? 1 : 0, SetChoice = (_, i) => { config.DpsTwoRows = i == 1; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Label = Words.StopAllLabel, Choices = new[] { Words.SmallWord, Words.BigWord }, Tip = Words.StopAllSizeTip,
                    Words = new[] { "Stop", "Original", "Big" },
                    GetChoice = _ => config.BigStop ? 1 : 0, SetChoice = (_, i) => { config.BigStop = i == 1; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Label = Words.Layout, Choices = new[] { Words.Compact, Words.Expanded }, Tip = Words.LayoutTip,
                    GetChoice = _ => config.CompactActions ? 0 : 1, SetChoice = (_, i) => { config.CompactActions = i == 0; config.Save(); },
                },
                Custom(Words.OrderLabel, OrderBody, MeasureOrder, "Order", "Move", "Drag", "Sort", "Right now", "Sync", "Together", "Fun", "DPS"),
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.SyncListInMain, Tip = Words.SyncListInMainTip, Words = new[] { "Sync", "Pairs", "List", "Main window" },
                    GetBool = _ => config.SyncListInMain, SetBool = (_, on) => { config.SyncListInMain = on; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.GreyNoTarget, Tip = Words.GreyNoTargetTip, Words = new[] { "Gray", "Grey", "Disabled", "Target" },
                    GetBool = _ => config.GreyNoTarget, SetBool = (_, on) => { config.GreyNoTarget = on; config.Save(); },
                },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.QuickBar },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.QuickBarShow, Tip = Words.QuickBarShowTip, Words = new[] { "Hotbar", "Toolbar", "Shortcut", "Favorite", "Floating" },
                    GetBool = _ => config.QuickBar, SetBool = (_, on) => { config.QuickBar = on; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.QuickBarLock, Tip = Words.QuickBarLockTip, When = NeedsBar, Words = new[] { Words.QuickBar, "Move" },
                    GetBool = _ => config.QuickBarLocked, SetBool = (_, on) => { config.QuickBarLocked = on; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.QuickBarCombat, When = NeedsBar, Words = new[] { Words.QuickBar, "Fight" },
                    GetBool = _ => config.QuickBarHideInCombat, SetBool = (_, on) => { config.QuickBarHideInCombat = on; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Label = Words.QuickBarWay, Choices = Words.QuickBarWays, When = NeedsBar, Words = new[] { Words.QuickBar, "Vertical", "Horizontal" },
                    GetChoice = _ => config.QuickBarColumn ? 1 : 0, SetChoice = (_, i) => { config.QuickBarColumn = i == 1; config.Save(); },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Choice, Label = Words.QuickBarSize, Choices = Words.QuickBarSizes, When = NeedsBar, Words = new[] { Words.QuickBar, "Big", "Scale" },
                    GetChoice = _ => Math.Clamp(config.QuickBarSize, 0, 2), SetChoice = (_, i) => { config.QuickBarSize = i; config.Save(); },
                },
                Custom(Words.QuickBarButtons, QuickBarBody, MeasureQuickBar, Words.QuickBar, "Hotbar", "Favorite"),
                // slappy 0.1.1885
                new Ctrl { Kind = CtrlKind.Group, Label = Words.PropsTitle, Since = DpsSections.V1885 },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.PropBubble, Field = "RpBubble", Main = true, Since = DpsSections.V1885, Tip = Words.PropBubbleTip, Words = new[] { "Props", "Bubble", "Floating" } },
                new Ctrl { Kind = CtrlKind.Check, Label = Words.PropLight, Field = "RpLoose", Main = true, Since = DpsSections.V1885, Tip = Words.PropLightTip, Words = new[] { "Props", "Models", "Toys", "Leash" } },
                new Ctrl
                {
                    Kind = CtrlKind.Slider, Label = Words.PropBubbleSize, Field = "RpBubbleScale", Main = true, Since = DpsSections.V1885, Min = 0.4f, Max = 2.5f, Format = "%.2fx",
                    EnabledBy = "RpBubble", EnabledByLabel = Words.PropBubble, Words = new[] { "Props", "Scale" },
                },
                new Ctrl
                {
                    Kind = CtrlKind.Slider, Label = Words.PropBubbleOpacity, Field = "RpBubbleOpacity", Main = true, Since = DpsSections.V1885, Min = 10, Max = 100, Scale = 100, Format = "%.0f%%",
                    EnabledBy = "RpBubble", EnabledByLabel = Words.PropBubble, Words = new[] { "Props", "See-through" },
                },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupButtonSize },
                new Ctrl
                {
                    Kind = CtrlKind.Slider, Label = Words.ButtonScaleLabel, Tip = Words.ButtonScaleTip, Min = 0, Max = 100, Format = "+%.0f %%", Reset = 0,
                    Words = new[] { "Size", "Bigger", "Scale" },
                    GetFloat = () => config.ButtonScale, SetFloat = v => { config.ButtonScale = (int)MathF.Round(v); config.Save(); },
                },
                Custom(Words.ScaleAppliesTo, ApplyToBody, MeasureApplyTo, "Button scale", "Size", "Bigger", Words.ScaleTogether, Words.ScaleFun),
            }, NeedsSlappyOn: false),

            new Page("help", Words.PageHelp, Words.GroupPlugin, new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupTutorials },
                new Ctrl
                {
                    Kind = CtrlKind.Button, Label = Words.ShowTutorial, Text = Words.ShowTutorial, Tip = Words.ShowTutorialTip,
                    Words = new[] { "Tutorial", "Help", "Tour", "Guide" }, Click = _ => ShowTutorial?.Invoke(),
                },
                new Ctrl
                {
                    Adult = true, When = NeedsDps, Kind = CtrlKind.Button, Label = Words.ShowDpsTutorial, Text = Words.ShowDpsTutorial, Tip = Words.ShowDpsTutorialTip,
                    Words = new[] { "Tutorial", "Help", "Tour", "Guide", "DPS" }, Click = _ => ShowDpsTutorial?.Invoke(),
                },
                new Ctrl
                {
                    Kind = CtrlKind.Button, Label = Words.ShowActionTutorial, Text = Words.ShowActionTutorial, Tip = Words.ShowActionTutorialTip,
                    Words = new[] { "Tutorial", "Help", "Tour", "Guide", "Clone", "Actor", "Try" }, Click = _ => ShowActionTutorial?.Invoke(),
                    When = s => s.Enabled ? null : Words.SlappyIsOff,
                },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupPlugins },
                Custom("Plugins", PluginsBody, MeasurePlugins, Words.LinkedPlugins.Select(p => p.Name).Concat(new[] { "Dependencies", "Installer" }).ToArray()),
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupSlappysOwn },
                new Ctrl { Kind = CtrlKind.Button, Label = Words.OpenOwnWindow, Text = Words.OpenOwnWindow, Tip = Words.OpenOwnWindowTip, Click = _ => openSlappyOwn() },
                new Ctrl { Kind = CtrlKind.Button, Label = Words.OpenSlappySettings, Text = Words.OpenSlappySettings, Tip = Words.OpenSlappySettingsTip, Click = _ => openSlappySettings() },
                new Ctrl { Kind = CtrlKind.Group, Label = Words.GroupTesters },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = Words.DebugModeLabel, Tip = Words.DebugModeTip, Words = new[] { "Debug", "Sample", "Ctrl+Alt" },
                    GetBool = _ => config.DebugMode, SetBool = (_, on) => { config.DebugMode = on; DebugMode.On = on; config.Save(); },
                },
            }, NeedsSlappyOn: false),

            new Page("stats", "Stats", Words.GroupPlugin, new[]
            {
                new Ctrl { MainSwitch = true, Kind = CtrlKind.Check, Label = Words.CountStats, Field = "StatsOn", Tip = Words.CountStatsTip },
                Custom(Words.CountStats, StatsNote, w => { Fit.CheckWrapped(Words.StatsKept, w, 2); Fit.CheckWrapped(Words.StatsKeptTitle, w, 3); }),
                Custom("Stats", StatsBody, MeasureStats, Words.StatRows.Select(r => r.Label).Append(Words.ResetStats).ToArray()),
            }, NeedsSlappyOn: false),

            TitlePage(),
        };
    }

    /// <summary>always there, so a long page doesn't make the controls narrower</summary>
    private const ImGuiWindowFlags Scrolls = ImGuiWindowFlags.AlwaysVerticalScrollbar;

    /// <summary>the same on every page, so controls don't move when you switch. stats and toys have their own</summary>
    private float TabColumn(float width)
    {
        var need = Shown.Where(p => !OwnColumn(p)).Select(p => ColumnFor(width, p)).DefaultIfEmpty(0).Max();
        return MathF.Min(width >= 400 * S ? MathF.Max(need, 140 * S) : need, width * 0.6f);
    }

    private static bool OwnColumn(Page p) => p.Id is "stats" or "title" or "toys";

    private float ColumnFor(float width, Page? only = null)
    {
        // only this page's labels
        if (only != null)
        {
            var own = only.Controls.Select(SettingsDrawer.LabelNeed).Concat(only.Id switch
            {
                "keys" => Words.Keys.Select(k => Fit.Width(k.Label)).Append(Fit.Width(Words.Jobs)).Append(Fit.Width(Words.HudLayouts)),
                "consent" => Words.ConsentRows.Select(r => Fit.Width(r.Label)),
                "toys" => Words.ToyRows.Select(r => Fit.Width(r.Label)).Append(Fit.Width(Words.MaxStrength)),
                "stats" => Words.StatRows.Select(r => Fit.Width(r.Label)),
                "title" => TitleNames.Select(n => Fit.Width(n) + SettingsDrawer.BoxWidth),
                "sync" => new[] { Fit.Width(Words.YourCode), Fit.Width(Words.Status) },
                _ => Array.Empty<float>(),
            }).DefaultIfEmpty(0).Max();
            return MathF.Min(own + Gap * 2, width * 0.6f);
        }
        // as wide as the longest label
        var need = Pages.SelectMany(p => p.Controls).Concat(DpsSections.SoundDistances).Select(SettingsDrawer.LabelNeed)
            .Concat(Words.Keys.Select(k => k.Label).Concat(new[] { Words.Jobs, Words.HudLayouts }).Select(Fit.Width))
            .DefaultIfEmpty(0).Max();
        return MathF.Min(MathF.Max(need + Gap * 3, 90 * S), width * 0.48f);
    }

    /// <summary>width is the page's room. with cards the tab reaches a bit past it on both sides</summary>
    public void Draw(float width, float height)
    {
        drawnFrame = ImGui.GetFrameCount();
        var all = width + CardPad * 2;
        DrawAll(all, height);
    }

    private static Theme T => Theme.Current;

    private void DrawPage(Page p, float width)
    {
        using var id = ImRaii.PushId(p.Id);
        drawer.Column = OwnColumn(p) ? ColumnFor(width, p) : TabColumn(width);
        var accent = T.SettingsTab;
        var debug = SyncDebugging && p.Id == "sync";
        if (debug)
        {
            var names = syncSamples!.Select(x => x.Name).ToArray();
            var pick = syncDebugState;
            if (DebugMode.Line(ImGui.GetCursorPosX(), width, names, ref pick)) ShowSyncSample(pick);
            SyncDebugLinesDrawn++;
        }
        var off = p.NeedsSlappyOn && !slappy.Enabled && !debug;
        if (off) OffBar(width);
        using var disabled = ImRaii.Disabled(off);
        drawer.Accent = accent;
        drawer.Draw(p.Controls, width);
        drawer.Accent = null;
    }

    private static bool Matches(string? text, string q) => text != null && text.Contains(q, StringComparison.OrdinalIgnoreCase);

    private void Results(float width, string q)
    {
        drawer.Column = TabColumn(width);
        // a key found by searching can be set here too
        if (ourCapture)
        {
            if (slappy.CapturingKey == 0) ourCapture = false;
            else slappy.CaptureTick();
        }
        var any = false;
        foreach (var p in Shown)
        {
            using var id = ImRaii.PushId(p.Id);
            var whole = Matches(p.Name, q);
            string? group = null;
            var shown = false;
            var accent = T.Neutral;
            var controls = (0, 0);
            string? titled = null;
            foreach (var c in p.Controls.Where(drawer.Visible))
            {
                if (c.Kind == CtrlKind.Group) { group = c.Label; continue; }
                // in tooltips too, so you don't need to know the name
                if (!whole && !Matches(c.Label, q) && !c.Words.Any(w => Matches(w, q)) && !Matches(group, q) && !Matches(c.Tip, q)) continue;
                if (!shown)
                {
                    controls = T.PushCard(accent);
                    if (!T.Cards) ImGui.Dummy(new Vector2(1, Gap));
                    shown = true;
                }
                // like "Interface > Main window"
                var title = group != null ? p.Name + " > " + group : p.Name;
                if (title != titled)
                {
                    if (titled != null) ImGui.Dummy(new Vector2(1, Gap));
                    Heading(title, T.Neutral);
                    Fit.Check(title, width);
                    titled = title;
                }
                using var off = ImRaii.Disabled(p.NeedsSlappyOn && !slappy.Enabled);
                drawer.Accent = accent;
                // only the keys that match
                if (p.Id == "keys" && !whole && MatchingKeys(q) is { Count: > 0 } keys)
                {
                    var x0 = ImGui.GetCursorPosX();
                    foreach (var k in keys) KeyRow(k, x0, width);
                }
                else drawer.Draw(new[] { c }, width);
                drawer.Accent = null;
                any = true;
            }
            if (shown)
            {
                Theme.PopCard(controls);
                if (T.Cards) ImGui.Dummy(new Vector2(1, CardGap));
            }
        }
        if (!any) Gui.TxtDim(Words.NothingFound);
    }

    private static List<(string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip)> MatchingKeys(string q) =>
        Words.Keys.Where(k => (MainWindow.AdultOn || !Words.AdultKey(k.Which)) && (Matches(k.Label, q) || Matches(k.Group, q) || Matches(k.Tip, q))).ToList();

    private float Col => drawer.Column;

    /// <summary>says slappy is off, with a button to turn it on</summary>
    private void OffBar(float width)
    {
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, H + Gap * 2);
        ImGui.GetWindowDrawList().AddRectFilled(p, p + size, Theme.U32(T.Washed(T.Well, 0.08f)), ImGui.GetStyle().FrameRounding);
        var bw = Fit.Width(Words.TurnOn) + Pad * 2;
        ImGui.SetCursorScreenPos(p + new Vector2(Pad, Gap));
        RowText(Words.SlappyOffBar);
        ImGui.SetCursorScreenPos(p + new Vector2(width - Gap - bw, Gap));
        if (Button("##turnon", null, Words.TurnOn, new Vector2(bw, H), lit: true, accent: T.Settings)) slappy.SetEnabled(true);
        ImGui.SetCursorScreenPos(p + new Vector2(0, size.Y));
        ImGui.Dummy(new Vector2(width, Gap));
    }

    /// <summary>three ticks next to the label</summary>
    private void ApplyToBody(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        LabelCell(Words.ScaleAppliesTo, Words.ScaleAppliesToTip);
        var first = true;
        var x = 0f;
        void Tick(string label, bool on, Action<bool> set)
        {
            // wraps when the row is full
            var need = SettingsDrawer.BoxWidth + Fit.Width(label);
            if (first) { ImGui.SameLine(x0 + Col); x = need; }
            else if (Col + x + Gap * 3 + need <= width) { ImGui.SameLine(0, Gap * 3); x += Gap * 3 + need; }
            else { ImGui.SetCursorPosX(x0 + Col); x = need; }
            first = false;
            if (Gui.Check(label + "##applyto", ref on)) { set(on); config.Save(); }
        }
        Tick(Words.ScaleTogether, config.ScaleTogether, on => config.ScaleTogether = on);
        Tick(Words.ScaleFun, config.ScaleFun, on => config.ScaleFun = on);
        if (MainWindow.AdultOn && NeedsDps(slappy) == null) Tick(Words.ScaleDps, config.ScaleDps, on => config.ScaleDps = on);
    }

    private void MeasureApplyTo(float width)
    {
        Fit.Check(Words.ScaleAppliesTo, Col - Gap);
        foreach (var l in new[] { Words.ScaleTogether, Words.ScaleFun, Words.ScaleDps }) Fit.Check(l, width - Col - SettingsDrawer.BoxWidth);
    }

    private void LabelCell(string label, string? tip = null, bool dim = false)
    {
        ImGui.AlignTextToFramePadding();
        if (dim) Gui.TxtDim(label); else Gui.Txt(label);
        Tip(tip);
        Fit.Check(label, Col - Gap);
    }

    private bool B(string field) => slappy.GetSetting(field, true) is true;
    private int I(string field) => slappy.GetSetting(field, true) is int v ? v : 0;
    private void Write(string field, object value) => slappy.SetSetting(field, value, main: true);

    private void SubHeading(string text, float width) => drawer.Heading(text, width);

    private void SyncBody(float width)
    {
        var found = slappy.SyncPluginsFound();
        var auto = B("AutoPair");
        var label = Words.PairThrough(found);
        if (slappy.Sync().State == SyncState.Off && !SyncDebugging) { sync.Page(width); return; }
        // on the same line if both fit
        var boxW = SettingsDrawer.BoxWidth + Fit.Width(label);
        var enabledY = ImGui.GetItemRectMin().Y;
        if (SharesLine(width, label)) ImGui.SameLine(ImGui.GetCursorPosX() + width - boxW);
#if SELFTEST
        if (!syncLineLogged)
        {
            syncLineLogged = true;
            Plugin.Log.Information($"SelfTest Sync top line drawn: Enabled at y {enabledY:0}, support at y {ImGui.GetCursorScreenPos().Y:0}");
        }
#endif

        if (Check(label + "##autopair", ref auto) && !SyncDebugging) slappy.SetAutoPair(auto);
        Fit.Check(label, width - SettingsDrawer.BoxWidth);
        Tip(Words.PairThroughTip(found) + (found.Count == 0 && auto ? "\n" + Words.NoSyncPlugin : ""));

        sync.Page(width);
    }

    /// <summary>both labels, both boxes and some room</summary>
    private static bool SharesLine(float width, string label) =>
        SettingsDrawer.BoxWidth * 2 + Fit.Width(Words.SyncWithPlayers) + Fit.Width(label) + Gap * 4 <= width + 0.5f;

#if SELFTEST
    private bool syncLineLogged;
#endif
    private void MeasureSync(float width)
    {
#if SELFTEST
        foreach (var n in new[] { 0, 1, 2 })
            {
                var l = Words.PairThrough(Enumerable.Range(0, n).Select(i => i == 0 ? "Lightless" : "Snowcloak").ToList());
                Plugin.Log.Information($"SelfTest Sync top line \"{l}\": {(SharesLine(width, l) ? "beside Enabled" : "under it")} at {width:0} px");
            }
#endif
        foreach (var n in new[] { 0, 1, 2 })
        {
            var found = Enumerable.Range(0, n).Select(i => i == 0 ? "Lightless" : "Snowcloak").ToList();
            Fit.Check(Words.PairThrough(found), width - SettingsDrawer.BoxWidth);
        }
        SyncView.MeasurePage(width, slappy.SyncPluginsFound());
    }

    private void ConsentBody(float width) => sync.ConsentGrid(width, Col);

    private void MeasureConsent(float width) => SyncView.MeasureConsent(width, Col);

    private void KeysBody(float width)
    {
        if (ourCapture)
        {
            if (slappy.CapturingKey == 0) ourCapture = false;
            else slappy.CaptureTick();
        }
        var x0 = ImGui.GetCursorPosX();
        // first, because it decides if any key below works
        drawer.Heading(Words.WhenKeysWork, width, first: true);
        WhenKeysWork(x0, width);

        string? group = null;
        foreach (var k in Words.Keys.Where(k => MainWindow.AdultOn || !Words.AdultKey(k.Which)))
        {
            if (k.Group != group)
            {
                ImGui.SetCursorPosX(x0);
                drawer.Heading(k.Group, width);
                group = k.Group;
            }
            KeyRow(k, x0, width);
        }
    }

    private void WhenKeysWork(float x0, float width)
    {
        ImGui.SetCursorPosX(x0);
        LabelCell(Words.Jobs, Words.JobsTip);
        ImGui.SameLine(x0 + Col);
        var jobs = slappy.GetSetting("KeybindJobs", true) as List<uint>;
        ImGui.SetNextItemWidth(width - Col);
        using (var combo = Gui.Combo("##jobs", jobs is { Count: > 0 } ? Words.JobsShown(jobs.Count) : Words.AllJobs))
        {
            if ((bool)combo && jobs != null)
                foreach (var job in slappy.Jobs())
                {
                    var on = jobs.Contains(job.Id);
                    if (Check($"{job.Short}  {job.Name}##{job.Id}", ref on))
                    {
                        if (on) jobs.Add(job.Id); else jobs.Remove(job.Id);
                        Write("KeybindJobs", jobs);
                    }
                }
        }
        Tip(Words.JobsTip);
        // none ticked means all
        ImGui.SetCursorPosX(x0);
        LabelCell(Words.HudLayouts, Words.HudLayoutsTip);
        var huds = I("KeybindHuds") & 15;
        // spread over the width of the jobs bar
        var hudW = SettingsDrawer.BoxWidth + Fit.Width("4");
        var hudStep = MathF.Max((width - Col - hudW) / 3, hudW + Gap);
        for (var i = 0; i < 4; i++)
        {
            ImGui.SameLine(x0 + Col + i * hudStep);
            var on = huds == 0 || (huds & (1 << i)) != 0;
            if (Check($"{i + 1}##hud{i}", ref on))
            {
                var all = huds == 0 ? 15 : huds;
                var next = on ? all | (1 << i) : all & ~(1 << i);
                if (next != 0) Write("KeybindHuds", next == 15 ? 0 : next);
            }
            Tip(Words.HudLayoutsTip + (huds != 0 && (huds & ~(1 << i)) == 0 ? "\n" + Words.LastHud : ""));
        }
        // under the boxes if it fits, else its own row
        ImGui.SetCursorPosX(WeaponInColumn(width) ? x0 + Col : x0);
        var weapon = !B("KeybindNoWeapon");
        if (Check(Words.WithWeapon, ref weapon)) Write("KeybindNoWeapon", !weapon);
        Tip(Words.WithWeaponTip);
        ImGui.SetCursorPosX(WeaponInColumn(width) ? x0 + Col : x0);
        var has = slappy.HasSetting("OverrideGameKeybinds");
        using (ImRaii.Disabled(!has))
        {
            var block = B("OverrideGameKeybinds");
            if (Check(Words.OverrideGameKeybinds, ref block) && has) Write("OverrideGameKeybinds", block);
        }
        Tip(has ? Words.OverrideGameKeybindsTip : Words.MissingSetting);
    }

    /// <summary>name, key, hold or toggle, then clear, reset or a lock</summary>
    private void KeyRow((string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip) k, float x0, float width)
    {
        using var id = ImRaii.PushId(k.Which);
        ImGui.SetCursorPosX(x0);
        if (!slappy.HasSetting(k.Field))
        {
            LabelCell(k.Label, Words.MissingSetting, dim: true);
            return;
        }
        LabelCell(k.Label, k.Tip);
        ImGui.SameLine(x0 + Col);
        var combo = I(k.Field);
        var capturing = slappy.CapturingKey == k.Which && ourCapture;
        var waiting = capturing && slappy.CaptureSoFar == 0;
        var start = Words.KeyDefault(k.Which);
        var mode = k.Toggle != null && slappy.HasSetting(k.Toggle) ? k.Toggle : null;
        var note = k.Note != null && slappy.HasSetting(k.Note) ? k.Note : null;
        // the same on every row, so the keys line up
        var room = KeyRoom(width);
        // the part that can't change is grey
        var (before, after) = Words.KeyFixed(k.Which, slappy.KeyLabel(I("LeftHandKey")));
        var pre = before != null ? before + " + " : "";
        var post = after != null ? " + " + after : "";
        var keyW = room;
        // "Esc cancels" if it fits
        var text = capturing ? (!waiting ? SoFar(slappy.KeyLabel(slappy.CaptureSoFar), keyW - Pad * 2)
                : Fit.Width(Words.PressKeysEsc) <= keyW - Pad * 2 ? Words.PressKeysEsc : Words.PressKeysShort)
            : combo == 0 ? Words.NotSet : slappy.KeyLabel(combo);
        // nothing set, so no "Grab + Not set"
        if (waiting || (combo == 0 && !capturing)) pre = post = "";
        // the key comes first, the tooltip has the rest
        if (Fit.Width(pre + text + post) > keyW - Pad * 2 || Fit.Width(pre + Fit.ShortestName + post) > keyW - Pad * 2) pre = post = "";
        var keyText = Fit.Phrase(pre, text, post, keyW - Pad * 2, out var cut);
        var p0 = ImGui.GetCursorScreenPos();
        if (Button("##key", null, "", new Vector2(keyW, H), bright: true))
        {
            if (capturing) { slappy.CancelCapture(); ourCapture = false; }
            else
            {
                slappy.StartCapture(k.Which);
                ourCapture = slappy.CapturingKey == k.Which;
            }
        }
        var hovered = ImGui.IsItemHovered();
        if (capturing) Gui.CaptureRing(p0, new Vector2(keyW, H), T.Settings);
        Gui.KeyWords(p0, new Vector2(keyW, H), pre, keyText.Substring(pre.Length, keyText.Length - pre.Length - post.Length), post, combo != 0 || capturing,
            capturing || hovered ? T.Settings.Colour : null);
        Tip(capturing ? Words.PressKeysTip : Words.ClickToChange + "\n" + (cut ? pre + text + post + "\n" : "") + k.Tip + (before ?? after) switch
        {
            null => "",
            var f => "\n" + Words.FixedPartTip(f),
        } + (k.Clearable ? "" : "\n" + Words.AlwaysSetTip));
        // rows without toggle or note leave that column empty
        KeyIcon(k, combo, start, x0, width);
        ImGui.SameLine(x0 + width - H * 2 - Gap);
        if (mode != null)
        {
            var toggle = B(mode);
            if (Icon("##mode", FontAwesomeIcon.ToggleOn, null, lit: toggle, accent: T.Settings)) Write(mode, !toggle);
            Tip(Words.ToggleWord + ": " + Words.ToggleTip + "\n" + (toggle ? Words.ToggleNowOn : Words.ToggleNowOff));
        }
        else if (note != null)
        {
            var shown = !B(note);
            var open = Icon("##note", FontAwesomeIcon.StickyNote, null, lit: shown, accent: T.Settings);
#if SELFTEST
            if (TestPage == "keys" && k.Which == 3 && !noteTested) open = noteTested = true;
#endif
            if (open) ImGui.OpenPopup("##notemenu");
            Tip(Words.StatusNote + ": " + Words.StatusNoteTip + "\n" + (shown ? Words.NoteShown : Words.NoteHidden));
            NoteMenu(k.Label, note, "StatusNoteWays");
        }
        else ImGui.Dummy(new Vector2(H, H));
    }

#if SELFTEST
    private bool noteTested;
#endif

    private static float NoteMenuW => 250 * S;

    /// <summary>one key's status note: on or off, and where it shows</summary>
    private void NoteMenu(string label, string hide, string field)
    {
        ImGui.SetNextWindowSize(new Vector2(NoteMenuW + ImGui.GetStyle().WindowPadding.X * 2, 0));
        using var popup = ImRaii.Popup("##notemenu");
        if (!popup) return;
        var x0 = ImGui.GetCursorPosX();
        Txt(Words.NoteOf(label));
        var pick = B(hide) ? 1 : 0;
        if (Segmented("##noteon", Words.NoteEnabled, Words.NoteDisabled, ref pick, T.Settings)) Write(hide, pick == 1);
        var off = B(hide);
        var has = slappy.HasSetting(field);
        var ways = has && slappy.GetSetting(field, true) is Enum e ? Convert.ToInt32(e) : 1;
        var each = MathF.Floor((NoteMenuW - Gap * 2) / 3);
        for (var i = 0; i < Words.NoteWays.Length; i++)
        {
            var (name, tip) = Words.NoteWays[i];
            var lit = (ways & (1 << i)) != 0;
            var last = ways == 1 << i;
            if (i > 0) ImGui.SameLine(x0 + i * (each + Gap));
            if (Button("##way" + i, null, name, new Vector2(each, H), lit: lit && has && !off, enabled: has && !off, accent: T.Settings) && !last) Write(field, ways ^ (1 << i));
            Tip(!has ? Words.MissingSetting : off ? Words.NoteEnableFirst : tip + "\n" + Words.BothNotes + (last ? "\n" + Words.LastNoteWay : ""));
        }
        // the spot is the same for both notes
        var screen = has && !off && (ways & 1) != 0;
        var half = MathF.Floor((NoteMenuW - Gap) / 2);
        if (Button("##movenotes", null, slappy.NotesMoving ? Words.MoveNotesDone : Words.MoveNotes, new Vector2(half, H), enabled: screen, rim: true)) slappy.SetNotesMoving(!slappy.NotesMoving);
        Tip(!has ? Words.MissingSetting : screen ? Words.MoveNotesTip : Words.NoteOnScreenFirst);
        ImGui.SameLine(x0 + half + Gap);
        if (Button("##resetnotes", null, Words.ResetNotes, new Vector2(half, H), enabled: screen, rim: true))
        {
            Write("NoteX", 0.5f);
            Write("NoteY", 0.2f);
        }
        Tip(!has ? Words.MissingSetting : screen ? Words.ResetNotesTip : Words.NoteOnScreenFirst);
        var locked = slappy.HasSetting("NotesLocked") && B("NotesLocked");
        if (Button("##locknotes", null, Words.LockNotes, new Vector2(NoteMenuW, H), lit: locked && screen, enabled: screen, rim: true, accent: T.Settings)) Write("NotesLocked", !locked);
        Tip(!has ? Words.MissingSetting : screen ? Words.LockNotesTip : Words.NoteOnScreenFirst);
    }

    /// <summary>with "+ ..." if it fits</summary>
    internal static string SoFar(string keys, float room) => Fit.Width(keys + " + ...") <= room ? keys + " + ..." : keys;

    private bool WeaponInColumn(float width) => Fit.Width(Words.WithWeapon) + SettingsDrawer.BoxWidth <= width - Col;

    private void KeyIcon((string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip) k, int combo, int start,
        float x0, float width)
    {
        // some keys can be changed but not removed
        ImGui.SameLine(x0 + width - H);
        if (k.Clearable)
        {
            if (combo != 0 && Icon("##clear", FontAwesomeIcon.Times, Words.Clear + ": " + Words.ClearKeyTip)) Write(k.Field, 0);
            if (combo == 0) ImGui.Dummy(new Vector2(H, H));
        }
        else if (start != 0)
        {
            // greyed while it's slappy's own
            var changed = combo != start;
            var clicked = Icon("##reset", FontAwesomeIcon.Undo,
                changed ? Words.Reset + ": " + Words.ResetKeyTip + " (" + slappy.KeyLabel(start) + ")" : Words.AlreadySlappyKey, enabled: changed);
            // right click resets everywhere else, so here too
            if (changed && (clicked || ImGui.IsItemClicked(ImGuiMouseButton.Right))) Write(k.Field, start);
        }
        else ImGui.Dummy(new Vector2(H, H));
    }

    /// <summary>what's left of the row</summary>
    private float KeyRoom(float width) => width - Col - H * 2 - Gap * 2;

    private void MeasureKeys(float width)
    {
        Fit.Check(Words.WhenKeysWork, width);
        foreach (var l in new[] { Words.Jobs, Words.HudLayouts }) Fit.Check(l, Col - Gap);
        foreach (var t in new[] { Words.AllJobs, Words.JobsShown(42) }) Fit.Check(t, width - Col - ImGui.GetFrameHeight() - FramePadX * 2);
        Fit.CheckWidth("HUD layouts 1 2 3 4", 4 * (SettingsDrawer.BoxWidth + Fit.Width("4")) + 3 * Gap, width - Col);
        Fit.Check(Words.WithWeapon, (WeaponInColumn(width) ? width - Col : width) - SettingsDrawer.BoxWidth);
        Fit.Check(Words.OverrideGameKeybinds, (WeaponInColumn(width) ? width - Col : width) - SettingsDrawer.BoxWidth);
        foreach (var k in Words.Keys.Where(k => k.Note != null)) Fit.Check(Words.NoteOf(k.Label), NoteMenuW);
        foreach (var (name, _) in Words.NoteWays) Fit.Check(name, (NoteMenuW - Gap * 2) / 3 - 8 * S);
        foreach (var t in new[] { Words.MoveNotes, Words.MoveNotesDone, Words.ResetNotes, Words.LockNotes }) Fit.Check(t, (NoteMenuW - Gap) / 2 - 8 * S);
        var keyRoom = KeyRoom(width) - Pad * 2;
        // "Grab +" goes first when there's no room. three modifiers may get cut, the tooltip has all of it
        foreach (var t in new[] { Words.PressKeysShort, Words.NotSet, "Shift + Alt + L" }) Fit.Check(t, keyRoom);
        foreach (var k in Words.Keys) Fit.Check(k.Label, Col - Gap);
        foreach (var g in Words.Keys.Select(k => k.Group).Distinct()) Fit.Check(g, width);
    }

    private void EachSound(float width, Ctrl[] distances)
    {
        ImGui.Dummy(new Vector2(1, Gap));
        var flags = eachSoundOpen ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
        ImGui.SetNextItemOpen(eachSoundOpen);
        eachSoundOpen = ImGui.TreeNodeEx(Words.EachDpsSound + "##eachsound", flags | ImGuiTreeNodeFlags.NoTreePushOnOpen);
        Tip(Words.EachDpsSoundTip);
        Fit.Check(Words.EachDpsSound, width - ImGui.GetTreeNodeToLabelSpacing());
        if (!eachSoundOpen) return;
        using var off = ImRaii.Disabled(!B("SoundDps"));
        drawer.Draw(distances, width);
    }

    private void MeasureEachSound(float width, Ctrl[] distances)
    {
        Fit.Check(Words.EachDpsSound, width - ImGui.GetTreeNodeToLabelSpacing());
        drawer.Measure(distances, width);
    }

    private void ToysBody(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        var on = B("ToysOn");
        if (Gui.MainSwitch("##toyson", Words.ConnectToys, ref on, width, Words.ConnectToysTip, T.Settings)) slappy.SetToysOn(on);

        // the address needs the whole width
        Gui.Txt(Words.IntifaceAddress);
        Tip(Words.IntifaceAddressTip);
        var defaultW = ButtonWidth(null, Words.Default);
        var url = slappy.GetSetting("ToysUrl", true) as string ?? "";
        urlEdit ??= url;
        ImGui.SetCursorPosX(x0);
        Gui.Input("##url", "", ref urlEdit, 200, width - defaultW - Gap);
        if (ImGui.IsItemDeactivatedAfterEdit() && urlEdit.Trim().Length > 0) Write("ToysUrl", urlEdit.Trim());
        if (!ImGui.IsItemActive() && urlEdit != url) urlEdit = url;
        Tip(Words.IntifaceAddressTip);
        ImGui.SameLine(0, Gap);
        var standard = slappy.DefaultToysUrl;
        if (Button("##urldefault", null, Words.Default, new Vector2(defaultW, H), enabled: url != standard)) { Write("ToysUrl", standard); urlEdit = standard; }
        Tip(Words.DefaultTip(standard));

        var toys = slappy.Toys();
        ImGui.SetCursorPosX(x0);
        LabelCell(Words.Status);
        ImGui.SameLine(x0 + Col);
        var status = !slappy.Enabled ? Words.ToysOffSlappy : !on ? Words.ToysOff : toys.Status.Length > 0 ? toys.Status : Words.Connecting;
        ImGui.PushTextWrapPos(x0 + width);
        Gui.Txt(status);
        ImGui.PopTextWrapPos();
        ImGui.SetCursorPosX(x0);
        var findW = ButtonWidth(null, Words.FindToys);
        var buzzW = ButtonWidth(null, Words.BuzzOnce);
        var stopW = ButtonWidth(FontAwesomeIcon.Ban, Words.StopAllToys);
        if (Button("##find", null, Words.FindToys, new Vector2(findW, H), enabled: toys.Connected)) slappy.FindToys();
        Tip(toys.Connected ? Words.FindToysTip : Words.NotConnectedYet);
        ImGui.SameLine(0, Gap);
        if (Button("##buzz", null, Words.BuzzOnce, new Vector2(buzzW, H), enabled: toys.Connected && toys.Toys.Count > 0)) slappy.BuzzOnce();
        Tip(toys.Connected ? Words.BuzzOnceTip : Words.NotConnectedYet);
        ImGui.SameLine(x0 + width - stopW);
        if (Button("##stop", FontAwesomeIcon.Ban, Words.StopAllToys, new Vector2(stopW, H), danger: true)) slappy.StopAllToys();
        Tip(Words.StopAllToysTip);

        if (on && toys.Connected)
        {
            if (toys.Toys.Count == 0)
            {
                ImGui.PushTextWrapPos(x0 + width);
                Gui.TxtDim(Words.NoToysYet);
                ImGui.PopTextWrapPos();
            }
            var off = slappy.GetSetting("ToysDevicesOff", true) as HashSet<string>;
            foreach (var toy in toys.Toys)
            {
                using var id = ImRaii.PushId(toy.Name);
                var used = off == null || !off.Contains(toy.Name);
                var name = Fit.Phrase("", toy.Shown.Length > 0 ? toy.Shown : toy.Name, "", width - SettingsDrawer.BoxWidth - Fit.Width(Words.Motors(12, true)) - Gap * 3, out var cut);
                ImGui.SetCursorPosX(x0);
                if (Check(name, ref used)) slappy.SetToyOn(toy.Name, used);
                if (cut) Tip(toy.Shown);
                var motors = Words.Motors(toy.Motors, toy.Strokes);
                ImGui.SameLine(x0 + width - Fit.Width(motors));
                Gui.TxtDim(motors);
                ToyRoute(toy, used, x0 + SettingsDrawer.BoxWidth, width - SettingsDrawer.BoxWidth);
            }
        }

        ImGui.Dummy(new Vector2(1, Gap));
        ImGui.SetCursorPosX(x0);
        var max = (slappy.GetSetting("ToysMax", true) as float? ?? 0.6f) * 100f;
        LabelCell(Words.MaxStrength, Words.MaxStrengthTip);
        ImGui.SameLine(x0 + Col);
        if (Bar("##max", "", ref max, 0, 100, "%.0f%%", width - Col)) Write("ToysMax", Math.Clamp(max, 0, 100) / 100f);
        Tip(Words.MaxStrengthTip);

        var (meW, byW, strengthX) = ToyColumns(width);
        ImGui.SetCursorPosX(x0 + Col);
        Gui.TxtDim(Words.ToMe);
        Tip(Words.ToMeTip);
        ImGui.SameLine(x0 + Col + meW);
        Gui.TxtDim(Words.ByMe);
        Tip(Words.ByMeTip);
        ImGui.SameLine(x0 + strengthX);
        Gui.TxtDim(Words.Strength);
        foreach (var (label, key, tip) in Words.ToyRows)
        {
            using var id = ImRaii.PushId(key);
            ImGui.SetCursorPosX(x0);
            LabelCell(label, tip);
            ImGui.SameLine(x0 + Col);
            // the remote row is newer, and only ever done to you
            var missing = !slappy.HasSetting($"Toys{key}Taken");
            using var greyed = ImRaii.Disabled(missing);
            var taken = !missing && B($"Toys{key}Taken");
            if (Check("##taken", ref taken)) Write($"Toys{key}Taken", taken);
            Tip(missing ? Words.MissingSetting : Words.ToMeTip);
            var given = false;
            if (!Words.ToyTakenOnly(key))
            {
                ImGui.SameLine(x0 + Col + meW);
                given = B($"Toys{key}Given");
                if (Check("##given", ref given)) Write($"Toys{key}Given", given);
                Tip(Words.ByMeTip);
            }
            ImGui.SameLine(x0 + strengthX);
            var strength = (slappy.GetSetting($"Toys{key}Strength", true) as float? ?? 1f) * 100f;
            using (ImRaii.Disabled(!taken && !given))
            {
                if (Bar("##strength", "", ref strength, 0, 100, "%.0f%%", width - strengthX)) Write($"Toys{key}Strength", Math.Clamp(strength, 0, 100) / 100f);
            }
            Tip(missing ? Words.MissingSetting : !taken && !given ? Words.TurnOnFirst(Words.ToMe) : tip);
            if (key != "Depth" || !slappy.HasSetting(Words.DepthFrom[0].Field)) continue;
            ImGui.SetCursorPosX(x0);
            LabelCell(Words.DepthAlso, Words.DepthAlsoTip);
            foreach (var (from, field) in Words.DepthFrom)
            {
                // one under the other: side by side they don't fit
                ImGui.SameLine(x0 + Col);
                var counts = B(field);
                if (Check(from, ref counts)) Write(field, counts);
                if (field != Words.DepthFrom[^1].Field) ImGui.Dummy(Vector2.Zero);
            }
        }
        ImGui.Dummy(new Vector2(1, Gap));
        ImGui.PushTextWrapPos(x0 + width);
        Gui.TxtDim(Words.ToysNote);
        ImGui.PopTextWrapPos();
    }

    /// <summary>under a toy: which rows it buzzes with, lit ones on, several at once</summary>
    private void ToyRoute(Toy toy, bool used, float x, float width)
    {
        if (slappy.ToyRouteOf(toy.Name) is not { } route) return;
        // a stroker that a level can't drive, or set to follow the depth, has nothing else to buzz (Toys.cs:229)
        var onlyStrokes = toy.Strokes && (route.Strokes || !toy.LevelMotors) && !toy.OtherMotors;
        if (toy.Strokes && toy.LevelMotors)
        {
            ImGui.SetCursorPosX(x);
            var strokes = route.Strokes;
            using (ImRaii.Disabled(!used))
                if (Check(Words.StrokesFollowDepth, ref strokes)) slappy.SetToyRoute(toy.Name, route with { Strokes = strokes });
            Tip(!used ? Words.TurnToyOnFirst : Words.StrokesFollowDepthTip);
        }
        var each = MathF.Floor((width - Gap * 3) / 4);
        var lit = new[] { route.Impacts, route.Depth, route.Slaps, route.Remote };
        for (var i = 0; i < 4; i++)
        {
            var (name, tip) = Words.ToyRouteNames[i];
            if (i == 0) ImGui.SetCursorPosX(x);
            else ImGui.SameLine(x + i * (each + Gap));
            var enabled = used && !onlyStrokes;
            if (Button("##route" + i, null, name, new Vector2(each, H), lit: lit[i] && enabled, enabled: enabled, accent: T.Settings))
            {
                lit[i] = !lit[i];
                slappy.SetToyRoute(toy.Name, route with { Impacts = lit[0], Depth = lit[1], Slaps = lit[2], Remote = lit[3] });
            }
            Tip(!used ? Words.TurnToyOnFirst : onlyStrokes ? Words.ToyOnlyStrokes : tip);
        }
    }

    private (float MeW, float ByW, float StrengthX) ToyColumns(float width)
    {
        var meW = MathF.Max(Fit.Width(Words.ToMe), SettingsDrawer.BoxWidth) + Gap * 3;
        var byW = MathF.Max(Fit.Width(Words.ByMe), SettingsDrawer.BoxWidth) + Gap * 3;
        return (meW, byW, Col + meW + byW);
    }

    private void MeasureToys(float width)
    {
        Fit.Check(Words.ConnectToys, width - Pad * 3 - SettingsDrawer.BoxWidth);
        Fit.Check(Words.IntifaceAddress, width);
        Fit.Check(Words.Status, Col - Gap);
        foreach (var t in new[] { Words.ToysOff, Words.ToysOffSlappy, Words.Connecting, "Connected to Intiface Central", "Can't reach Intiface Central" })
            Fit.CheckWrapped(t, width - Col, 2);
        Fit.CheckWidth("Find toys + Buzz once + Stop all toys",
            ButtonWidth(null, Words.FindToys) + ButtonWidth(null, Words.BuzzOnce) + ButtonWidth(FontAwesomeIcon.Ban, Words.StopAllToys) + Gap * 3, width);
        Fit.CheckWrapped(Words.NoToysYet, width, 2);
        Fit.CheckWidth("toy: name + 12 motors", SettingsDrawer.BoxWidth + Fit.Width(Fit.ShortestName) + Fit.Width(Words.Motors(12, true)) + Gap * 3, width);
        var routeW = width - SettingsDrawer.BoxWidth;
        foreach (var (name, tip) in Words.ToyRouteNames)
        {
            Fit.Check(name, MathF.Floor((routeW - Gap * 3) / 4) - 8 * S);
            Fit.CheckWrapped(tip, 320 * S, 2);
        }
        Fit.Check(Words.StrokesFollowDepth, routeW - SettingsDrawer.BoxWidth);
        foreach (var t in new[] { Words.StrokesFollowDepthTip, Words.ToyOnlyStrokes, Words.TurnToyOnFirst, Words.MissingSetting }) Fit.CheckWrapped(t, 320 * S, 2);
        Fit.Check(Words.MaxStrength, Col - Gap);
        var (_, _, strengthX) = ToyColumns(width);
        Fit.Check(Words.Strength, width - strengthX);
        Fit.Check("100%", width - strengthX - FramePadX * 2);
        foreach (var (label, _, _) in Words.ToyRows) Fit.Check(label, Col - Gap);
        Fit.Check(Words.DepthAlso, Col - Gap);
        foreach (var (from, _) in Words.DepthFrom) Fit.Check(from, width - Col - SettingsDrawer.BoxWidth);
        Fit.CheckWrapped(Words.ToysNote, width, 2);
        Fit.CheckWidth("address + Default", 120 * S + Gap + ButtonWidth(null, Words.Default), width);
    }

    private static string StatText(int n1, string w1, int? n2, string? w2) =>
        n2 is { } b && w2 != null ? $"{n1} {w1} · {b} {w2}" : $"{n1} {w1}";

    private static (string Word, Vector4 Colour) PluginWord(PluginLinks.State state) => state switch
    {
        PluginLinks.State.Running => (Words.PluginRunning, Theme.Current.Good),
        PluginLinks.State.Outdated => (Words.PluginOutdated, Theme.Current.Bad),
        PluginLinks.State.Off => (Words.PluginOff, Theme.Current.Bad),
        _ => (Words.PluginMissing, Theme.Current.TextDim),
    };

    private static float PluginButton => new[] { Words.PluginOpen, Words.PluginFind, Words.PluginManage }.Max(w => ButtonWidth(null, w));

    /// <summary>is each one here and running, and a button to open or find it</summary>
    private void PluginsBody(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        foreach (var (id, name, what) in Words.LinkedPlugins)
        {
            using var push = ImRaii.PushId(id);
            var (state, version, opens) = PluginLinks.Here(id);
            var (word, colour) = PluginWord(state);
            ImGui.SetCursorPosX(x0);
            RowText(name);
            Tip(version.Length > 0 ? what + "\n" + version : what);
            ImGui.SameLine(x0 + Col);
            RowText(word, colour: colour);
            // running, with nothing to open: no button
            if (state == PluginLinks.State.Running && !opens) continue;
            ImGui.SameLine(x0 + width - PluginButton);
            var (label, tip) = state switch
            {
                PluginLinks.State.Running => (Words.PluginOpen, (string?)null),
                PluginLinks.State.Missing => (Words.PluginFind, Words.PluginFindTip),
                _ => (Words.PluginManage, Words.PluginManageTip),
            };
            if (Button("##plugin", null, label, new Vector2(PluginButton, H)))
            {
                if (state == PluginLinks.State.Running) PluginLinks.Open(id);
                else PluginLinks.InInstaller(id, name);
            }
            Tip(tip);
        }
    }

    private void MeasurePlugins(float width)
    {
        foreach (var (_, name, what) in Words.LinkedPlugins)
        {
            Fit.Check(name, Col - Gap);
            Fit.CheckWrapped(what, 320 * S, 2);
        }
        Fit.Check(Words.PluginMissing, width - Col - PluginButton - Gap);
    }

    private void StatsBody(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        // no 18+ stats with 18+ off
        foreach (var adult in MainWindow.AdultOn ? new[] { false, true } : new[] { false })
        {
            SubHeading(adult ? Words.Stats18 : Words.StatsGeneral, width);
            foreach (var r in Words.StatRows.Where(r => r.Adult == adult && (MainWindow.AdultOn || r.Label != "Leashes")))
            {
                if (!slappy.HasSetting(r.Field1)) continue;
                ImGui.SetCursorPosX(x0);
                Gui.Txt(r.Label);
                ImGui.SameLine(x0 + Col);
                Gui.TxtDim(StatText(I(r.Field1), r.Word1, r.Field2 != null ? I(r.Field2) : null, r.Word2));
            }
        }
        ImGui.Dummy(new Vector2(1, Gap));
        ImGui.SetCursorPosX(x0);
        if (Button("##reset", null, Words.ResetStats, new Vector2(ButtonWidth(null, Words.ResetStats), H))) askReset = true;
        if (askReset) { ImGui.OpenPopup("##resetstats"); askReset = false; }
        using var popup = ImRaii.Popup("##resetstats");
        if (!popup) return;
        Gui.Txt(Words.ResetStatsAsk);
        Gui.TxtDim(Words.CantUndo);
        if (Button("##resetyes", null, Words.ResetAllStats, new Vector2(ButtonWidth(null, Words.ResetAllStats), H), danger: true))
        {
            slappy.ResetStats();
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##resetno", null, Words.Cancel, new Vector2(ButtonWidth(null, Words.Cancel), H))) ImGui.CloseCurrentPopup();
    }

    private static string PartName(string part) => part switch
    {
        "now" => Words.RightNowName,
        "actions" => Words.TogetherFunLabel,
        "dps" => Words.DpsPartName,
        _ => Words.SyncPartName,
    };

    /// <summary>drag a row past its neighbours to move it</summary>
    private void OrderBody(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        // with 18+ off dps isn't listed, but it keeps its place
        var all = Configuration.Order(config.MainOrder).ToList();
        var order = MainWindow.AdultOn ? all : all.Where(p => p != "dps").ToList();
        var moved = false;
        var draw = ImGui.GetWindowDrawList();
        var rowH = H;
        for (var i = 0; i < order.Count; i++)
        {
            using var id = ImRaii.PushId(order[i]);
            ImGui.SetCursorPosX(x0);
            var p = ImGui.GetCursorScreenPos();
            ImGui.InvisibleButton("##part", new Vector2(width, rowH));
            var held = ImGui.IsItemActive();
            var hovered = ImGui.IsItemHovered();
            Gui.Tip(Words.DragToOrder);
            if (hovered || held) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            draw.AddRectFilled(p, p + new Vector2(width, rowH), Theme.U32(held ? T.WellHover : hovered ? T.Washed(T.Well, 0.06f) : T.Well), 6 * S);
            var y = p.Y + (rowH - ImGui.GetTextLineHeight()) / 2;
            using (ImRaii.PushFont(UiBuilder.IconFont))
                draw.AddText(new Vector2(p.X + Gap * 2, y), Theme.U32(T.TextDim), FontAwesomeIcon.GripLines.ToIconString());
            draw.AddText(new Vector2(p.X + Gap * 2 + H, y), Theme.U32(held ? T.Text : T.TileText), $"{i + 1}.  {PartName(order[i])}");
            // swap once the mouse is past the next row
            if (!held) continue;
            var mouse = ImGui.GetMousePos().Y;
            var to = mouse < p.Y && i > 0 ? i - 1 : mouse > p.Y + rowH + ImGui.GetStyle().ItemSpacing.Y && i < order.Count - 1 ? i + 1 : i;
            if (to == i || moved) continue;
            // one move a frame, the rows still draw from the old list
            var next = order.ToList();
            (next[i], next[to]) = (next[to], next[i]);
            if (next.Count < all.Count) next.Insert(Math.Min(all.IndexOf("dps"), next.Count), "dps");
            config.MainOrder = next;
            config.Save();
            moved = true;
        }
    }

    /// <summary>every button there is, lit when it's on the bar</summary>
    private void QuickBarBody(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        ImGui.PushTextWrapPos(x0 + width);
        TxtDim(Words.QuickBarOrder);
        ImGui.PopTextWrapPos();
        var each = H + Gap;
        var across = Math.Max(1, (int)((width + Gap) / each));
        var i = 0;
        foreach (var item in QuickBarItems.Shown)
        {
            if (i % across == 0) ImGui.SetCursorPosX(x0);
            else ImGui.SameLine(x0 + i % across * each);
            i++;
            var on = config.QuickBarButtons.Contains(item);
            var tip = Words.QuickName(item) + "\n" + (!config.QuickBar ? Words.QuickBarOffFirst : on ? Words.QuickBarRemove : Words.QuickBarAdd);
            if (Icon("##quick" + item, QuickBarOverlay.IconFor(item), tip, config.QuickBar, lit: on)) QuickBarItems.Toggle(config, item);
        }
    }

    private void MeasureQuickBar(float width) => Fit.CheckWrapped(Words.QuickBarOrder, width, 2);

    private void MeasureOrder(float width)
    {
        foreach (var part in Configuration.DefaultOrder) Fit.Check("4.  " + PartName(part), width - H - Gap * 4);
    }

    private void MeasureStats(float width)
    {
        Fit.Check(Words.StatsGeneral, width);
        Fit.Check(Words.Stats18, width);
        foreach (var r in Words.StatRows)
        {
            Fit.Check(r.Label, Col - Gap);
            Fit.Check(StatText(99999, r.Word1, r.Field2 != null ? 99999 : null, r.Word2), width - Col);
        }
        Fit.Check(Words.ResetStats, width - Pad * 2);
    }

    /// <summary>for the self test</summary>
    public void Measure(float width)
    {
        var side = ListW + ImGui.GetStyle().WindowPadding.X * 2;
        var pageW = width + CardPad - ListW - Gap * 2 - ImGui.GetStyle().ScrollbarSize;
        drawer.Column = ColumnFor(pageW);
        foreach (var p in Pages)
        {
            drawer.Column = OwnColumn(p) ? ColumnFor(pageW, p) : TabColumn(pageW);
            Fit.Check(p.Name, side - ImGui.GetStyle().WindowPadding.X * 2 - Pad);
            if (p.Group != null) Fit.Check(p.Group, side - ImGui.GetStyle().WindowPadding.X * 2);
            Fit.CheckWidth(p.Name + " (heading)", HeadingWidth(p.Name), pageW);
            drawer.Measure(p.Controls, pageW);
            foreach (var c in p.Controls.Where(c => c.Kind == CtrlKind.Button && c.DynamicText != null))
                Fit.Check(c.DynamicText!(slappy), pageW - (0) - Pad * 2);
        }
        Fit.Check(Words.AskToDress(Fit.ShortestName), pageW - (0) - Pad * 2);
        Fit.Check(Words.PickingLips, pageW - (0) - Pad * 2);
        Fit.CheckWrapped(Words.SlappyIsOff, pageW, 2);
        Fit.Check(Words.SlappyOffBar, pageW - Gap * 2 - Pad * 3 - Fit.Width(Words.TurnOn));
        Fit.Check(Words.TurnOn, Fit.Width(Words.TurnOn));
        Fit.Check(Words.SearchSettings, width - FramePadX * 2);
        Fit.Check(Words.NothingFound, width);
    }
}
