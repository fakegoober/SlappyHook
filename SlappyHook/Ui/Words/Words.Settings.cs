using System.Linq;
using System.Collections.Generic;

namespace SlappyHook.Ui;

// the settings tab
public static partial class Words
{
    public const string SearchSettings = "Search settings";
    public const string SlappyIsOff = "Slappy is off. Turn it on in General.";
    public const string SlappyOffBar = "Slappy is off.";
    public const string GroupConnection = "PEOPLE";
    public const string GroupGameplay = "ACTIONS";
    public const string GroupPlugin = "PLUGIN";
    public const string GroupAdult = "18+";
    public const string PageDps = "DPS";
    public const string PageHelp = "Help";
    public const string GroupSlappy = "Slappy";
    public const string GrabWithHands = "Grab with hands";
    public const string ShowHandPreview = "Hand preview for grabs";
    public const string ShowHandPreviewTip = "Shows where your hand would land while you aim a grab or slap. Costs some performance.";
    public const string ShowPosePreview = "Hand preview for posing";
    public const string ShowPosePreviewTip = "Lights up a sign or toy hand under your mouse, so you can drag it. Off: a circle instead.";
    public const string GrabObjects = "Grab walls and tables";
    public const string GrabObjectsTip = "Your hands also hold on to things around you. Crouch key and mouse wheel there: bend over it. Hover your feet or knees to pose your legs.";
    public const string GroupBodyFit = "Body fit";
    public const string MeasuredSpots = "Fit to each body";
    public const string MeasuredSpotsTip = "Clamps, toys, cum and DPS follow the shape of the body someone wears, mods included. DPS spots you moved yourself stay where you put them.";
    public const string GroupPreview = "Preview";
    public const string PreviewColour = "Preview colour";
    public const string PreviewFarColour = "Out of reach colour";
    public const string PreviewFarColourTip = "The preview pulses in this colour.";
    public const string PreviewGpu = "Draw preview on GPU";
    public const string PreviewGpuTip = "Draws the hand in the game world instead of as an overlay. Experimental, it may not show properly until you grab or slap once.";
    public const string GroupGrab = "Grab";
    public const string GroupWalking = "Walking";
    public const string GroupWhileUndressing = "While undressing";
    public const string GroupClothes = "Clothes";
    public const string GroupComesOffWith = "Comes off with";
    public const string GroupDressAgain = "Getting dressed";
    public const string LayerNaked = "Naked";
    public const string LayerUnderwear = "Underwear";
    public const string ClothesLayerTip = "Naked: what each piece becomes when it comes off.\nUnderwear: what it becomes first, while Underwear first is on.";
    public const string ClothesNakedNote = "What each piece becomes when it comes off, through Glamourer. Right-click a dye to clear it.";
    public const string ClothesUnderwearNote = "What each piece becomes first, as underwear. Taken off again, it goes to the naked layer.";
    public const string UnderwearLayerOff = "Turn on Underwear first above to use this layer.";
    public const string Nothing = "Nothing";
    public const string RightClickNothing = "Right-click to set it to Nothing.";
    public const string NoDye = "No dye";
    public const string SearchClothes = "Search clothes";
    public const string SearchDyes = "Search dyes";
    public const string MoreClothes = "Type a name to find more.";
    public const string ClothesNotRead = "The game's clothes can't be read yet. Try again in a moment.";
    public const string StaysOn = "Stays on";
    public static string OffWith(string piece) => $"Off with {piece}";
    public const string ComesOffWithTip = "Which piece coming off changes this slot.";
    public static readonly (int Slot, string Name)[] ClothesSlots =
    {
        (3, "Head"), (4, "Body"), (5, "Hands"), (7, "Legs"), (8, "Feet"), (9, "Ears"), (10, "Neck"), (11, "Wrists"), (12, "Right ring"),
        (14, "Left ring"), (100, "Facewear"),
    };
    public static readonly (int Slot, string Name)[] ClothesPieces = { (3, "Head"), (4, "Body"), (5, "Hands"), (7, "Legs"), (8, "Feet") };
    public const string GroupVolumeRange = "Volume and range";
    public const string GroupYourBody = "Your body";
    public const string GroupDpsButtons = "DPS buttons";
    public const string GroupTutorials = "Tutorials";
    public const string GroupSlappysOwn = "Slappy's own windows";
    public const string GroupTesters = "For testers";
    public const string HavePenisTip = "Counts you as having a penis, even if Slappy can't find one on your body. Turns off I have a pussy.";
    public const string HavePussyTip = "Counts you as having a pussy and no penis, whatever Slappy finds on your body. Turns off I have a penis.";
    public const string CtrlClickTypes = "Ctrl+click to type a number.";
    public const string ResetPosition = "Reset position";
    public static string StyleOf(string part) => $"How {part.ToLowerInvariant()} jiggle.";

