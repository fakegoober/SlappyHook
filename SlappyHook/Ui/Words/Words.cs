using SlappyHook.Slappy;

namespace SlappyHook.Ui;

/// <summary>everything the windows say. sentences with a name are split around it, so only the name can be cut</summary>
public static partial class Words
{
    public const string WindowTitle = "Slappy & Grabby";
    public const string TabSlappy = "Slappy";
    public const string TabSettings = "Settings";

    public const string NotLoaded = "Slappy & Grabby isn't loaded. Install it or turn it on in the plugin installer.";
    public const string SlappyOff = "Slappy is off.";
    public const string TurnOn = "Turn on";

    public const string RightNow = "RIGHT NOW";
    public const string StopAll = "Stop All";
    public const string StopAllTip =
        "Everyone lets go and everything stops: hands, kisses, carrying, DPS, the phone, props, your status, dangle and fights. " +
        "A leash on someone comes back to your hand; you slip off any leash you're on. " +
        "The let go key and /slappy stop leave the phone, your status, dangle and fights alone.";
    public const string NothingGoingOn = "Nothing going on.";
    public const string NothingHint = "Target someone, then pick something below.";

    public const string Together = "TOGETHER";
    public const string Fun = "FUN";

    public static string Label(SlappyAction a) => a switch
    {
        SlappyAction.HoldHands => "Hold hands",
        SlappyAction.Carry => "Carry",
        SlappyAction.Kiss => "Kiss",
        SlappyAction.Hug => "Hug",
        SlappyAction.Leash => "Leash",
        SlappyAction.Fight => "Fight",
        SlappyAction.Phone => "Phone",
        SlappyAction.Dangle => "Dangle",
        SlappyAction.Face => "Face",
        SlappyAction.Signs => "Signs",
        SlappyAction.Props => "Props",
        SlappyAction.Status => NameStatusTitle,
        _ => "Balloon",
    };

    public const string TargetFirst = "Target someone first.";

    /// <summary>who is null with nobody targeted</summary>
    public static string FightPlayersOnly => SlappyClonesFight ? "Target a pair or your clone to fight." : "Only a player can join a fight: target one of your pairs.";

    public static string ActionTip(SlappyAction a, string? who, bool lit) => a switch
    {
        SlappyAction.HoldHands => who != null
            ? $"Take {who}'s hand. Click again to let go."
            : "Let go of everyone's hand.",
        SlappyAction.Carry => who != null
            ? $"Pick {who} up. Click again to put {who} down."
            : lit ? "Shows who you carry." : "Gets you down if someone carries you.",
        SlappyAction.Kiss => lit ? "Stop the kiss." : $"One short kiss on {who}'s lips.",
        SlappyAction.Hug => who != null ? $"Hug {who}. Click again to let go." : "Let go.",
        SlappyAction.Leash => "Equip a leash, then Ctrl+click someone close to clip it on.",
        SlappyAction.Fight => who != null
            ? SlappyClonesFight ? $"Fight {who}. A pair gets an invite first." : $"Invite {who} to a fight. Only your pairs can join."
            : TargetFirst,
        SlappyAction.Phone => "Take out your phone for selfies. Not finished in Slappy yet.",
        SlappyAction.Dangle => "Choose which of your limbs dangle.",
        SlappyAction.Face => "Pick a face to wear outside a DPS.",
        SlappyAction.Signs => "Raise a hand and make a sign.",
        SlappyAction.Props => SlappyMoreProps ? "Hold a drink, a snack, a smoke or a bag, and use it." : "Hold a drink, a coffee or a smoke, and use it.",
        SlappyAction.Status => "Show a status over your name: AFK, Chilling and more.",
        _ => who != null
            ? $"Float {who} above your hand on a string. Click again to bring them down."
            : "Opens the balloon window.",
    };

