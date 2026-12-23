namespace SlappyHook.Ui;

// the pair emotes page of the signs window
public static partial class Words
{
    public static readonly string[] SignPages = { "Signs", "Pair emotes" };
    public static readonly string[] SignPageTips = { "Signs you make on your own.", "Emotes you do together with a pair." };
    public const string DuoMissing = "This Slappy version has no pair emotes.";
    public const string DuoAbout = "Do an emote together. A pair gets an invitation first, an actor joins right away.";
    public const string DuoPick = "Choose a pair or actor";
    public const string DuoNobody = "No pair within 2 m, no actors.";
    public const string DuoWho = "With";
    public static string DuoActor(string name) => $"Actor: {name}";
    public const string DuoActorOnly = "Only on your screen, no invitation.";
    public const string DuoFace = "Face each other within arm's reach.";
    public const string DuoSlappyOff = "Slappy is switched off.";
    public const string DuoPhoneUp = "Put the phone away first.";
    public const string DuoFighting = "Not during a fight.";
    public const string DuoHandsFull = "Free your hands first.";
    public const string DuoPickFirst = "Choose who to do it with first.";
    public static string DuoOffer(string who) => $"{who} invites you. Answer Slappy's question first.";
    public static string DuoOfferHands(string who) => $"{who} invites you. Free your hands to answer.";
    public const string DuoEmotesHead = "Pair emotes";
    public const string DuoThrowHead = "Throw in Rock Paper Scissors";
    public static readonly string[] DuoThrows = { "Random", "Rock", "Paper", "Scissors" };
    public const string DuoThrowTip = "For Rock Paper Scissors. Pick it before you start.";
    public const string DuoMatchFaceTip = "Your face matches the emote while it plays. When you're invited, it counts from the moment you join.";
    public const string DuoInvites = "When you're invited";
    public const string DuoStop = "Stop";
    public const string DuoStopTip = "Ends the emote for both of you.";
    public const string DuoCancelTip = "Takes the invitation back.";
    public const string DuoStatusHead = "Now";
    public const string DuoNothing = "Nothing going on.";
    public static string DuoEmoteTip(string name) => name switch
    {
        "Mirror" => "They copy the signs you make.",
        "Rock Paper Scissors" => DuoThrowTip,
        _ => "",
    };
    /// <summary>what's going on, in one line</summary>
    public static string DuoStatus(Slappy.DuoPlay p) => p.Step switch
    {
        Slappy.DuoStep.Waiting => $"{p.Name}: waiting for {p.With} to join.",
        Slappy.DuoStep.Joined => $"{p.Name}: you joined {p.With}, starting soon.",
        _ => p.Count > 0 ? $"Throw in {p.Count}"
            : p.Won is { } won ? (p.Pinned ? "Pinned! " : "") + (won == 0 ? "Draw." : won == 1 ? "You win!" : "You lose.")
            : p.Preview ? $"{p.Name}: preview with {p.With}." : $"{p.Name} with {p.With}.",
    };
}
