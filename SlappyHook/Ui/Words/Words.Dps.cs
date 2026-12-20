using SlappyHook.Slappy;

namespace SlappyHook.Ui;

// the dps settings. labels of single settings are in DpsSections.cs
public static partial class Words
{
    public const string DpsTitle = "DPS";

    public static string RateTip(string? who, bool mine) =>
        (who != null ? $"How fast it goes now. {who} can change it too." : "How fast it goes now.") +
        (mine ? "\nRight-click: back to your setting." : "");
    public const string PerMinute = "%.0f / min";

    public const string ClimaxTogether = "Climax together";
    public static string ClimaxTogetherTip(string who) => $"You and {who} can climax on each other without a DPS. Click again to take {who} out.";
    public const string ClimaxTogetherNeedsPair = "Target someone you're paired with first.";

    public const string Speed = "Speed";
    public const string SpeedTip = "Right-click: back to 100%. Scroll: 5% steps.";
    public const string SpeedNeedsDps = "Start a DPS first.";
    public const string SpeedGposeTip = "Every DPS posed here goes at this speed.";
    public const string SpeedNeedsPose = "Pose a DPS first.";
    public static string DepthNow(float cm) => $"{cm.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} cm deep now.";
    public const string SectionReset = "Back to defaults";
    public static string SectionResetAsk(string section) => $"Put everything in {section} back to default?";
    public const string SectionResetYes = "Reset";
    public const string SectionResetDangleGpose = "Pick You in the GPose section first. This window shows your own.";
    public static string SectionResetTip(string section) => $"Puts everything in {section} back to Slappy's defaults.";
    public const string MissingFeature = "This Slappy version doesn't have this.";
    public static string ClimaxGroupClear(int n) => $"Take everyone out ({n})";
    public const string ClimaxGroupEmpty = "You haven't added anyone.";
    public const string ClimaxGroupClearWho = "Takes out everyone you added. Someone who added you stays until they take you out.";
    public const string ClimaxGroupClearTip = "Right-click: take everyone out.";
    public const string RestartAnimationsTip = "Restarts everyone's DPS animations nearby together, back in step. Only on your screen.";
    public const string RestartNeedsDps = "Nobody near you is in a DPS.";
    public const string AdjustPosition = "Adjust position";
    public const string AdjustPositionTip = "Moves and turns you a little, after lining up.";
    public const string AdjustNotReady = "Available once you're lined up or in a DPS.";
    public const string AdjustUpDown = "Up / down";
    public const string AdjustBackForward = "Back / forward";
    public const string AdjustLeftRight = "Left / right";
    public const string AdjustTurn = "Turn";

    public const string Preset = "Preset";
    public const string PresetNone = "Choose a preset";
    public const string PresetEmpty = "No presets saved yet.";
    public const string SavePreset = "Save preset";
    public const string SavePresetGpose = "In GPose, save presets in Slappy's own DPS window: it also saves who is posed with whom.";
    public const string PresetName = "Name";
    public const string PresetTaken = "A preset has this name. Saving replaces it.";
    public const string Save = "Save";
    public const string ReplaceIt = "Replace it";
    public const string Cancel = "Cancel";
    public const string Delete = "Delete";
    public static string DeletePresetTip(string name) => $"Delete the preset {name}";
    public static string DeletePresetAsk(string name) => $"Delete the preset {name}? This can't be undone.";
    public const string PresetsMissing = "This Slappy version's presets can't be reached here. Use Slappy's own DPS window.";

    public const string AutoAlign = "Auto align";
    public const string AutoAlignTip =
        "When a DPS starts, moves both characters into place (uses SimpleHeels if you have it) and starts both animations together, so they stay in step.";
    public const string OpenOnDpsStart = "Open on DPS start";
    public const string OpenOnDpsStartTip =
        "Opens this DPS window whenever a DPS starts with you in it, whether you started it or someone else did. " +
        "Off: open it yourself with the button on the DPS row, the climax heart or /slappy dps.";