    public const string SlappyOn = "Slappy on";
    public const string SlappyOnTip = "Grabbing, slapping, hand holding and your pairs' hands on you. Off: everything lets go and sync disconnects. Never in combat or PvP.";
    public const string AlsoWorksIn = "Also works in";
    public const string Gpose = "GPose";
    public const string GposeTip = "Grabbing and slapping in GPose too.";
    public const string Duties = "Duties";
    public const string DutiesTip = "Grabbing and slapping in duties too, never in combat. Being led by the hand or on a leash never works in a duty.";
    public const string TurnSlappyOnFirst = "Turn on Slappy on first.";
    public const string DpsOn = "18+ features";
    public const string DpsOnTip = "DPS (Slappy's dynamic penetration system), leashes, undressing and toys. Off: all of them are hidden, and you don't see your pairs' DPS.";
    public const string TurnDpsOnFirst = "Turn on 18+ features in General first.";
    public const string FirstPerson = "First person";
    public const string HideHead = "Hide your head";
    public const string HideHeadTip = "In first person your own head is shrunk and moved down into your neck, so you don't see the inside of it. Only on your screen.";
    public const string HeadDown = "Head lower by";
    public const string HeadSize = "Head size";
    public const string ChatAndInfoBar = "Chat and info bar";
    public const string ChatMessages = "Slappy chat messages";
    public const string ChatMessagesTip = "The lines Slappy puts in chat: what a command did, who is asking. The list of commands always shows.";
    public const string InfoBar = "Show in server info bar";

    public const string SyncWithPlayers = "Sync with other players";
    public const string SyncWithPlayersTip = "Sync with other Slappy players: they see what you do with them, and you see theirs.\nOff: only you see it.";
    public static string PairThrough(IReadOnlyList<string> found) =>
        found.Count == 1 ? $"{found[0]} support" : "Sync plugin support";
    public static string PairThroughTip(IReadOnlyList<string> found) =>
        (found.Count == 1 ? $"People you are paired with in {found[0]}" : "People your sync plugins pair you with") +
        " become your Slappy pairs while they are near you, if they have this on too. Hand holding and leashes still ask first.";
    public const string NoSyncPlugin = "No sync plugin found yet. It shows here once one answers.";
    public const string Status = "Status";
    public const string YourCode = "Your code";
    public const string Copied = "Copied";
    public const string PairsAbout = "A pair is someone you swapped codes with: you see each other's grabs, leashes and phone.";
    public static string AddedByCode(int n) => $"Friends ({n})";
    public const string NoPairsYetTip = "Swap codes with a friend: each of you adds the other's code above.";
    public const string Paused = "Paused";
    public const string NoPairsYet = "No pairs yet.";

    public const string ConsentIntro = "What happens when someone starts something with you.";
    public const string Allow = "Allow";
    public const string Ask = "Ask";
    public const string Deny = "Deny";
    public const string AllowTip = "They can do it without asking you.";
    public const string AskTip = "You're asked each time: Allow once, Always allow or Deny.";
    public const string DenyTip = "Refused right away. You aren't asked.";
    public const string PairsOwnChoices = "Your pairs keep their own choices.";
    public const string PairsOwnChoicesTip = "Each pair's own choices are under that pair in Sync. A new pair starts with these.";
    public const string TouchNoAsk = "There is no prompt for this: on or off.";
    public static readonly (string Label, string Kind, string Tip)[] ConsentRows =
    {
        ("Hands", "Hands", "Holding hands and walking hand in hand. Both of you need Allow to skip the prompt."),
        ("Leash", "Leash", "Putting you on their leash."),
        ("Carry", "Carry", "Picking you up and carrying you. Also used for balloons. Also being dragged by the tail."),
        ("Kiss", "Kiss", "Kissing you."),
        ("Undress", "Undress", "With a hand on you, their undress key takes that piece off. /slappy redress puts it back."),
        ("DPS", "Dps", "Starting a DPS with you. Also a pair's toy remote on your toys."),
        ("Touch", "Touch", "Their grabs and slaps on you. There is no prompt for this: on or off."),
        (EmotesRow, EmotesKind, EmotesTip),
        (AnimRow, AnimKind, AnimTip),
    };

