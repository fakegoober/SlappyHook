namespace SlappyHook.Ui;

// the face and signs windows
public static partial class Words
{
    public const string FaceTitle = "Face";
    public const string FaceNone = "None";
    public const string FaceMissing = "This Slappy version has no idle faces.";
    public const string FaceAbout = "A face worn outside a DPS. Pairs near you see it too.";
    public const string FaceStyleTip = "The face you wear when no DPS is going on.";
    public const string FaceStrength = "Strength";
    public const string FaceStrengthTip = "Above 100% exaggerates the expression and may clip.";
    public const string FaceTongueLift = "Tongue up / down";
    public const string FaceTongueLiftTip = "Tips the tongue up or down.";
    public const string FaceTongueOut = "Tongue out";
    public const string FaceTongueOutTip = "Opens the mouth, also on closed-lip expressions.";
    public const string FaceStop = "Stop";
    public const string FaceStopTip = "Takes the face off and puts its settings back.";
    public const string FaceDrool = "Drool";
    public const string FaceDroolTip = "Drips off your lips, and off the tongue's tip with the tongue out.";
    public const string FaceClickIt = "Click it on you";
    public const string FaceDroolLala = "No drool on Lalafell.";
    public static string FaceLips(int lips) => lips switch
    {
        1 => "Shows teeth with the jaw closed.",
        2 => "This expression parts the lips.",
        _ => "Closed lips unless Tongue out is on.",
    };

    public const string SignsTitle = "Signs";
    public const string SignsAbout = "Raise a hand and make a sign. Free hands only. Pairs near you see it.";
    public const string SignsPhoneUp = "Paused while the phone is up.";
    public const string SignsHands = "Hands";
    public static readonly string[] SignHands = { "Left", "Right", "Both" };
    public const string SignsAnimate = "Animate";
    public const string SignsAnimateTip = "The sign moves a little: waves, pumps, strokes.";
    public const string SignsOneHand = "One hand";
    public const string SignsTwoHands = "Two hands";
    public const string SignsSuggestive = "Suggestive";
    public const string SignsFace = "Matching face";
    public const string SignsFaceTip = "Match the expression to the sign. Lower your hands to return to your idle face.";
    public const string SignsTongue = "Tongue out";
    public const string SignsPosition = "Position";
    public const string SignsEdit = "Edit with handles";
    public const string SignsEditTip = "Opens Slappy's own Signs window, where handles on your hand and elbow move it. Kept for each sign and hand.";
    public const string SignsEdited = "Edited";
    public const string SignsAsItComes = "As it comes";
    public const string SignsReset = "Reset position";
    public const string SignsResetTip = "Back to where the sign puts the hand.";
    public const string SignsStop = "Stop";
    public const string SignsStopTip = "Lowers the hands and puts the position back.";
    public const string SignsLower = "Lower hands";
    public const string SignsLowerTip = "Puts the hands down.";
    public const string SignsMissing = "This Slappy version has no hand signs.";
    public static string SignTip(int kind) => kind switch
    {
        14 => "Both hands. The right index slides through a loop on the left.",
        15 => "A loose grip moving back and forth in front of the lips.",
        16 => "Rest a fingertip on the lower lip.",
        17 => "Frame the lips with two fingers.",
        _ => "",
    };
}