    public const string SearchDps = "Search DPS settings";
    public const string NothingFound = "Nothing found.";
    public const string Section = "Section";
    public const string ShowSectionsAs = "SHOW SETTINGS AS";
    public static string ShowSectionsAsTip(string view) => $"Show settings as: {view}";
    /// <summary>by their saved number</summary>
    public static readonly string[] SectionViews = { "Dropdown", "Cards", "Sidebar" };
    /// <summary>the order in the list</summary>
    public static readonly int[] SectionOrder = { 1, 0, 2 };
    public const string InUseNow = "In use now";
    public const string Other = "Other";
    public const string Tools = "TOOLS";
    public const string InUseDotTip = "In use now.";
    public const string CloseSection = "Click to close this section.";
    public static string NewInVersion(string version) => $"New in Slappy {version}.";
    public const string NewFromSlappy = "New from Slappy";
    public const string NewFromSlappyNote =
        "Settings from a newer Slappy that this window doesn't know yet. They are named as Slappy names them in its code.";

    public const string MissingSetting = "This Slappy version doesn't have this setting.";

    // facial expressions (slappy 0.1.1610)
    public static string DroolSet(bool tongue) => tongue ? "Set the tongue spot" : "Set the lip spot";
    public static string DroolClick(bool tongue, string? who) => $"Click the {(tongue ? "tongue" : "lip")} on {who ?? "your character"}";
    public const string DroolSetTip = "Where the drool hangs from. Not set: Slappy finds it. Esc: cancel.";
    public const string DroolReset = "Back to automatic.";
    public const string DroolAutomatic = "Already automatic.";
    public const string AhegaoTongue = "Ahegao puts the tongue out.";

    // chastity cages (slappy 0.1.1610)
    public const string CagesAlwaysYours = "Cages are always yours.";
    public static string CageWorn(string name) => $"You wear {name}: shots and drips come from its hole.";
    public const string NoCageWorn = "No cage worn.";
    public const string SetUpCages = "Set up cages";
    public const string SetUpCagesTip = "Opens the cage list.";
    public const string CagesNote = "A piece you wear, set up as a chastity cage, counts as a soft penis. Shots and drips come from its hole.";
    public const string NoCages = "No cages yet.";
    public const string AddCage = "Add a cage";
    public const string RemoveCage = "Remove this cage";
    public static string RemoveCageAsk(string name) => $"Remove {name} from your cages?";
    public const string CageOnTip = "On: counted as a cage when you wear it. Presets remember which ones are on.";
    public const string CageWornNow = "worn now";
    public const string PickCageFirst = "Pick a cage first.";
    public const string CageBodyPart = "Body part";
    public const string CagePiece = "Piece";
    public const string CagePickPiece = "Pick the piece";
    public const string CageUseWorn = "Use what I'm wearing";
    public const string CageUseWornTip = "Takes the piece you have on that body part now.";
    public const string CageNoModel = "That piece has no model of its own. Pick another.";
    public const string CageInvisible = "That piece is invisible, so it can't be a cage. Pick another.";
    public const string CageHole = "Hole (from the hips)";
    public const string CageDrip = "Drip point (from the hole)";
    public const string CageNotWorn = "Not worn now. The points show where they would be.";
    public static string TurnOnFirst(string label) => $"Turn on {label} first.";
    public static string RightClickBack(string value) => $"Right-click: back to {value}.";
    public static string BackTo(string value) => $"Back to {value}.";
    public static string AtDefault(string value) => $"At its default, {value}.";

    public const string ConfigureHolesNote = "Where your pussy, ass and mouth are, set on your character.";
    public const string OpenConfigureHoles = "Open Configure holes";
    public const string OpenConfigureHolesTip = "Opens Slappy's Configure holes window.";