    public const string WhenKeysWork = "When keys work";
    public const string Jobs = "Jobs";
    public const string AllJobs = "All jobs";
    public const string JobsTip = "The keys work only on the jobs ticked here. None ticked: on every job.";
    public static string JobsShown(int n) => n == 1 ? "1 job" : $"{n} jobs";
    public const string HudLayouts = "HUD layouts";
    public const string HudLayoutsTip = "The keys work only in the HUD layouts ticked here.";
    public const string LastHud = "At least one layout stays ticked.";
    public const string WithWeapon = "Also with weapon drawn";
    public const string WithWeaponTip = "Off: no key of Slappy's works while your weapon is out.";
    public const string OverrideGameKeybinds = "Override game keybinds";
    public const string OverrideGameKeybindsTip = "Slappy's keys no longer do what the game has them bound to.\nExample: Hand lock on L locks your hands, and Linkshells doesn't open.\nOnly where Slappy's keys work, never while typing. Mouse buttons, Ctrl, Alt and Shift are never changed.";
    public const string NotSet = "Not set";

    public const string KeysPart = "Keys";
    public const string KeysPartTip = "This action's keys, and its command for macros and the hotbar.";
    public const string CommandWord = "Command";
    public const string CopyTip = "Copy the command.";
    public const string CopiedWord = "Copied.";
    public const string KeyWord = "Key";
    public const string KeyOnLips = "On the lips";
    public const string KeyAnywhere = "Anywhere";
    public const string SelfieAim = "Aim";
    public const string HugAbout = "Your arms round your target. Click again, or press the key, to let go.";
    public static string FightAbout => SlappyClonesFight ? "Starts a fight with your target. A pair gets an invite first." : "Invites your target to a fight. Only your pairs can join.";
    public static string CopyCommand(string command) => "Copy " + command;
    public const string CopyCommandTip = "Copies the command, for a macro or the hotbar.";
    public const string NoKeyMacro = "No key for this. Use the command in a macro.";
    public const string PressKeysTip = "Any key, a modifier alone or any mouse button. A click anywhere counts as the key. Esc: cancel.";
    public const string ClickToChange = "Click to change.";
    public const string AlreadySlappyKey = "Already Slappy's key.";
    public const string ToggleNowOn = "Now: press once to start, again to stop.";
    public const string ToggleNowOff = "Now: on only while held.";
    public const string Clear = "Clear";
    public const string Reset = "Reset";
    public const string ResetKeyTip = "Back to Slappy's key.";
    public const string ClearKeyTip = "No key for this.";
    public const string ToggleWord = "Toggle";
    public const string NoteShown = "Now: the note shows.";
    public const string NoteHidden = "Now: no note.";
    public static string FixedPartTip(string part) => $"\"{part}\" goes with this key and can't be changed.";
    public const string AlwaysSetTip = "You can change this key, but not remove it: Slappy always needs one.";
    /// <summary>the fixed part of a key, before or after it</summary>
    public static (string? Before, string? After) KeyFixed(int which, string leftHand) => which switch
    {
        7 => ("Grab", null),
        13 or 16 => ("Target", null),
        9 => (null, "Mouse wheel"),
        8 => (null, leftHand),
        _ => (null, null),
    };
    public const string ToggleTip = "Lit: press the key once to start, again to stop. Not lit: on only while you hold the key.";
    public const string StatusNote = "Status note";
    public const string StatusNoteTip = "Shows while it is on. Click to turn the note on or off and choose where it shows.";
    public static string NoteOf(string key) => key + " note";
    public const string NoteEnabled = "Enabled";
    public const string NoteDisabled = "Disabled";
    public const string NoteToast = "Toast";
    public const string NoteInfoBar = "Info bar";
    /// <summary>in the order of slappy's bits</summary>
    public static readonly (string Name, string Tip)[] NoteWays =
    {
        ("On screen", "A note on the screen while it is on. Move notes puts it where you want it."),
        (NoteToast, "A Dalamud toast when it turns on and off.\nWith only this lit, it stays until the mode is off."),
        (NoteInfoBar, "A letter in the server info bar, grey while off. Click it to turn the mode on or off."),
    };
    public const string BothNotes = "Set for both notes.";
    public const string LastNoteWay = "At least one stays lit. Disabled hides the note.";
    public const string NoteEnableFirst = "Enable the note first.";
    public const string NoteOnScreenFirst = "Only for a note on the screen.";