    public static (string Before, string After) Row(NowRow r) => r.Asking ? ("Asking ", "") : r.Kind switch
    {
        NowKind.Hold => r.BothHands ? ("Holding both of ", "'s hands") : ("Holding ", "'s hand"),
        NowKind.HeldBy => ("", " is holding your hand"),
        NowKind.Grab => ($"{HandName(r.Side)} on ", $"'s {r.Part}"),
        NowKind.Kiss => ("Kissing ", ""),
        NowKind.KissMode => ("Kiss mode on", ""),
        NowKind.Hug => ("Hugging ", ""),
        NowKind.Carry => ("Carrying ", ""),
        NowKind.CarriedBy => ("Carried by ", ""),
        NowKind.Leash => ("", " on your leash"),
        NowKind.LeashInHand => ("Leash in your hand", ""),
        NowKind.OnLeash => ("On ", "'s leash"),
        NowKind.Balloon => ("", " is your balloon"),
        NowKind.Floating => ("Floating above ", ""),
        NowKind.Fight => ("In a fight", ""),
        NowKind.Phone => ("Phone out", ""),
        NowKind.Dangle => ("Dangle on", ""),
        NowKind.Grouped => ("Grouped with ", ""),
        NowKind.TestToy => ($"Test toy in your {r.Part}", ""),
        NowKind.GrabTits => r.Who == null ? ("Grabbing your own tits", "") : ("Grabbing ", "'s tits"),
        NowKind.RemoteToy => r.Part == "copy" ? ("Buzzing your test copy's toys", "") : r.Who == null ? ("Buzzing your own toys", "") : ("Buzzing ", "'s toys"),
        NowKind.RemoteToyOnMe => ("", " has your remote"),
        NowKind.TailDrag => ("Dragging ", " by the tail"),
        NowKind.Props or NowKind.HeldToy => ("Holding ", ""),
        NowKind.NameStatus => ("Status: ", ""),
        NowKind.Anim or NowKind.AnimAsk => ("", ""),
        _ => r.Dps is { } d ? DpsRow(d) : ("", ""),
    };

    private static string HandName(int side) => side == 1 ? "Right hand" : "Left hand";

    private static string Place(NowRow r) => $"{HandName(r.Side)}, place {r.Slot + 1}.";

    /// <summary>null if it has none</summary>
    public static string? RowTip(NowRow r) => r.Asking ? AskingRow(r.Kind, r.Who?.First ?? "They") : r.Kind switch
    {
        NowKind.Hold => r.BothHands ? "Both your hands." : $"Your {HandName(r.Side).ToLowerInvariant()}.",
        NowKind.Grab => $"Your {HandName(r.Side).ToLowerInvariant()}.",
        NowKind.AnimAsk => AnimAskTip,
        NowKind.KissMode => "Hold your kiss key and click where to kiss.",
        NowKind.Leash => r.Slot >= 0 ? Place(r) : null,
        NowKind.Balloon => r.Slot >= 0 ? Place(r) : null,
        NowKind.LeashInHand => "Not clipped on anyone.",
        NowKind.OnLeash => $"{r.Who?.FullName} leads you around.",
        NowKind.Floating => $"You're {r.Who?.First}'s balloon.",
        NowKind.Dangle => $"Dangling: {r.Part}.",
        NowKind.Grouped => "You can climax on each other without a DPS. It ends when you change zones.",
        NowKind.RemoteToyOnMe => $"{r.Who?.First}'s toy remote buzzes your toys.",
        NowKind.Dps when r.Dps is { OnYourself: false } d => d.Letter is DpsLetter.L or DpsLetter.R
            ? (d.Giving ? $"Your {HandName(r.Side).ToLowerInvariant()}." : $"{r.Who?.First}'s {HandName(r.Side).ToLowerInvariant()}.")
            : null,
        _ => null,
    };

    public static string EndTip(NowRow r)
    {
        var n = r.Who?.First ?? "them";
        if (r.Asking) return StopAskingWho(n);
        return r.Kind switch
        {
            NowKind.Hold => r.BothHands ? $"Let go of {n}'s hands" : $"Let go of {n}'s hand",
            NowKind.HeldBy => $"Let go of {n}'s hand",
            NowKind.Grab => $"Let go of {n}'s {r.Part}",
            NowKind.Kiss => $"Stop kissing {n}",
            NowKind.KissMode => "Turn off kiss mode",
            NowKind.Hug => $"Let go of {n}",
            NowKind.Carry => $"Put {n} down",
            NowKind.CarriedBy => $"Get down. {n} can't pick you up again for 20 seconds.",
            NowKind.Leash => $"Put {n}'s leash away",
            NowKind.LeashInHand => "Unequip the leash",
            NowKind.OnLeash => $"Slip off {n}'s leash",
            NowKind.Balloon => $"Bring {n} back down",
            NowKind.Floating => $"Get off {n}'s string",
            NowKind.Fight => "Leave the fight",
            NowKind.Phone => "Put the phone away",
            NowKind.Dangle => "Stop dangling",
            NowKind.Grouped => $"Take {n} out of your group",
            NowKind.TestToy => "Put the test toy away",
            NowKind.GrabTits => "Let go",
            NowKind.RemoteToy => r.Part == "copy" ? "Stop buzzing your test copy's toys" : r.Who == null ? "Stop buzzing your own toys" : $"Stop buzzing {n}'s toys",
            NowKind.RemoteToyOnMe => $"Take your remote back from {n}",
            NowKind.TailDrag => $"Let go of {n}'s tail",
            NowKind.Props => "Put your props away",
            NowKind.HeldToy => "Put the toys away",
            NowKind.NameStatus => "Take your status off",
            NowKind.Anim => "Stop the animation",
            NowKind.AnimAsk => "Say no",
            _ => r.Dps is { } d ? DpsStop(d, n) : "Stop",
        };
    }

