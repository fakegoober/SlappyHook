using System;
using SlappyHook.Slappy;

namespace SlappyHook.Ui;

// props to hold: drinks, cups, smokes (slappy 0.1.1885), snacks, games, bags (0.1.1933)
public static partial class Words
{
    public const string PropsTitle = "RP Props";
    public const string PropSoundsTip = "Lighters, bottles, drinks poured, bites, balls and darts.";
    public const string PropBubble = "Prop bubble";
    public const string PropBubbleTip = "A small bubble for what you hold. Click it to use the prop, drag it to move it.";
    public const string PropBubbleSize = "Bubble size";
    public const string PropBubbleOpacity = "Bubble opacity";
    public const string PropLight = "Light models";
    public const string PropLightTip = "Room for more props, toys and leashes at once. Turn it off if they don't show.";

    // the window
    public const string PropsAbout = "Pick a hand, then something for it. Still new in Slappy.";
    public static readonly string[] PropSpots = { "Left", "Right", "Lips", "Worn" };
    public static readonly string[] PropSpotNames = { "Left hand", "Right hand", "Between your lips", "Worn" };
    public const string PropEmpty = "nothing";
    public const string PropPhone = "your phone";
    public static string PropSpot(int spot, string? holds) => $"{PropSpotNames[spot]}: {holds ?? PropEmpty}";
    public const string PropsLoading = "Getting the props ready...";
    public const string PropsBroken = "Slappy couldn't load its props. /xllog says why.";
    public const string PropPick = "Pick a prop below to use it.";
    public const string PropPhoneHand = "Your phone is in that hand.";
    public const string PropVesselTip = "Click: an empty one. Right-click: a filled one.";
    public const string PropPackTip = "Click: out of a pack, if your other hand is empty. Right-click: no pack.";
    public const string PropDrink = "Drink";
    public const string PropDrinkTip = "Click: one sip. Hold: keep drinking, with Shift faster.";
    public const string PropPourNone = "Hold an open glass with room in your other hand, or put one down in reach.";
    public const string PropStop = "Stop";
    public const string PropStopMaking = "Stop making it";
    public const string PropStopMakingTip = "What's in the glass stays in it.";
    public const string PropStandsTip = "Stands by itself. Drag it where you want it.";
    public const string PropToss = "Toss there";
    public const string PropTossTip = "Pick where with the mouse. Right-click cancels.";
    public const string PropClickToss = "Click where to toss it.";
    public const string PropPutDown = "Put down";
    public const string PropPutDownTip = "Then click a table or the ground near you. The wheel turns it, right-click cancels.";
    public const string PropClickWhere = "Click where it goes.";
    public const string PropRest = "Rest it";
    public const string PropRestTip = "Leaves it burning in an ashtray in reach.";
    public const string PropPutOut = "Put out";
    public const string PropPutAway = "Put away";
    public static string PropLightUp(string what) => "Light " + what.ToLowerInvariant();
    public const string PropAuto = "Puff by itself";
    public const string PropAutoTip = "A few drags in a row, then none for a while. One in each hand takes turns.";
    public const string PropPuffs = "How often";
    public const string PropPuffsTip = "How often it puffs by itself. Real smokers are at about 50. Back at 100 when Slappy starts again.";
    public const string PropAutoFirst = "Turn on Puff by itself first.";
    public const string PropBurnsFor = "Burns for";
    public const string PropBurnsForTip = "A cigarette you leave alone. Drags make it quicker, a cigar lasts 3.5 times as long.";
    public const string PropStaysFor = "Tossed one stays for";
    public const string PropStaysForTip = "How long it lies there before it's gone.";
    public const string PropTossSpent = "Toss it when it's done";
    public const string PropTossSpentTip = "Once it has burnt all the way down.";
    public const string PropRealSmokes = "Smokes from packs burn down";
    public const string PropRealSmokesTip = "Also the ones out of a cigar box.";
    public const string PropBreaks = "Glass breaks";
    public const string PropBreaksTip = "When it's thrown or dropped hard enough. Off: it only bounces.";
    public const string PropStraw = "Not with a straw in it.";
    public const string PropColours = "Colors";
    public const string PropColoursTip = "Colors that go together, and how it comes.";
    public const string PropAsItComes = "As it comes";
    public static string PropPartTip(string part) => $"{part}: pick its color.";
    public const string PropHeldHow = "How you hold it";
    /// <summary>slappy's order on screen, and its number for each</summary>
    public static readonly (string Name, int Pose, string Tip)[] PropPoses =
    {
        ("Easy", 0, "Low, between two fingers."), ("Raised", 1, "Up beside your face."), ("Pinched", 2, "Between thumb and fingertips."),
        ("Reversed", 4, "By your shoulder, the lit end pointing down."), ("Cupped", 3, "Deep between your fingers, your hand over your mouth."),
    };
    /// <summary>a bag, slappy's names and order (RpWindow.cs, Bag)</summary>
    public static (string Name, string Tip)[] BagPoses(bool wrist) => new[]
    {
        ("In the hand", wrist ? "Held flat along your fingers." : "Down at your side."),
        wrist ? ("On the wrist", "By its loop, your hand free to look at.") : ("Bend of the arm", "Your forearm up, the bag swinging from it."),
        ("Over the shoulder", "Your hand up at your shoulder, the bag down your back."),
        ("Hand on the strap", "On your shoulder, your hand on its strap."),
    };
    public const string PropLips = "Place in your lips";
    public const string PropLipsTip = "0 is the middle, minus is to your left.";
    public const string PropToppings = "Toppings";
    public const string PropToppingsTip = "Ice, a straw, cream, a slice of lemon. Your other hand puts it on.";
    public const string PropFill = "Fill up";
    public const string PropAdd = "Pour in";
    public const string PropAddTip = "Anything from the bar or the kitchen. Click: a splash. Hold: more.";
    public const string PropSlowly = "Slowly, in layers";
    public const string PropStir = "Stir";
    public const string PropFizzy = "Fizzy";
    public const string PropColour = "Drink color";
    public const string PropColourTip = "What the drink looks like.";
    public const string PropKept = "Your drinks";
    public const string PropKeptTip = "Drinks you kept, with their color and strength.";
    public const string PropKeep = "Keep";
    public const string PropKeepHint = "Name this drink";
    public const string PropKeptItemTip = "Right-click: remove it.";
    public const string PropNoAlcohol = "no alcohol";
    public static string PropHolds(HeldProp p)
    {
        if (p.Fill <= 0.001f) return "Empty.";
        var alcohol = p.Strength < 0.005f ? PropNoAlcohol
            : (p.StrengthName.Length > 0 ? p.StrengthName.ToLowerInvariant() + ", " : "") + FormattableString.Invariant($"{p.Strength * 100:0.#} % alcohol");
        return $"{p.Fill * 100:0} % full, {alcohol}{(p.Caffeine >= 1 ? $", {p.Caffeine:0} mg caffeine" : "")}.";
    }