    public static bool SlappyHasStatusNotes { get => hasStatusNotes; set { if (hasStatusNotes != value) keysNow = null; hasStatusNotes = value; } }
    private static bool hasStatusNotes;
    /// <summary>the other hand's button moves the elbow of a holding hand (0.1.1885)</summary>
    public static bool SlappyDragsElbow { get => dragsElbow; set { if (dragsElbow != value) keysNow = null; dragsElbow = value; } }
    private static bool dragsElbow;
    public static bool SlappyClonesFight { get; set; }
    /// <summary>also snacks, games and bags (0.1.1933)</summary>
    public static bool SlappyMoreProps { get; set; }

    public static string Renamed(string text) => SlappyHasStatusNotes ? text.Replace(OldMirrorName, MirrorGrabName) : text;
    private const string OldMirrorName = "Up / down mirror";
    public const string MirrorGrabName = "Mirror hands";

    public const string MoveNotes = "Move notes";
    public const string MoveNotesDone = "Done";
    public const string MoveNotesTip = "Drag the on-screen notes where you want them, both together. Also /slappy move.";
    public const string ResetNotes = "Reset position";
    public const string LockNotes = "Lock position";
    public const string LockNotesTip = "Keep the on-screen notes where they are. Off: drag them any time they show.";
    public const string ResetNotesTip = "Both notes back to the top middle of the screen.";

    /// <summary>keys that are 18+, not shown with 18+ off</summary>
    public static bool AdultKey(int which) => which is 7 or 14 or 17 or (>= 19 and <= 22) or 24;

    public static bool AdultConsent(string kind) => kind is "Leash" or "Dps" or "Undress";

    public static (string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip)[] Keys =>
        keysNow ??= KeysAsWritten.Select(k => k with
        {
            Label = Renamed(k.Label),
            Tip = k.Which == 4 && SlappyHasStatusNotes ? MirrorGrabTip : k.Which == 1 && SlappyDragsElbow ? k.Tip + ElbowTip : k.Tip,
        }).ToArray();
    private static (string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip)[]? keysNow;
    private const string ElbowTip = "\nWhile it holds: drag with the other hand's button to move your elbow.";
    private const string MirrorGrabTip = "Press: group grabs move one side up, the other down. Press again: both sides move the same way.";

