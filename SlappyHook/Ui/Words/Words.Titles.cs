namespace SlappyHook.Ui;

// your stats as your title, by the honorific plugin (slappy 0.1.1933)
public static partial class Words
{
    public const string PageTitle = "Stats title";
    public const string TitleOn = "Show stats as your title";
    public const string TitleOnTip = "Honorific shows the stats you pick on your nameplate.";
    public const string TitleSeen = "Everyone synced with you can see it, by any sync plugin, even without Slappy. It takes the place of your own Honorific title while it shows.";
    public const string TitleNeeds = "Needs the Honorific plugin, see Help.";
    public const string TitleWhen = "When to show";
    public static readonly string[] TitleWhens = { "When one goes up", "Always, in turn" };
    public const string TitleWhenTip = "In turn: each stat gets 10 seconds.";
    public const string TitleFor = "Show for";
    public const string TitleForTip = "Counted from the last time it went up. Very short titles may not reach your pairs in time.";
    public const string TitleForWhy = "Always, in turn gives each one 10 seconds.";
    public const string TitlePosition = "Position";
    public static readonly string[] TitlePositions = { "Over your name", "Under your name" };
    public const string TitleGroupStats = "Stats and messages";
    public const string TitleGroupStyle = "Style";
    public const string TitleCount = "Turn on the ones you want. {count} is the number.";
    public const string TitleAdult = "Everyone synced with you sees 18+ titles too, by any sync plugin, even without Slappy.";
    public const string TitleStatTip = "Show it as your title.";
    public const string TitleReset = "Back to Slappy's own text.";
    public const string TitleColourOn = "Own text color";
    public const string TitleColourOnTip = "Off: the game's own color.";
    public const string TitleColour = "Text color";
    public const string TitleGlow = "Glow";
    public static readonly string[] TitleGlows = { "None", "One color", "Gradient" };
    public const string TitleGlowWhy = "Pick a glow first.";
    public const string TitleGradientWhy = "Set Glow to Gradient first.";
    public const string TitleTwoWhy = "Only for a gradient of two colors.";
    public const string TitleSupporter = "Honorific supporter";
    public const string TitleSupporterTip = "Gradients are for those who support Honorific's author on Ko-fi, as in Honorific itself.";
    public const string TitleGradient = "Gradient";
    public const string TitleMotion = "Motion";
    public const string TitleGlowColour = "Glow color";
    public const string TitleGlowColour2 = "Second glow color";
    public const string StatsKeptTitle = "Counted on this PC only. Your Honorific title shows the ones in it.";

    public static string TitleShows(string title) => $"Shows: {title}\n{title.Length} of 32 characters.";
}