    public const string PropMake = "Make a drink";
    public const string PropMakeTip = "The right glass, with everything poured into it.";
    public static readonly (string Name, string How, string Tip)[] PropMakeHow =
    {
        ("Make in your hand", "InHand", "Your other hand pours everything in."),
        ("Put down, then make", "Placed", "Click where the glass goes first."),
        ("Already made", "Ready", "The finished drink in your hand."),
    };

    public static string PropsDown(int n) => $"Put down ({n})";
    public const string PropPickUp = "Pick up";
    public const string PropHandFull = "That hand is full.";
    public const string PropRemove = "Remove it";
    public const string PropHandles = "Edit with handles";
    public const string PropHandlesTip = "Opens Slappy's own window. While it's open you can drag your hand.";
    public const string PropReset = "Reset position";
    public const string PropResetTip = "Your hand goes back to where it was for this prop.";
    public const string PropAllAway = "Put all away";

    public const string PropFeelsPart = "Drunk and high";
    public const string PropFeelsPartTip = "What drinking and smoking does to you.";
    public const string PropSober = "Sober up";
    public const string PropSoberTip = "Puts a bottle of water in your hand. A few mouthfuls and you're sober.";
    public const string PropHasWater = "You have water already: drink it.";
    public const string PropNoHandForWater = "Your hands are full. Water needs one.";
    public const string PropDrinkWater = "Drink it: a few mouthfuls sober you up.";
    public const string PropHead = "Goes to your head";
    public const string PropHeadTip = "How fast a drink works. 0: never.";
    public const string PropWears = "Wears off";
    public const string PropWearsTip = "1: a drink is gone in about 15 minutes. 0: never.";
    public const string PropScreenDrunk = "Drunk screen";
    public const string PropScreenHigh = "High screen";
    public const string PropScreenTip = "Only on your own screen. Off by itself in cutscenes, PvP and open world fights.";
    public const string PropCalm = "Less motion on screen";
    public const string PropCalmTip = "Only colors and blur: nothing swims or doubles. The sound doesn't waver either.";
    public const string PropCalmWhy = "Turn up a screen effect or the sound first.";
    public const string PropGroupScreen = "Your screen";
    public const string PropGroupSound = "Sound";
    public const string PropGroupOut = "Too much";
    public const string PropGroupBody = "Your body";
    public const string PropScreenCaffeine = "Caffeine screen";
    public const string PropCaffeineTip = "Only on your own screen, after too much coffee. Drink in you as well makes it weaker.";
    public const string PropCaffeineLooks = "What caffeine looks like";
    public const string PropCaffeineLooksTip = "Pick what your screen does.";
    public const string PropCaffeineWhy = "Turn up Caffeine screen first.";
    public const string PropEars = "Drunk sound";
    public const string PropEarsTip = "Drunk or high, sounds go dull, waver and echo. Only you hear it.";
    public const string PropEarsHow = "How strong";
    public const string PropEarsHowTip = "How much of it you hear.";
    public const string PropEarsAll = "Game sounds too";
    public const string PropEarsAllTip = "Music, steps, voices. Turn it off if the game crashes while you're drunk.";
    public const string PropOut = "Pass out";
    public const string PropOutTip = "Way too much, and you're out for a minute. Then click the bubble to get up.";
    public const string PropBlackout = "Blackout";
    public const string PropBlackoutTip = "How dark and blurry your screen gets.";
    public const string PropJitters = "Caffeine jitters";
    public const string PropJittersTip = "Shaky hands, a knee that won't keep still. Your pairs see it too.";
    public const string PropSway = "Sway and heavy eyes";
    public const string PropSwayTip = "Your pairs see it too.";
    public const string PropWalk = "Walk drunk";
    public const string PropWalkTip = "Only how you look. You still go exactly where you steer.";
    public const string PropPairsPart = "With pairs";
    public const string PropPairsPartTip = "What your pairs can do with your props.";
    public const string PropShare = "Pairs can take what I put down";
    public const string PropLetIn = "Pairs can light and pour for me";
    public const string PropLetInTip = "A light for what you smoke, more in the glass you hold.";
    public const string PropCatch = "Catch balls thrown to me";
    public const string PropCatchTip = "Only with a hand free.";
    public const string PropFed = "A sip or puff from their hand";
    public const string PropFedShort = "Sips and puffs";
    public const string PropFedTip = "When a pair holds a drink or a smoke to your lips.";
    public static readonly string[] PropFedWays = { "Ask me", "Allow", "Never" };
    public static readonly string[] PropFedTips =
    {
        "You get a button to say yes or no.",
        "Any of your pairs can give you a sip or a puff. Right-click stops it.",
        "They're told no right away.",
    };

