using System.Collections.Generic;

namespace SlappyHook.Slappy;

/// <summary>a line over your name. Fits: slappy keeps some off lalafells</summary>
public sealed record NameStatus(int Id, string Name, bool Adult, bool Fits);

// a status over your name (CharacterStatus.cs, 0.1.1933)
public partial interface ISlappy
{
    bool HasNameStatus { get; }
    /// <summary>in slappy's order</summary>
    IReadOnlyList<NameStatus> NameStatuses { get; }
    /// <summary>0 is none. not saved: gone after a relog</summary>
    int NameStatusOn { get; }
    void SetNameStatus(int id);
}