    public const string CogCarry = "Open the carry window";
    public const string CogHold = "Open the hold hands window";
    public const string CogLeash = "Open the leash window";
    public const string CogRemote = "Open the toy remote";

    private static string Hole(DpsLetter l) => l == DpsLetter.A ? "Ass" : "Pussy";

    public static (string Before, string After) DpsRow(DpsRun d)
    {
        if (d.OnYourself) return ($"{(d.Letter == DpsLetter.R ? "Right" : "Left")} hand on yourself", "");
        switch (d.Letter)
        {
            case DpsLetter.P:
            case DpsLetter.A:
                return d.Giving ? ("Your Penis in ", $"'s {Hole(d.Letter)}") : ("", $"'s Penis in your {Hole(d.Letter)}");
            case DpsLetter.M:
                if (d.Ass) return d.Giving ? ("Licking ", "'s Ass") : ("Getting your Ass licked by ", "");
                if (d.Licks) return d.Giving ? ("Licking ", "'s Pussy") : ("Getting licked by ", "");
                return d.Giving ? ("Giving ", " a Blowjob") : ("Getting a Blowjob from ", "");
            case DpsLetter.T:
                return d.Giving ? ("Giving ", " a Titjob") : ("Getting a Titjob from ", "");
            default:
                if (d.Ass) return d.Giving ? ("Fingering ", "'s Ass") : ("Getting your Ass fingered by ", "");
                if (d.Fingers) return d.Giving ? ("Fingering ", "") : ("Getting fingered by ", "");
                if (d.Pat) return d.Giving ? ("Tapping ", "'s Penis") : ("Getting your Penis tapped by ", "");
                return d.Giving ? ("Giving ", " a Handjob") : ("Getting a Handjob from ", "");
        }
    }

    public static string DpsStop(DpsRun d, string n)
    {
        var (before, after) = DpsStopParts(d);
        return before + n + after;
    }

    /// <summary>split so only the name can be cut</summary>
    public static (string Before, string After) DpsStopParts(DpsRun d)
    {
        if (d.OnYourself) return (d.Pat ? "Stop tapping yourself" : "Stop touching yourself", "");
        if (d.Letter is DpsLetter.P or DpsLetter.A)
            return d.Giving ? ($"Stop giving Penis in {Hole(d.Letter)} to ", "") : ($"Stop receiving Penis in {Hole(d.Letter)} from ", "");
        var (before, after) = DpsRow(d);
        if (before.Length > 0) return ("Stop " + char.ToLowerInvariant(before[0]) + before[1..], after);
        return ("Stop ", after);   // doesn't happen now
    }

    /// <summary>split around the name</summary>
    public static (string Before, string After) DpsPhrase(DpsLetter l, bool receive, BodyRead body)
    {
        switch (l)
        {
            case DpsLetter.P:
            case DpsLetter.A:
                return receive ? ("", $"'s Penis in your {Hole(l)}") : ("Your Penis in ", $"'s {Hole(l)}");
            case DpsLetter.T:
                return receive ? ("Receive a Titjob from ", "") : ("Give ", " a Titjob");
            case DpsLetter.M:
                if (!body.Read) return receive ? ("Receive Mouth from ", "") : ("Give Mouth to ", "");
                if (body.Licks) return receive ? ("Get licked by ", "") : ("Lick ", "'s Pussy");
                return receive ? ("Receive a Blowjob from ", "") : ("Give ", " a Blowjob");
            default:
                var hand = l == DpsLetter.R ? "Right hand" : "Left hand";
                if (!body.Read) return receive ? ($"Receive {hand} from ", "") : ($"Give {hand} to ", "");
                if (body.Fingered) return receive ? ("Get fingered by ", "") : ("Finger ", "");
                return receive ? ("Receive a Handjob from ", "") : ("Give ", " a Handjob");
        }
    }

