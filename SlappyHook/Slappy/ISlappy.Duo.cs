using System.Collections.Generic;

namespace SlappyHook.Slappy;

/// <summary>one pair emote, by slappy's id</summary>
public sealed record DuoEmote(int Id, string Name);

/// <summary>who a pair emote is with: a pair, or one of your actors for a preview only you see</summary>
public sealed record DuoPerson(string Name, bool Actor, object Handle);

public enum DuoStep { Waiting, Joined, Playing }

/// <summary>the pair emote going on. count: seconds until the throw, 0 when it's not counting. won: null without a result, 0 draw, 1 won, 2 lost</summary>
public sealed record DuoPlay(int Kind, string Name, DuoStep Step, string With, bool Preview, int Count = 0, int? Won = null, bool Pinned = false);

// pair emotes (PairEmotes.cs, 0.1.1700). who may ask you is in ISlappy.PairEmotes.cs
public partial interface ISlappy
{
    bool HasDuos { get; }
    /// <summary>without the ones slappy only shows its developer</summary>
    IReadOnlyList<DuoEmote> DuoEmotes();
    /// <summary>your actors, then the pairs within 2 m</summary>
    IReadOnlyList<DuoPerson> DuoPeople();
    /// <summary>slappy's pick, shared with its own window: your target until you pick someone</summary>
    DuoPerson? DuoWith();
    void PickDuo(DuoPerson who);
    /// <summary>why none can start right now, null if one can</summary>
    string? DuoWhyNot(DuoPerson? who);
    /// <summary>the throw in rock paper scissors, also when you're invited: 0 random, 1 rock, 2 paper, 3 scissors</summary>
    int DuoThrow { get; set; }
    /// <summary>null with none going on</summary>
    DuoPlay? Duo();
    /// <summary>how the last one ended, in slappy's words</summary>
    string DuoNote { get; }
    /// <summary>invites a pair, or plays the preview with an actor</summary>
    void StartDuo(int kind, DuoPerson who);
    /// <summary>also takes back an invitation</summary>
    void StopDuo();
}
