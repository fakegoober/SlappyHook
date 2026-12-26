using System.Collections.Generic;

namespace SlappyHook.Slappy;

// the sync pairs' part

/// <summary>what a pair may do without asking. Emotes and Anim: 0 allow, 1 ask, 2 deny, null for your default</summary>
public sealed record PairChoices(bool Hands, bool Leash, bool Carry, bool Kiss, bool Undress, bool Dps, bool Touch, int? Emotes = null, int? Anim = null);

/// <summary>Near is their character, 0 if not around. Code is Uid as "ABCDE-FGHJK"</summary>
public sealed record CodePair(string Uid, string Code, string Note, bool Paused, bool Online, nint Near, string? NearName, PairChoices Choices);

/// <summary>a pair found through a sync plugin. Uid is null unless paired right now</summary>
public sealed record AutoPairRow(string Ident, string Name, nint Address, bool Paused, bool Now, bool Own, PairChoices Choices, string? Uid);

/// <summary>slappy's own checks, plus NotReady when this slappy lacks something we need</summary>
public enum AddResult { Added, Empty, NotACode, OwnCode, Already, Full, NotReady }

public partial interface ISlappy
{
    /// <summary>in slappy's order</summary>
    IReadOnlyList<CodePair> CodePairs();
    /// <summary>includes paused ones and ones with their own choices</summary>
    IReadOnlyList<AutoPairRow> AutoPairs();
    /// <summary>what a new pair starts with</summary>
    PairChoices DefaultChoices { get; }
    /// <summary>false greys the buttons that change pairs</summary>
    bool CanEditPairs { get; }
    /// <summary>what this slappy lacks for changing pairs</summary>
    IReadOnlyList<string> PairMembersMissing();

    /// <summary>uid is the cleaned up code, also when it's already there</summary>
    AddResult AddPair(string text, out string uid);
    void SetPairPaused(string uid, bool paused);
    void RemovePair(string uid);
    void SetPairNote(string uid, string note);
    /// <summary>unticking hands tells them</summary>
    void SetPairChoices(string uid, PairChoices choices);
    void SetAutoPaused(string ident, string name, bool paused);
    void SetAutoChoices(string ident, string name, PairChoices choices);
    /// <summary>forgets its own choices and the pause</summary>
    void AutoUseDefaults(string ident);
}