    private static readonly (string Group, int Which, string Label, string Field, bool Clearable, string? Toggle, string? Note, string Tip)[] KeysAsWritten =
    {
        ("Hands", 1, "Grab / slap", "Key", false, null, null, "Hold it and click a body: a quick click slaps, holding grabs and pulls."),
        ("Hands", 2, "Group grab", "GroupKey", false, null, null, "Hold it instead of the grab key: both sides at once."),
        ("Hands", 10, "Left hand", "LeftHandKey", false, null, null, "With the grab key held: your left hand."),
        ("Hands", 11, "Right hand", "RightHandKey", false, null, null, "With the grab key held: your right hand."),
        ("Hands", 12, "Slide", "SlideKey", false, null, null, "Held: the hand or your mouth on a body follows the mouse over the skin."),
        ("Hands", 3, "Hand lock", "HandLockKey", true, null, "HideLockNote", "Your hands keep holding after you let go of the mouse. Press again: the grabs let go."),
        ("Hands", 4, "Up / down mirror", "UpDownMirrorKey", true, null, "HideMirrorNote", "Group grabs move one side up and the other down."),
        ("Hands", 6, "Let go of everything", "LetGoKey", true, null, null, "Your hands, your leashes and walking with anyone let go, and you slip off a leash. Also /slappy stop."),
        ("Body", 8, "Kiss", "KissKey", true, "KissToggle", null, "Hold it and hold the left mouse button on someone's skin: your lips go there."),
        ("Body", 15, "Kiss your target", "LipKissKey", true, "LipKissToggle", null, "Kisses your target on the lips, no click. Nobody targeted: whoever is nearest."),
        ("Body", 16, "Hug", "HugKey", true, null, null, "Your arms round your target. Press again to let go."),
        ("Body", 9, "Crouch", "CrouchKey", true, null, null, "Hold it and turn the mouse wheel to go down a notch at a time, and back up."),
        ("Body", 7, "Undress", "UndressKey", true, null, null, "With a hand on someone, what they wear there comes off. A pair is asked first."),
        ("Together", 5, "Hold hands", "HoldHandsKey", true, null, null, "Takes your target's hand, or lets go of it."),
        ("Together", 13, "Carry", "CarryKey", true, null, null, "Picks your target up, or puts them down."),
        ("Together", 23, "Drag by the tail", "TailDragKey", true, null, null, "Takes your target's tail and drags them behind you as you walk. A pair is asked first. Again: let go."),
        ("Together", 14, "Leash", "LeashKey", true, null, null, "Opens the leash window."),
        ("DPS", 19, "Climax", "ClimaxKey", true, null, null, "In a DPS, everyone in it with you climaxes. Otherwise you do."),
        ("DPS", 20, "Cum", "CumKey", true, null, null, "Just you."),
        ("DPS", 21, "Aimed cum", "CumAimKey", true, null, null, "Then click where it lands."),
        ("DPS", 22, "Milk", "MilkKey", true, null, null, "Hold it with a hand on a breast, yours or someone's: it is squeezed and milked."),
        ("DPS", 24, "Toy motion", "ToyMotionKey", true, null, null, "The toy in your hand goes in and out of the nearest spot."),
        ("Other", 18, "Aim the selfie", "PhoneAimKey", true, null, null, "Hold it and turn the camera: the phone stays and only its view turns. A tap: back on your face."),
        ("Other", 17, "Stop all toys", "ToysStopKey", true, null, null, "Every toy stops and toys turn off. Works on any job, layout or weapon, but not while typing."),
    };

    /// <summary>slappy's own key for the ones you can't clear</summary>
    public static int KeyDefault(int which) => which switch { 1 => 0x12, 2 => 0x11, 10 => 0x01, 11 => 0x02, 12 => 0x04, _ => 0 };

    public const string CrouchReach = "Crouch and kneel to reach";
    public const string CrouchReachTip = "Experimental. A grab too low or too far for the arms: you step in, crouch or kneel to get there.";
    public const string WalkOver = "Walk over to grab";
    public const string WalkOverTip = "You walk over to someone out of reach.";
    public const string TurnToward = "Turn toward who you hold";
    public const string GrabHair = "Others can grab my hair";
    public const string GrabHairTip = "Off: nobody can grab or pull your hair. Hands go to the head under it.";
    public const string Kiss = "Kiss";
    public const string LipsDefault = "Your lip position is Slappy's own.";

    public const string FollowBeat = "Follow a beat behind when led";
    public const string FollowBeatTip = "Experimental. Led by the hand, you set off, turn and stop a moment after them. Not on a leash.";
    public const string Delay = "Delay";
    public const string DelayTip = "About how far behind them you move. It varies a little by itself.";

    public const string UndressInParts = "Undress in parts";
    public const string UndressInPartsTip = "Only the piece under the hand comes off, when your mod has an option for it.";
    public const string UnderwearFirst = "Undress to underwear first";
    public const string UnderwearFirstTip = "A piece comes off to underwear first, then to nothing.";
    public const string GetDressed = "Get dressed again";
    public const string GetDressedTip = "Puts back on what you wore before the first piece came off. Same as /slappy redress.";
    public static string AskToDress(string? first) => first != null ? $"Ask {first} to get dressed" : "Ask your target to get dressed";
    public const string AskToDressTip = "Your target is asked to put back on what they wore. It happens in their game.";

