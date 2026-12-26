using System.Collections.Generic;

namespace SlappyHook.Slappy;

/// <summary>a stat that can be your title. Text is what it says, Usual what slappy has for it</summary>
public sealed record TitleStat(int Index, string Key, string Name, bool Adult, bool On, string Text, string Usual, int Count);

// your stats as your title, by the honorific plugin (HonorificTitle.cs, 0.1.1933)
public partial interface ISlappy
{
    IReadOnlyList<TitleStat> TitleStats { get; }
    /// <summary>show: also right now, so you see what it looks like</summary>
    void SetTitleStat(TitleStat stat, bool on, bool show = true);
    /// <summary>while typing, not saved yet. null is slappy's own</summary>
    void TypeTitle(TitleStat stat, string? text);
    void SaveTitles();
    /// <summary>the title with the number in it, or what's wrong with it</summary>
    (string Text, string Problem) TitleOf(string typed, int count);
    /// <summary>the first is two colours of your own</summary>
    string[] TitleGradients { get; }
    string[] TitleMotions { get; }
}