    /// <summary>with nobody targeted</summary>
    public static string DpsSelf(DpsLetter l, BodyRead self) =>
        !self.Read ? $"Your {(l == DpsLetter.R ? "right" : "left")} hand on yourself"
        : self.Penis == true ? "Jerk yourself" : "Finger yourself";

    // your hand taps a penis instead of stroking it (slappy's Tapping, HandDps.cs:643)
    public const string TapSelf = "Tap yourself";
    public static (string Before, string After) TapPhrase => ("Tap ", "'s Penis");
    public const string TapTip = "Your hand taps it instead of stroking. Set how in DPS settings, Hands.";
    public const string TapRateTip = "How fast you tap. Only you can change this one.";
    public static string TheyTapRate(string who) => $"{who} sets how fast they tap.";

    public const string Penis = "Penis";
    public static string LetterName(DpsLetter l) => l switch
    {
        DpsLetter.P => "Pussy", DpsLetter.A => "Ass", DpsLetter.M => "Mouth", DpsLetter.T => "Titjob",
        DpsLetter.L => "Left hand", _ => "Right hand",
    };

    public const string Give = "Give";
    public const string Receive = "Receive";
    public const string ShowHeart = "Show the climax heart";
    public const string HideHeart = "Hide the climax heart";
    public const string Lalafell = "DPS isn't available for Lalafell characters.";
    public const string AdultNoCharacter = "18+ needs your character in the world.";
    public const string YouNoPenis = "You have no penis showing.";
    public static string NoPenis(string n) => $"{n} has no penis showing.";
    /// <summary>slappy refuses these</summary>
    public const string YouNoShaft = "Your body has no shaft bones.";
    public static string NoShaft(string n) => $"{n}'s body has no shaft bones.";

    /// <summary>whose parts the buttons stand for</summary>
    public static string WhoseTip(bool receive, string? who) => receive
        ? $"The buttons use {(who == null ? "your target's" : who + "'s")} parts. Click to use yours."
        : $"The buttons use your parts. Click to use {(who == null ? "your target's" : who + "'s")}.";

    public static string SyncWord(SyncState s) => s switch
    {
        SyncState.Connected => "Connected",
        SyncState.Connecting => "Connecting",
        SyncState.SigningIn => "Signing in",
        SyncState.CantConnect => "Can't connect",
        SyncState.SlappyOff => SlappyOff.TrimEnd('.'),
        _ => "Sync off",
    };

    public const string DiscordTip = "Slappy's Discord";
    public const string KoFiTip = "Support Slappy on Ko-fi";
    public const string PowerTip = "Turn Slappy off. Everyone lets go first.";
    public const string TurnSlappyOn = "Turn Slappy on.";

    public const string ReplaceWindows = "Replace Slappy's windows";
    public const string ReplaceWindowsTip =
        "/slappy and Slappy's buttons in the plugin list open this window instead of Slappy's own.";
    public const string ThemeLabel = "Theme";
    public const string ThemeTip = "Default is Slappy's own look. Dalamud uses your Dalamud theme's colours.";
    /// <summary>in the order of <see cref="ThemeChoice"/></summary>
    public static readonly string[] Themes = { "Default", "Dalamud", "Catppuccin Mocha" };
    public const string OpenOwnWindow = "Open Slappy's own window";
    public const string OpenOwnWindowTip = "Opens Slappy's own main window once. While it is open, it isn't replaced.";
    public const string OpenSlappySettings = "Open Slappy's settings";
    public const string OpenSlappySettingsTip = "Opens Slappy's own settings window: consent, keys, sound and the rest.";

    public const string DebugModeLabel = "Debug mode";
    public const string DebugModeTip = "Hold Ctrl+Alt and click a tile to open its window with sample data. Nothing is sent.";
    public const string DebugClickTip = "Ctrl+Alt+click: open its window with sample data.";
    public const string DebugSample = "Debug: sample data";
    public const string DebugSampleTip = "Made-up states. Nothing you do here is sent. Close the window to go back.";
    public const string DebugPickTip = "Pick a sample state.";
    public const string DebugOnChat = "SlappyHook debug mode is on. Hold Ctrl+Alt and click a tile.";
    public const string DebugOffChat = "SlappyHook debug mode is off.";
    /// <summary>the rest is in <see cref="Samples"/></summary>
    public static readonly string[] DebugGposeStates = { "Normal", "GPose" };
}
