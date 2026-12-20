using System.Collections.Generic;
using SlappyHook.Slappy;

namespace SlappyHook.Ui;

// the small windows
public static partial class Words
{
    public const string StopAskingTip = "Take the request back.";
    /// <summary>instead of the heading, for a few seconds</summary>
    public const string SaidNoAfter = " said no.";
    public static string AskingRow(NowKind k, string n) => k switch
    {
        NowKind.Leash => $"{n} has been asked to go on your leash.",
        NowKind.Balloon => $"{n} has been asked to be your balloon.",
        NowKind.Carry => $"{n} has been asked to be carried.",
        NowKind.Kiss => $"{n} has been asked for a kiss.",
        NowKind.TailDrag => $"{n} has been asked to be dragged by the tail.",
        NowKind.RemoteToy => $"{n} has been asked for their toys' remote.",
        _ => $"{n} has been asked to hold hands.",
    };
    public static string StopAskingWho(string n) => $"Stop asking {n}";
    public static string NotYetYes(string n) => $"{n} hasn't said yes yet.";
    public const string CtrlClickType = "Ctrl+click to type a value.";
    public static string ResetToDefault(string shown) => $"Reset to default ({shown})";
    public const string RightClickReset = "Right-click: reset to default.";
    public const string AlreadyDefault = "Already the default.";
    public const string PlaceGestures = "Click: show below. Right-click: more. Drag: move or swap.";
    public const string WheelGesture = " Scroll: length ±5 %.";
    public const string LeftHand = "Left hand";
    public const string RightHand = "Right hand";
    public static string PlaceName(int side, int slot) => $"{(side == 0 ? LeftHand : RightHand)}, place {slot + 1}";

    public const string LeashTitle = "Leash";
    public const string BalloonTitle = "Balloon";
    public const string AddBalloon = "Add balloon";
    public static string AddBalloonTip(string who) => $"{who} floats above your free hand on a string.";
    public const string NothingSelectedBalloon = "Click a balloon above first.";
    public const string FreeBalloonTip = "A free place in your hand. Drag a balloon here to move it.";
    public const string RopeAndLook = "Rope & look";
    public const string RopeAndLookTip = "The rope's size, yanking, and the picked balloon's colours.";
    public const string HeldLeash = "Leash";
    public const string HeldBalloon = "Balloon";
    public static string HeldLeashTip(string who) => $"This place holds {who}'s leash. It is in the leash window.";
    public static string HeldBalloonTip(string who) => $"This place holds {who}'s balloon. It is in the balloon window.";
    public const string FreeLeashTip = "Free. Drag a leash here to move it.";
    public static string LeashPlaceTip(LeashPlace p) =>
        $"{p.Who.First}{(p.Balloon ? ", balloon" : "")}: {PlaceName(p.Side, p.Slot).ToLowerInvariant()}." +
        (p.Asking ? " Asking." : p.Balloon ? "" : $" Length {Percent(p.Length)}.") +
        "\n" + PlaceGestures + (p.Balloon ? "" : WheelGesture);
    public static string Percent(float v) => $"{v * 100:0}%";
    public const string Yank = "Yank";
    public static string YankTip(string n, bool balloon) => $"Yank {n}'s {(balloon ? "string" : "leash")}.";
    public const string Unclip = "Unclip";
    public static string UnclipTip(string n) => $"Unclip {n} and keep the leash in your hand.";
    public const string ClipBack = "Clip back";
    public const string ClipBackTip = "Put the clip back where it goes.";
    public const string Length = "Length";
    public const string LengthTip = "How much chain hangs between you; the rest is taken up into your hand. Outside Free they also walk that much closer.";
    public const string Type = "Type";
    public const string Metal = "Metal";
    public const string HandleColour = "Handle colour";
    public const string HandleColourTip = "The colour of the loop you hold. On a Leather leash, the whole leash takes it.\nThe metal sets the chain's colour.";
    public const string HandleColourDefaultTip = "The Default metal keeps its own handle. Pick another metal to colour the handle.";
    public const string AnyColour = "Any colour";
    public const string Equip = "Equip";
    public const string EquipTip = "Into both hands, ready to clip on: Ctrl+click someone close. Puts your phone away.";
    public const string EquipFull = "All six places in your hands are full.";
    public const string Unequip = "Unequip";
    public const string UnequipTip = "Back in your pocket. This window stays open.";
    public static string AllHeading(bool leashes, bool balloons) =>
        leashes && balloons ? "All leashes and balloons" : balloons ? "All balloons" : "All leashes";
    public const string LengthOfAllSlider = "Sets every leash to this length.";
    public const string Mixed = "mixed";
    // slappy's own names
    public const string ChainScale = "Chain scale";
    public const string RopeScale = "Rope scale";
    public const string SizeTip = "Others see it too.";
    public const string SizeBothTip = "Also the string of balloons. Others see it too.";
    public const string GapFromBodyTip = "How far the chain keeps away from their chest and belly.";
    public const string HowFarTip = "Moves all places nearer. Everyone walks to the new places when you let go of the slider.";
    public static readonly string[] WalkShort = { "Behind", "In front", "Free" };
    public static readonly string?[] WalkShortTips =
        { "Pulled along behind you.", "Walked in front of you.", "Nobody's walked along, pulled or slowed down: you both move as you like." };
    public const string ChainLength = "Chain length";
    public const string ChainLengthNone = "Nobody is on your leash.";
    public const string HowFarFromYou = "How far from you";
    public const string DistanceFree = "With Free, nobody walks to a place.";
    public const string KeepsOffBody = "Keeps off the body";
    public const string ShowLook = "Show the type, metal and handle colour.";
    public const string HideLook = "Hide the type, metal and handle colour.";
    public const string LookTitle = "Leash look";
    public const string YankOnClick = "Yank on click";
    public const string YankOnClickTip = "A click on someone on your leash or string yanks it.";
    public const string MoveTo = "MOVE TO";
    public static string SwapWith(string n) => $"Swap with {n}";
    public static string MoveHint(string n, int side, int slot) => $"Move {n} to the {(side == 0 ? "left" : "right")} hand, place {slot + 1}.";
    public static string SwapHint(string a, string b) => $"Swap {a} and {b}.";
    public static string PutLeashAway(string n) => $"Put {n}'s leash away";
    public static string BringDown(string n) => $"Bring {n} back down";

