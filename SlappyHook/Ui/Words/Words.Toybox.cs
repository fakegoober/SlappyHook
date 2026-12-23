namespace SlappyHook.Ui;

// toys to hold
public static partial class Words
{
    public const string ToyboxTitle = "Toys";
    public const string ToyboxIconTip = "Toys to hold in either hand.";
    public const string ToyboxExperimental = "Experimental in Slappy.";
    public const string ToyboxSmall = "Not for Lalafell.";
    public const string ToyboxDpsOff = "Turn DPS on to use toys.";
    public static readonly (string Name, int Kind)[] HeldToys = { ("Dildo", 0), ("Tentacle", 2), ("Flared", 3), ("Hitachi Wand", 5) };
    public const int WandKind = 5;
    public const string ToyLeft = "Left";
    public const string ToyRight = "Right";
    public const string ToyColourMain = "Colour";
    public static readonly string[] ToyColourSecond = { "Base", "Heads", "Suckers", "Sheath", "Inside", "Head" };
    public const string ToyColourTip = "Your pairs see it too.";
    public const string ToySizeName = "Size";
    public const string ToyLengthName = "Length";
    public const string ToyWidthName = "Width";
    public const string ToyBuzz = "Vibration";
    public const string ToyTremble = "Body tremble";
    public const string ToyTrembleTip = "Your body with a toy on it. 0: off. Pairs see it too.";
    public const string ToyMotionStart = "Start motion";
    public const string ToyMotionStop = "Stop motion";
    public const string ToyMotionTip = "The held toy goes in and out of the nearest spot.";
    public const string ToyHoldFirst = "Hold a toy first.";
    public static readonly string[] ToyKeyModes = { "Toggle key", "Hold key" };
    public const string ToyKeyModeTip = "Toggle: press once on, once off. Hold: on while held.";
    public const string ToyPattern = "Pattern";
    public static readonly string[] ToyPatterns = { "Smooth", "Thrust", "Pound", "Tease", "Grind", "Build up", "Random" };
    public const string ToyArch = "Arch";
    public const string ToyArchTip = "How much it curves into a spot. 0: straight in.";
    public const string ToyStrokeSpeed = "Speed";
    public const string ToyShallow = "Shallow end";
    public const string ToyDeep = "Deep end";
    public const string ToyKey = "Motion";
}
