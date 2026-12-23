namespace SlappyHook.Slappy;

// pair emote invitations (PairEmotes.cs, 0.1.1700). the default is the plain setting PairEmotes, a pair's own is PairChoices.Emotes
public partial interface ISlappy
{
    /// <summary>false on a slappy without the permission</summary>
    bool HasPairEmotes { get; }
    /// <summary>your default: 0 allow, 1 ask, 2 deny</summary>
    int PairEmotes { get; }
}