    public const string CarryTitle = "Carry";
    public static string PickUpHere(string? target) => target != null ? $"Pick {target} up here." : "Target someone to pick them up here.";
    public static string CarryPlaceTip(CarryPlace p, string style) =>
        $"{p.Who.First}: {(p.Asking ? "asking" : style.ToLowerInvariant())}.\nClick: show below. Right-click: style or put down.";
    public const string Style = "Style";
    public static string PutDown(string n) => $"Put {n} down";
    public const string PutEveryoneDown = "Put everyone down";
    public const string PutEveryoneDownTip = "Put everyone you carry down.";
    public const string PositionTip = "Remembered for this place and style.";
    public const string CarryResetTip = "Reset: all six back to 0 for this place and style.";
    public static readonly string[] CarryMoveAxes = { "Left / right", "Up / down", "Forward / back" };
    public static readonly string[] CarryTurnAxes = { "Tip forward / back", "Turn", "Roll" };
    public const string PickUp = "Pick up";
    public static string PickUpTip(string? target) => target != null ? $"Pick {target} up." : TargetFirst;
    public const string PickUpFirst = "Pick someone up first.";
    public const string NobodyCarriedTip = "Nobody carried.";
    public const string StyleHeading = "STYLE";
    public const string NotWithLalafell = "Not with a Lalafell, either way round.";

    /// <summary>slappy's name for ones we don't know</summary>
    public static string CarryStyle(int index, string? slappyName) => index switch
    {
        0 => "Bridal carry", 1 => "Piggyback", 2 => "Lifted in front", 3 => "Over the shoulder", 4 => "Under the right arm",
        5 => "Down the back", 6 => "Dragged by the leg", 7 => "On the shoulders", 8 => "Under the left arm", 9 => "On the left arm",
        10 => "On the right arm", 11 => "Stood on the shoulders", 12 => "Held up high in front", 13 => "One-handed lift", 14 => "Upside-down 69 (18+)",
        _ => Sentence(slappyName ?? "Another way"),
    };

