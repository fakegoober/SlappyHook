using System;
using System.Collections.Generic;
using SlappyHook.Slappy;

namespace SlappyHook.Ui;

// sync
public static partial class Words
{
    public const string SyncHeading = "SYNC";
    public const string SyncAbout = "Other Slappy players see what you do with them, and you see theirs.";
    public static string SyncStatusTip(SyncInfo s) => s.State switch
    {
        SyncState.CantConnect when s.RetrySeconds > 0 => $"Trying again in {s.RetrySeconds} seconds.",
        SyncState.CantConnect => s.Raw.Length > 0 ? s.Raw + "." : "The server isn't answering.",
        SyncState.Off => "Only you see what you do. Turn it on to pair with other Slappy players.",
        SyncState.SlappyOff => "Slappy is off. Turn it on with the power button.",
        SyncState.Connecting or SyncState.SigningIn => "Connecting to the Slappy server.",
        _ => SyncAbout,
    };
    public const string CodeChipTip = "Your code. Click to copy.\nEach of your characters has its own code, and its own pairs.";
    public const string CodeCopiedTip = "Copied. Paste it to a friend; they add it under Add a friend.";
    public const string CodeLater = "Shows once connected.";
    public const string CodeRemembered = "Your code from last time. Copying works while you connect.";
    public const string AddFriendTip = "Swap codes with a friend: each of you adds the other's code.";
    public const string FriendsCode = "Friend's code";
    public const string FriendsCodeTip = "A friend's code, like ABCDE-23456. You're paired once you both add each other's.";
    public const string AddPairButton = "Add";
    public const string SyncOffLine = "Sync is off. Only you see what you do.";
    public const string SyncIsOff = "Sync is off.";
    public const string TurnOnSync = "Turn on sync";
    public const string TurnOnSyncTip = "Connects to the Slappy server, so your pairs see your grabs, leashes and phone, and you theirs.";
    public const string SyncOnTip = "Sync is on. Click to turn it off: then only you see what you do.";
    public static string AutoPairTip(bool on, IReadOnlyList<string> found) =>
        (on ? "Auto pair is on. Click to turn it off." : "Auto pair is off. Click to turn it on.") + "\n" + PairThroughTip(found);
    public const string PairSounds = "Pair sounds";
    public const string PairSoundsAbout = "The DPS, kiss and leash sounds your pairs make. Your own are always heard.";
    public const string PairSoundsOff = "Pair sounds are off.";
    public static string PairSoundsTip(bool on) =>
        (on ? "Pair sounds are on. Click to mute all your pairs." : "Pair sounds are off. Click to hear them.") + "\n" + PairSoundsAbout;
    public static string AutoSoundsTip(bool on) =>
        on ? "Click to mute the auto pairs whose choices you haven't changed." : "These auto pairs are muted. Click to hear them.";
    public const string PairSoundsRow = "Sounds";
    public const string PairSoundsRowTip = "Only changes what you hear.";
    public const string PairHeardWord = "Heard";
    public const string PairMutedWord = "Muted";
    public const string PairMutedTip = "Muted.";
    public const string UseListSound = "Use the list's setting";
    public const string UseListSoundTip = "Right-click: use the list's setting.";
    public static string MutePair(string n) => $"Mute {n}";
    public static string UnmutePair(string n) => $"Unmute {n}";
    public static string GroupSoundsTip(bool on) => on ? "Click to mute the pairs in this list." : "This list is muted. Click to hear these pairs.";
    public const string Permissions = "Permissions";
    public const string PermissionsAbout = ConsentIntro + "\n" + PairsOwnChoices + " " + PairsOwnChoicesTip;
    public const string RequestsShort = "Requests";
    /// <summary>in the order of slappy's setting, the tooltips have the full names</summary>
    public static readonly string[] RequestWays = { "Toast", "Window" };
    public const string PermissionsTip = "Permissions: what others may do without asking, what is refused, and how requests show.";
    public const string AddCode = "Add code";
    public const string NoCodeYet = "No code yet";
    public const string PairsButtonTip = "Pairs: open Settings, Sync: all your pairs, with pause, notes and each pair's choices.";
    public const string CantEditPairs = "This Slappy can't change pairs here. Use Slappy's own window.";

    public static string AddMessage(AddResult r, string? who) => r switch
    {
        AddResult.Added => "Added",
        AddResult.Empty => "Paste a friend's code first.",
        AddResult.NotACode => "Not a code. Codes look like ABCDE-23456.",
        AddResult.OwnCode => "That's your own code.",
        AddResult.Already => $"{who ?? "That code"} is already a pair.",
        AddResult.Full => "You have the most pairs (200).",
        _ => CantEditPairs,
    };