    // right now
    public const string CogProps = "Open the props window";
    public const string CogToys = "Open the toybox";
    public const string AnimOthersPart = "The first animation row ends it for everyone.";
    public const string AnimAskTip = "They ask you for a partner animation. Say yes in Plappy.";
    public const string PlappyOpen = "Open Plappy, partner animations";
    public const string PlappyAsked = "Someone asks you, or an animation is on.";

    // settings, help
    public const string GroupPlugins = "Plugins Slappy works with";
    public static readonly (string Id, string Name, string What)[] LinkedPlugins =
    {
        ("Penumbra", "Penumbra", "Leash looks, partial undressing and your mods on your clones."),
        ("Glamourer", "Glamourer", "Undressing, and your outfit on your clones."),
        ("CustomizePlus", "Customize+", "Your body's sizes on your clones."),
        ("SimpleHeels", "Simple Heels", "Lines you up with your partner before a DPS."),
        ("Plappy", "Plappy", "Partner animations to play with your pairs."),
        ("Honorific", "Honorific", "Your stats as your title. Set it up in Stats title."),
    };
    public const string PluginRunning = "Running";
    public const string PluginOutdated = "Outdated";
    public const string PluginOff = "Not running";
    public const string PluginMissing = "Not installed";
    public const string PluginOpen = "Open";
    public const string PluginFind = "Find";
    public const string PluginManage = "Manage";
    public const string PluginFindTip = "Searches the plugin installer. It only lists what's in your repositories.";
    public const string PluginManageTip = "Shows it in the plugin installer.";
}