    private static string Sentence(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    public const string HoldTitle = "Hold hands";

    public const string GposeTitle = "GPose";
    public const string PosingAs = "Posing as";
    public const string PosingAsTip = "Who you grab and kiss as in GPose: your GPose target.";
    public const string HandLockWord = "Hand lock";
    public const string HandLockTip = "Your hands keep holding after you let go of the mouse.";
    public static string HandLockKeyTip(string key) => HandLockTip + "\nKey: " + key;
    public const string PoseCrouchLabel = "Crouch to reach";
    public const string PoseCrouchTip = "The legs take you down to a grab or a kiss. Off: anyone down gets back up. Only in GPose.";
    public const string LetGoWord = "Let go";
    public const string LeftHandWord = "Left hand";
    public const string RightHandWord = "Right hand";
    public const string AllWord = "All";
    public const string LetGoAllTip = "Both hands and the kiss.";
    public const string NothingHeld = "Nothing held.";
    public const string OthersHolding = "Others holding";
    public const string ExportPose = "Export pose";
    public const string ExportPoseTip = "Save the pose of who you pose as, as it is now, as a Brio .pose file.";
    public static string ExportPoseOf(string name) => $"Save {name}'s pose as it is now, as a Brio .pose file.";
    public static string LetGoOf(string name) => $"{name} lets go of everything.";
    public const string PoseFiles = "Pose files";
    public const string OpenPosesFolder = "Open poses folder";
    public const string ExportNeedsSomeone = "Pick someone to pose as first.";
    public const string GposeOnlyChat = "[SlappyHook] The GPose window is for GPose: go into GPose first.";
    public const string GposeAutoOpenLabel = "Open on entering GPose";
    public const string GposeAutoOpenTip = "Going into GPose brings up the GPose window: Grab & Kiss, letting go, exporting a pose (and, with 18+, the DPS).";
    public const string HandLeft = "Left";
    public const string HandRight = "Right";
    public static string TakeHandIn(string? target, int side) =>
        target != null ? $"Take {target}'s hand in your {(side == 0 ? "left" : "right")} hand." : TargetFirst;
    public static string HandPlaceTip(HandPlace h, string style) =>
        $"{h.Who.First}: your {(h.Side == 0 ? "left" : "right")} hand, {(h.Asking ? "asking" : style.ToLowerInvariant())}." +
        "\nClick: show below. Right-click: style or let go." + (h.Mine ? " Drag onto the other hand: swap." : "");
    public const string SwapHandsTip = "Swap hands, or move them to your other hand.";
    public static string OnlyTheyCanMove(string n) => $"{n} is holding your hand: only {n} can move it.";
    public static string OnlyTheyCanFace(string n) => $"{n} is holding your hand: only {n} can switch to face to face.";
    public const string NobodyToSwap = "Nobody's hand is in yours.";
    public const string OtherHandBusy = "Your other hand is busy.";
    public const string PausedNote = "Your hands are apart for now. Pick a style to hold again.";
    public const string SideBySide = "SIDE BY SIDE";
    public const string FaceToFace = "FACE TO FACE";
    public static readonly string[] HoldAxes = { "Left / right", "Back / forward" };
    public const string WhereTheyStand = "Where they stand.";
    public static string NudgeTip(string n) => $"{n} sees it too; the last change wins. " + CtrlClickType;
    public const string HoldResetTip = "Reset: both back to 0.";
    public static string LetGoHand(string n) => $"Let go of {n}'s hand";
    public static string OnlyTheyLetGo(string n) => $"Only {n} can let go.";

    /// <summary>slappy's name for ones we don't know</summary>
    public static string HoldStyle(bool facing, int index, string? slappyName) => (facing, index) switch
    {
        (false, 0) => "Hand in hand", (false, 1) => "Held by the fingers", (false, 2) => "Arms round each other", (false, 3) => "By the neck",
        (true, 0) => "Both hands", (true, 1) => "Hands on the shoulders", (true, 2) => "Arms round the neck", (true, 3) => "Held close",
        _ => Sentence(slappyName ?? "Another way"),
    };

    public const string DangleTitle = "Dangle";
    // slappy's own names
    public const string PermaDangle = "Perma Dangle";
    public const string PermaDangleTip = "STOP ALL leaves your dangle on. The row's X still stops it.";
    public const string GposeOnlyLine = "GPose only: changes are put back when GPose ends.";
    public const string KeptAfterGpose = "Kept after GPose.";
    public const string PartOnTip = "How loose. " + CtrlClickType;
    public const string PartOffTip = "Tick the box to turn it on; the strength is kept.";
    public static readonly string[] SideWords = { "L", "R" };

    /// <summary>in slappy's order: label, bit, and the word for left or right (null if there's only one)</summary>
    public static readonly (string Label, int Bit, string? One)[] DangleParts =
    {
        ("Head", 64, null), ("Torso", 8, null), ("Hips", 16, null), ("Arms", 1, "arm"), ("Hands", 128, "hand"), ("Fingers", 256, "fingers"),
        ("Legs", 2, "leg"), ("Feet", 512, "foot"), ("Tail", 1024, null), ("Penis", 32, null),
    };
    public static string SideTip(int k, string one, bool loose) =>
        $"{(k == 0 ? "Left" : "Right")} {one}: {(loose ? "loose. Click to leave it as it is." : "left as it is. Click to let it hang loose.")}";

    /// <summary>slappy's text for ones we don't know</summary>
    public static string DangleStyleTip(string name, string slappyTip) => name switch
    {
        "Classic" => "As Dangle first was.",
        "Ragdoll" => "Heavy and floppy: swings wide and slumps hard.",
        "Bouncy" => "Springy: keeps swinging after you stop.",
        "Subtle" => "Small, stiff movement: barely off the animation.",
        _ => slappyTip.Replace(" - ", ": "),
    };

    public const string KissLalafell = "Kissing isn't available for Lalafell.";
    public const string SetLips = "Set my lip position";
    public const string PickingLips = "Click your character's lips";
    public const string SetLipsTip = "Tells Slappy where your own character's lips are, so kisses start from your mouth and land on it. " +
                                     "Use it if kisses look off your lips: click the middle of your lips on your character. Esc: cancel.";
    public const string ResetLips = "Reset my lip position";
    public const string KissSound = "Your kiss sound";
    public static readonly string[] KissSounds = { "None", "Regular", "Wet", "Suckles" };
    public const string KissCrouch = "Crouch and kneel to kiss";
    public const string KissTitle = "Kissing";
    public const string KissTarget = "Kiss your target";
    public const string KissTargetShort = "Kiss target";
    public const string SetLipsShort = "Set lips";
    public const string PickingLipsShort = "Click lips";
    public const string KissTargetTip = "Kisses your target on the lips. Click again to stop.";
    public const string CogKiss = "Open the kissing window";
    public const string KissCrouchTip = "For a kiss too low to lean down to, crouch or kneel.";

    public const string CogDangle = "Open the dangle window";
}

// gpose: carries, held hands and balloons between two characters (slappy's GposeActions.cs)
public static partial class Words
{
    /// <summary>a row reads First + Mid + Second + End, only the names get cut</summary>
    public sealed record SceneText(string New, string From, string FromTip, string To, string ToTip, string Add, string AddTip,
        string List, string None, string Remove, string Mid, string End = "", bool ToFirst = false);