    // configure holes, drawn here. slider names are slappy's, in DpsHoles.cs
    public const string HolePlace = "Place";
    public static readonly string[] HolePlaces = { "Pussy", "Mouth", "Ass" };
    public const string HolePlaceTip = "On the character: a dot for the start, a small dot for the middle, a ring for the end.\nYour pairs get your spots.";
    public static string HoleSet(string? who) => who == null ? "Set it on your character" : $"Set it on {who}";
    public static string HoleClick(string? who) => who == null ? "Click it on your character" : $"Click it on {who}";
    public const string HoleSetTip = "Then click the spot on the character. Esc or a second click cancels.";
    public const string HoleReset = "Reset to default";
    public const string HoleNothingToUndo = "Nothing to undo.";
    public static string HoleUndo(string what) => $"Undo: {what}";
    public static string HoleClicked(string place) => $"{place} set by clicking";
    public static string HoleWasReset(string place) => $"{place} reset";
    public static string HolePositionsLoaded(string name) => $"{name} loaded";
    public const string SeeThrough = "See-through";
    public const string SeeThroughTip = "The character, faded while you're here. Only you see it.";
    public const string HoleToyTip = "A toy only you see. Where it goes is set in Test toy.";
    public const string HoleLalafell = "The dynamic penetration system isn't available to Lalafell.";
    public const string HoleStart = "Start (the opening)";
    public const string HoleMiddle = "Middle (as deep as it goes)";
    public static string HoleEnd(bool mouth) => mouth ? "End (from the neck)" : "End (from the spine's middle)";
    public const string HolePresetNone = "Load positions";
    public const string HolePresetEmpty = "No positions saved yet.";
    public const string SaveHolePreset = "Save positions";
    public const string HolePresetTaken = "Positions with this name are saved. Saving replaces them.";
    public static string DeleteHolePresetTip(string name) => $"Delete the positions {name}";
    public static string DeleteHolePresetAsk(string name) => $"Delete the positions {name}? This can't be undone.";
    public const string HolePresetsMissing = "This Slappy version's saved positions can't be reached here.";
    // the climax heart, ours instead of slappy's
    public const string HeartName = "Climax";
    public const string HeartClimaxTip = "In a DPS, everyone in it with you climaxes. Otherwise you do.";
    public const string HeartIdleTip = "Nothing going on to climax from. Its buttons still work.";
    public const string HeartWaitTip = "Wait for the ring to run out.";
    public const string HeartActorControl = "Actor control: the actor you control comes.";
    public const string HeartWheelTip = "Mouse wheel: DPS speed.";
    public const string HeartMoveTip = "Drag to move it.";
    public const string HeartKeysTip = "Right-click: key and command.";
    public const string HeartCumTip = "Cum\nJust you.";
    public const string HeartSquirtTip = "Squirt\nJust you.";
    public const string HeartSettingsTip = "Settings\nOpens the DPS window.";
    public const string HeartCleanTip = "Clean up\nTakes the cum off you.";
    public const string HeartPushTip = "Push out\nWhat came inside you runs out.";
    public const string HeartCleanAllTip = "Clean all\nTakes away all the cum on your screen.";
    public const string HeartMilkTip = "Shoot milk";
    public const string HeartAimTip = "Aimed cum\nThen click where it lands.";
    public const string HeartNothingYet = "Nothing to do yet.";

    public static readonly string[] HoleSamples = { "Pussy set", "Mouth picking", "Undo available", "GPose actor", "Lalafell", "No positions saved", "Old Slappy" };

    public const string ShowSectionsAsLabel = "Show settings as";

    public static string MenuHeading(DpsLetter l) => l switch
    {
        DpsLetter.P => "PUSSY", DpsLetter.A => "ASS", DpsLetter.M => "MOUTH", DpsLetter.T => "TITJOB",
        DpsLetter.L => "LEFT HAND", _ => "RIGHT HAND",
    };

    public const string ClearTargetFirst = "Clear your target first.";

    /// <summary>with no name it's the text for no target</summary>
    public static string NamePhrase(string before, string name, string after, float room, out bool cut)
    {
        cut = false;
        return string.IsNullOrWhiteSpace(name) ? TargetFirst : Fit.Phrase(before, name, after, room, out cut);
    }

    /// <summary>the same, not cut</summary>
    public static string NamePhrase(string before, string name, string after) =>
        string.IsNullOrWhiteSpace(name) ? TargetFirst : before + name + after;

    /// <summary>in the menu with nobody targeted</summary>
    public const string YourTarget = "your target";

    /// <summary>capital at the start</summary>
    public static string TargetPhrase(string before, string after)
    {
        var text = before + YourTarget + after;
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    /// <summary>a missing name, or a lower case start. for the self test</summary>
    public static bool BrokenPhrase(string text) =>
        text.Contains("  ") || text.Contains(" 's") || text.StartsWith("'s") || text.EndsWith(" to") || text.EndsWith(" by") ||
        text.EndsWith(" from") || text.EndsWith(" in") || text.Trim().Length == 0 || char.IsLower(text.TrimStart()[0]);

    /// <summary>split around the name</summary>
    public static (string Before, string After) DpsAssPhrase(DpsLetter l, bool receive) => l == DpsLetter.M
        ? receive ? ("Get your Ass licked by ", "") : ("Lick ", "'s Ass")
        : receive ? ("Get your Ass fingered by ", "") : ("Finger ", "'s Ass");
}