    public const string PlaySoundsOf = "Play sounds of";
    public const string LeashesChains = "Leashes and chains";
    public const string ChainMoving = "Chain clinking while moving";
    public const string ChainMovingTip = "The chain's clinks while it swings, walking or dancing. Off: only its clicks, pops, rattles and yanks.";
    public const string LeashVolume = "Leash volume";
    public const string LeashVolumeTip = "Leash and chain sounds, on top of Volume.";
    public const string RequestSound = "Request sound";
    public const string RequestSoundTip = "The game sound played when a permission request comes in.";
    public static readonly string[] RequestSounds = Enumerable.Range(0, 17).Select(i => i == 0 ? "None" : $"Sound {i}").ToArray();
    public const string Slaps = "Slaps";
    public const string Kisses = "Kisses";
    public const string DpsSounds = "DPS";
    public const string DpsSoundsTip = "Moans, impacts, sucks and gags.";
    public const string OthersDps = "Other people's DPS";
    public const string OthersDpsTip = "DPS sounds of other pairs near you. Off: only the DPS you are in is heard.";
    public const string Volume = "Volume";
    public const string VolumeTip = "On top of the game's own sound effects volume. Muted when the game mutes its sound.";
    public const string HeardWithin = "Heard within";
    public const string HeardWithinTip = "Sounds fade with distance from the camera and are silent past this. Only for you.";
    public const string EachDpsSound = "Each DPS sound";
    public const string EachDpsSoundTip = "The DPS sounds each have their own distance. Heard within is for the other sounds.";

    public const string ConnectToys = "Connect to my toys (18+)";
    public const string ConnectToysTip = "Your toys buzz with what happens to you. Needs Intiface Central running on this PC with its server started. Nothing leaves this PC.";
    public const string IntifaceAddress = "Intiface Central address";
    public const string IntifaceAddressTip = "Where Intiface Central's server is, as its Server tab shows it.";
    public const string Default = "Default";
    public static string DefaultTip(string value) => $"Back to {value}.";
    public const string ToysOff = "Off";
    public const string ToysOffSlappy = "Off (Slappy is off)";
    public const string Connecting = "Connecting";
    public const string StopAllToys = "Stop all toys";
    public const string StopAllToysTip = "Every toy stops at once and toys are turned off. Also /slappy toys stop.";
    public const string FindToys = "Find toys";
    public const string FindToysTip = "Looks for toys that are on.";
    public const string BuzzOnce = "Buzz once";
    public const string BuzzOnceTip = "Every connected toy buzzes for half a second, at your Max strength.";
    public const string NotConnectedYet = "Not connected yet.";
    public const string NoToysYet = "No toys found yet. Turn yours on and press Find toys.";
    public static string Motors(int n) => n == 1 ? "1 motor" : $"{n} motors";
    public const string MaxStrength = "Max strength";
    public const string MaxStrengthTip = "Never stronger than this. Everything below is a share of it.";
    public const string ToMe = "To me";
    public const string ToMeTip = "Done to you.";
    public const string ByMe = "By me";
    public const string ByMeTip = "Done by you to someone.";
    public const string Strength = "Strength";
    public static readonly (string Label, string Key, string Tip)[] ToyRows =
    {
        ("Impacts", "Plaps", "A DPS's impacts: a buzz each, stronger the harder."),
        ("Depth", "Depth", "In a DPS, stronger the deeper it is, all the while. Not the mouth."),
        ("Slaps", "Slaps", "A buzz on each slap."),
        ("Remote", "Remote", "A pair's toy remote on your worn toys. Your real toys buzz along."),
        ("Wand", "Wand", "The wand from the Toys window, while it's on you or yours is on someone."),
    };
    public const string DepthAlso = "Depth from";
    public const string DepthAlsoTip = "Strokes that count as depth, besides a penis.";
    public static readonly (string Label, string Field)[] DepthFrom = { ("Mouth", "ToysDepthMouth"), ("Breasts", "ToysDepthTits"), ("Hands", "ToysDepthHands") };
    /// <summary>rows that are only ever done to you, no By me</summary>
    public static bool ToyTakenOnly(string key) => key == "Remote";

    // which rows each toy buzzes with (slappy 0.1.1610)
    public static readonly (string Name, string Tip)[] ToyRouteNames =
    {
        ("Impacts", "This toy buzzes with impacts."),
        ("Depth", "This toy buzzes with depth."),
        ("Slaps", "This toy buzzes with slaps."),
        ("Remote", "This toy buzzes with a pair's remote on your toys."),
    };
    public const string StrokesFollowDepth = "Strokes follow depth";
    public const string StrokesFollowDepthTip = "Its sleeve goes down as it goes in, up as it comes out. Off: driven like the others.";
    public const string ToyOnlyStrokes = "This toy only strokes.";
    public const string TurnToyOnFirst = "Turn this toy on first.";
    public static string Motors(int n, bool stroker) => !stroker ? Motors(n) : n <= 1 ? "stroker" : $"{n} motors, stroker";
    public const string ToysNote = "Only what is done to you or by you. Nothing leaves this PC.";