    private const string ToSeeWho = " Picking someone targets them in GPose, to see who is who.";

    public static readonly SceneText SceneCarry = new("New carry", "Carrier", "Who carries." + ToSeeWho, "Carried", "Who is carried." + ToSeeWho,
        "Add carry", "Someone carried already moves to this carrier.", "Carries in GPose", "Nobody carried yet.", "Put them down.", " carries ");

    public static readonly SceneText SceneHold = new("New hand hold", "Holder", "Whose hand reaches out." + ToSeeWho, "Held", "Whose hand is taken." + ToSeeWho,
        "Hold hands", "The hand on the side toward the other one takes theirs.", "Hands held in GPose", "No hands held yet.", "Let go.",
        " holds ", "'s hand");

    public static readonly SceneText SceneBalloon = new("New balloon", Holder, "Who holds the string." + ToSeeWho, "Floating", "Who floats on it." + ToSeeWho,
        AddBalloon, "In the right hand. Between the same two again: this one instead.", "Balloons in GPose", "No balloons yet.", "Bring them down.",
        " floats above ", ToFirst: true);

    public const string SceneMissing = "This Slappy version can't pose this in GPose.";
    public const string ScenePickRow = "Pick one in the list first.";
    public const string SceneRowTip = "Click to pick this one.";
    public const string SceneRowUnpickTip = "Click again to let it go.";

    public static string ScenePhrase(SceneText t, string from, string to, float room)
    {
        var (first, second) = t.ToFirst ? (to, from) : (from, to);
        var full = first + t.Mid + second + t.End;
        if (Fit.Measuring) Fit.Check(Fit.ShortestName + t.Mid + Fit.ShortestName + t.End, room);
        if (Fit.Width(full) <= room) return full;
        var half = (room - Fit.Width(t.Mid + t.End)) / 2;
        return Fit.Phrase("", first, "", half, out _) + t.Mid + Fit.Phrase("", second, "", half, out _) + t.End;
    }
}