    public static string ThroughPlugins(IReadOnlyList<string> found, int n) =>
        (found.Count == 1 ? found[0] : "Sync plugins") + $" ({n})";
    public static string ThroughTip(IReadOnlyList<string> found) =>
        $"Auto pairs: people {(found.Count == 1 ? found[0] : "your sync plugins")} pair you with become pairs here while they are near you, " +
        "if they have this on too. They leave the list when they go, unless you paused them or changed their choices.";
    public static string NoAutoPairs(IReadOnlyList<string> found) =>
        "Nobody near you.";
    public static string NoAutoPairsTip(IReadOnlyList<string> found) =>
        $"Nobody {(found.Count == 1 ? found[0] : "your sync plugins")} pairs you with is near you right now.";
    public const string NoPairsMatch = "No pairs match.";
    public const string SearchPairs = "Search pairs";

    public const string StatusNearby = "Nearby";
    public const string StatusOnline = "Online";
    public const string StatusOffline = "Offline";
    public const string StatusNotSeen = "Not seen";
    public const string StatusAway = "Away";
    public static string OwnChoicesTip(string n) => $"You changed what {n} is allowed without asking.";
    public static string NearbyTip(string n) => $"{n} is near you.";
    public static string AutoNearbyTip(string n) => $"{n} is near you and paired now.";
    public static string AwayTip(string n) => $"{n} isn't near you. Your choices for {n} are kept.";
    public static string OnlineTip(string n) => $"{n} is online somewhere else.";
    public const string AddedTip = "Paired once they add your code too.";
    public const string NotSeenTip = "Not online since you added this code. You're paired once they add your code too.";
    public const string NotWatchedTip = "Not online since SlappyHook started keeping track.";
    public static string PausedTip(string n) => $"Not paired for now. {n} sees nothing of yours and you nothing of theirs.";
    public static string LastSeen(DateTime utc)
    {
        var ago = DateTime.UtcNow - utc;
        var when = ago.TotalMinutes < 2 ? "just now"
            : ago.TotalHours < 1 ? $"{(int)ago.TotalMinutes} minutes ago"
            : ago.TotalHours < 2 ? "an hour ago"
            : ago.TotalDays < 1 ? $"{(int)ago.TotalHours} hours ago"
            : ago.TotalDays < 2 ? "yesterday"
            : $"{(int)ago.TotalDays} days ago";
        return $"Last seen {when}.";
    }
    public static string CodeLine(string code) => $"Code {code}";
    public static string NoteLine(string note) => $"Note: {note}";
    public static string AutoNameTip(string name, IReadOnlyList<string> found) =>
        $"{name}\nPaired through {(found.Count == 1 ? found[0] : "a sync plugin")} while near you.";

    public static string ChoicesTip(string n) => $"{n}'s choices: what {n} may do without asking.";
    public static string MoreTip(string n) => $"More for {n}. Right-click the row does the same.";

    public static string TargetPair(string n) => $"Target {n}";
    public static string NotNear(string n) => $"{n} isn't near you.";
    public static string PausePair(string n) => $"Pause {n}";
    public static string PauseRowTip(string n) => $"Pause {n}: not paired for now, without removing them. Neither of you sees the other's.";
    public static string ResumeRowTip(string n) => $"Resume {n}: paired again.";
    public static string ResumePair(string n) => $"Resume {n}";
    public static string PairChoicesItem(string n) => $"{n}'s choices";
    public const string EditNote = "Edit note";
    public static string CopyTheirCode(string n) => $"Copy {n}'s code";
    public const string UseDefaults = "Use defaults";
    public static string UseDefaultsTip(string n) => $"{n} gets your Consent page choices.";
    public const string AlreadyDefaults = "Already your defaults.";
    public static string AddTheirCode(string n) => $"Add {n}'s code";
    public static string AddTheirCodeTip(string n) => $"{n} stays your pair away from here too, once they add your code.";
    public static string RemovePair(string n) => $"Remove {n}";
    public static string RemoveAsk(string n) => $"Remove {n} from your pairs?";
    public const string RemoveNote = "You'd have to swap codes again.";
    public const string Remove = "Remove";

    /// <summary>the plugin they come through, and their code</summary>
    public static string SourceLine(string? plugin, IReadOnlyList<string> found, string? code)
    {
        var through = plugin ?? (found.Count == 1 ? found[0] : "Sync plugin");
        return code != null ? $"{through} - {code}" : through;
    }
    public const string Otherwise = "Otherwise";
    public const string OtherwiseTip = "Without Allow you're asked, or they're refused where your own default is Deny.";
    public const string PairDenyTip = "Refused right away, because your own default for this is Deny.";
    public const string DiffersTip = "Not your default.";
    public const string NoteLabel = "Note";
    public const string NoteHint = "A name or a reminder";
    public const string Close = "Close";
}