    public const string CountStats = "Count my stats";
    public const string CountStatsTip = "Off: nothing is counted.";
    public const string StatsKept = "Kept on this PC, never sent anywhere.";
    public const string StatsGeneral = "General";
    public const string Stats18 = "18+";
    public const string ResetStats = "Reset stats";
    public const string ResetStatsAsk = "Reset all your stats to 0?";
    public const string CantUndo = "This can't be undone.";
    public const string ResetAllStats = "Reset all stats";
    public static readonly (bool Adult, string Label, string Field1, string Word1, string? Field2, string? Word2)[] StatRows =
    {
        (false, "Slaps", "StatSlapsGiven", "given", "StatSlapsTaken", "taken"),
        (false, "Hands held", "StatHandsHeld", "times", null, null),
        (false, "Leashes", "StatLeashesClipped", "clipped on", "StatTimesLeashed", "leashed"),
        (false, "Kisses", "StatKissesGiven", "given", "StatKissesTaken", "received"),
        (false, "Hugs", "StatHugsGiven", "given", "StatHugsTaken", "received"),
        (false, "Fights", "StatKills", "won", "StatDeaths", "lost"),
        (true, "Impacts", "StatImpactsGiven", "given", "StatImpactsTaken", "taken"),
        (true, "Sucks", "StatSucksGiven", "given", "StatSucksTaken", "taken"),
        (true, "Strokes", "StatStrokesGiven", "given", "StatStrokesTaken", "received"),
        (true, "Undressed", "StatUndressed", "times", null, null),
        (true, "Cum", "StatFilled", "filled", "StatCame", "came"),
        (true, "Climax", "StatClimaxes", "times", null, null),
    };

    public const string Layout = "Layout";
    public const string Compact = "Compact";
    public const string Expanded = "Expanded";
    public const string LayoutTip = "Together and Fun as icons only (Compact) or icons with words (Expanded).";
    public const string BodyIcons = "Use body icons";
    public const string BodyIconsTip = "Icons on the DPS buttons instead of P A M T L R. Hover one for its name.\n" +
                                       "The first one follows Give/Receive and your body.";
}

// gpose in the dps settings
public static partial class Words
{
    public const string PoseIntro = "Pick who receives, where, and who gives. A giver goes to one place at a time.";
    public const string PoseOutside = "In GPose, who is posed with whom is picked here.";
    public const string PoseTwoNeeded = "Two characters are needed in GPose.";
    public const string PickSomeone = "Pick someone";
    public const string PosesWith = "with";
    public const string PoseReceiverTip = "Who receives. Picking someone targets them in GPose, to see who is who.";
    public const string PoseGiverTip = "Who gives. Picking someone targets them in GPose, to see who is who.";
    public const string PosePickBoth = "Pick both characters first.";
    public const string PoseSameOnlyHands = "Only hands can be someone's own.";
    public const string PoseAddTip = "A receiver can take several givers. Adding a giver again moves them.";
    public const string PoseNone = "Nobody posed yet.";
    public const string PoseRemoveTip = "Take this one apart.";
    public const string PoseDepthTip = "How deep it is now.";
    public const string PoseClearAll = "Clear all";
    public const string Add = "Add";
    /// <summary>
    /// what gpose can pose, read as "receiver's [name] with giver": slappy's spot, the kind (1 in the pussy, 2 in the
    /// ass, a mouth's 2 a rimjob) and what it does. slappy's own list: OptionsWindow.cs:178
    /// </summary>
    /// <summary>
    /// gpose: the receiver's place first, then what of the giver's goes there. slappy's place and kind (GposeActions.cs:18-33)
    /// </summary>
    public static readonly (int Place, int Kind, string Name, string Group)[] PoseActs =
    {
        (0, 0, "Pussy", "Penis"), (2, 0, "Mouth", "Penis"), (1, 0, "Ass", "Penis"), (5, 0, "Breasts", "Penis"),
        (3, 0, "Left hand", "Strokes"), (4, 0, "Right hand", "Strokes"),
        (3, 1, "Pussy, left hand", "Fingers"), (4, 1, "Pussy, right hand", "Fingers"), (3, 2, "Ass, left hand", "Fingers"), (4, 2, "Ass, right hand", "Fingers"),
        (2, 2, "Ass, tongue", "Tongue"),
    };

    public static string PoseActTip(int act, string receiver, string giver)
    {
        var (place, kind, name, _) = PoseActs[act];
        var hand = place == 3 ? "left hand" : "right hand";
        var hole = kind == 1 ? "pussy" : "ass";
        var s = (place, kind) switch
        {
            (0 or 1, 0) => $"{giver}'s penis in {receiver}'s {name.ToLowerInvariant()}.",
            (2, 0) => $"{receiver}'s mouth on {giver}'s penis.",
            (5, 0) => $"{giver}'s penis between {receiver}'s breasts.",
            (_, 0) => $"{receiver}'s {hand} strokes {giver}, or fingers them if there is nothing to stroke.",
            (2, _) => $"{giver}'s tongue on {receiver}'s ass.",
            _ => $"{giver}'s {hand} fingers {receiver}'s {hole}.",
        };
        return char.ToUpperInvariant(s[0]) + s[1..];
    }

    public const string GposeOpensWindow = "In GPose: opens its window, to put it between two characters.";
    public const string GposeOthersNote = "Carry, hold hands, leash and balloon are in their own windows.";
    public const string TheReceiver = "the receiver";
    public const string TheGiver = "the giver";
    public const string PoseMoveTip = "Right-click: move it to another spot.";
    public const string PoseMoveHeading = "Move to";

    /// <summary>only the names get cut</summary>
    public static float PoseLineNeed => Fit.Width(Fit.ShortestName + $"'s pussy, right hand {PosesWith} " + Fit.ShortestName);

    public static string PoseLine(string receiver, string place, string giver, float room)
    {
        var after = $"'s {place} {PosesWith} ";
        var full = receiver + after + giver;
        if (Fit.Measuring) Fit.Check(Fit.ShortestName + after + Fit.ShortestName, room);
        if (Fit.Width(full) <= room) return full;
        var half = (room - Fit.Width(after)) / 2;
        return Fit.Phrase("", receiver, "", half, out _) + after + Fit.Phrase("", giver, "", half, out _);
    }

    public const string SettingsFor = "Settings for:";
    public const string You = "You";
    public const string SettingsForTip = "In GPose each character has DPS settings of their own, a copy of yours at first. Put back when GPose ends.";
    public const string UseMySettings = "Use my settings";
    public const string UseMySettingsTip = "This character's settings become a copy of yours again.";
    public const string UseMySettingsYou = "Pick a character first.";
}

// leashes in gpose
public static partial class Words
{
    public const string NewPoseLeash = "New leash";
    public const string Holder = "Held by";
    public const string HolderTip = "Who holds the leash. Picking someone targets them in GPose, to see who is who.";
    public const string Leashed = "On the leash";
    public const string LeashedTip = "Who wears it. Picking someone targets them in GPose, to see who is who.";
    public const string InHand = "In hand";
    public const string PoseNotSelf = "Pick two different characters.";
    public const string AddLeash = "Add leash";
    public const string AddLeashTip = "Between the same two again: that leash changes to this one.";
    public const string PoseLeashesHeading = "Leashes in GPose";
    public const string NoPoseLeashes = "No leashes in GPose yet.";
    public static string PoseLeashLookOf(string holder, string leashed) => $"Look of {holder}'s leash on {leashed}.";
    public const string PoseLeashPickTip = "Click to pick it: the length and the look are for this one.";
    public const string TakeOffPoseLeash = "Take this leash off.";
    public static readonly string[] SideShort = { "Left", "Right" };
    public const string PoseSideTip = "The hand it is in. Click for the other.";
    public const string PoseLengthTip = "How much of the chain hangs between them. The rest is taken up into the hand.";
    public const string PoseClipHint = "Ctrl+click or drag on the leashed one: where it is clipped on. Ctrl+mouse wheel: the clip out or in.";

    /// <summary>only the names get cut</summary>
    public static string PoseLeashLine(string holder, string leashed, float room)
    {
        const string mid = " leads ";
        var full = holder + mid + leashed;
        if (Fit.Measuring) Fit.Check(Fit.ShortestName + mid + Fit.ShortestName, room);
        if (Fit.Width(full) <= room) return full;
        var half = (room - Fit.Width(mid)) / 2;
        return Fit.Phrase("", holder, "", half, out _) + mid + Fit.Phrase("", leashed, "", half, out _);
    }
}
