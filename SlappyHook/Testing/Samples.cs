using System;
using System.Collections.Generic;
using System.Linq;
using SlappyHook.Slappy;
using SlappyHook.Ui;

namespace SlappyHook;

/// <summary>made up states for the windows, used by the self test and debug mode. none of it goes to slappy</summary>
public static partial class Samples
{
    public static Person P(int i, bool longName) =>
        new(1000 + i, longName ? "Alexandrine Delacroix" : new[] { "Alice Lastname", "Bob Lastname", "Dana Lastname", "Emil Lastname", "Fay Lastname", "Gus Lastname" }[i % 6]);

    public static LeashPlace L(int i, int side, int slot, bool balloon = false, bool asking = false, bool longName = false, float length = 0.7f, bool moved = false) =>
        new(P(i, longName), side, slot, balloon, length, asking, moved, new LeashLook(balloon ? "retract" : "chain", "steel", null));

    public sealed record LeashSample(string Name, string What, IReadOnlyList<LeashPlace> Places, bool InHand = false, int Walk = 0, bool Gpose = false);

    public static readonly LeashSample[] Leash =
    {
        new("Empty", "Leash: nothing in your hand", Array.Empty<LeashPlace>()),
        new("In hand", "Leash: leash in your hand", Array.Empty<LeashPlace>(), InHand: true),
        new("Asking", "Leash: asking", new[] { L(0, 0, 0, asking: true, longName: true) }),
        new("One", "Leash: one, long name", new[] { L(0, 0, 0, longName: true, moved: true) }),
        new("Two", "Leash: two, mixed lengths", new[] { L(0, 0, 0, length: 0.55f), L(1, 0, 1, length: 0.8f) }),
        new("Full", "Leash: six, mixed kinds, long names",
            Enumerable.Range(0, 6).Select(i => L(i, i / 3, i % 3, balloon: i == 4, longName: i % 2 == 0)).ToArray()),
        new("Balloon", "Leash: balloon selected", new[] { L(0, 1, 1, balloon: true, longName: true) }),
        new("Balloon asking", "Leash: balloon asking", new[] { L(0, 1, 1, balloon: true, asking: true, longName: true) }),
        new("Walking Free", "Leash: two, walking Free (How far from you greyed)", new[] { L(0, 0, 0), L(1, 1, 0) }, Walk: 2),
        new("GPose", "Leash: GPose, leashes between characters", Array.Empty<LeashPlace>(), Gpose: true),
    };

    public static int LeashIndex(string name) => Array.FindIndex(Leash, s => s.Name == name);

    public sealed record CarrySample(string Name, string What, IReadOnlyList<CarryPlace> Places);

    public static readonly CarrySample[] Carry =
    {
        new("Empty", "Carry: nobody", Array.Empty<CarryPlace>()),
        new("One", "Carry: one, long name", new[] { new CarryPlace(P(0, true), 0, 0, false) }),
        new("Asking", "Carry: asking, long name", new[] { new CarryPlace(P(0, true), 0, 0, true) }),
        new("Full", "Carry: four, long names, longest style", Enumerable.Range(0, 4).Select(i => new CarryPlace(P(i, true), i, 11, false)).ToArray()),
    };

    private static HandPlace H(int side, int who, bool mine = true, bool asking = false, bool facing = false, bool both = false, bool paused = false) =>
        new(side, P(who, true), mine, asking, facing, facing ? 0 : 1, paused, both);

    public sealed record HoldSample(string Name, string What, HandPlace?[] Hands);

    public static readonly HoldSample[] Hold =
    {
        new("Empty", "Hold hands: nobody", new HandPlace?[2]),
        new("One", "Hold hands: one, long name", new HandPlace?[] { H(0, 0), null }),
        new("Two", "Hold hands: two people", new HandPlace?[] { H(0, 0), H(1, 1) }),
        new("Face to face", "Hold hands: face to face", new HandPlace?[] { H(0, 0, facing: true, both: true), H(1, 0, facing: true, both: true) }),
        new("Holds yours", "Hold hands: Alice holds your hand", new HandPlace?[] { H(0, 0, mine: false), null }),
        new("Paused", "Hold hands: paused", new HandPlace?[] { null, H(1, 0, paused: true) }),
        new("Asking", "Hold hands: asking", new HandPlace?[] { H(0, 0, asking: true), null }),
    };

    public static List<(string Name, SyncView.TestState State)> Sync()
    {
        var connected = new SyncInfo(SyncState.Connected, "12,345 online", 1, 0, "Connected");
        var found = new[] { "Lightless" };
        var d = new PairChoices(false, false, false, false, false, false, true);
        var own = d with { Hands = true, Kiss = true, Emotes = 2, Anim = 0 };
        var few = new List<CodePair>
        {
            new("ALXAN2DR7E", "ALXAN-2DR7E", "", false, true, 1001, "Alexandrine Delacroix", own),
            new("B9MNFQW2RT", "B9MNF-QW2RT", "Raid static, Tuesdays and Thursdays after nine", false, true, 0, null, d),
            new("CL4RAZ8KPV", "CL4RA-Z8KPV", "", false, false, 0, null, d),
            new("FN8TR2WQXH", "FN8TR-2WQXH", "Fenn from the Discord", false, false, 0, null, d),
        };
        var many = few.Concat(Enumerable.Range(0, 14).Select(i => new CodePair($"G{i:00}HJK2WEX", $"G{i:00}HJ-K2WEX", i % 3 == 0 ? "From the Discord, met at the Gold Saucer" : "",
            i % 5 == 0, i % 4 == 1, i % 4 == 3 ? 2000 + i : 0, i % 4 == 3 ? "Wilhelmina-Rosalind Vanderbilt" : null, i % 2 == 0 ? own : d))).ToList();
        var auto = new List<AutoPairRow>
        {
            new("a1", "Dorian Vale", 3001, false, true, false, d, "DRVAL2WEXK"),
            new("a2", "Elowen Brightwater-Nightingale", 0, false, false, true, own, null),
            new("a3", "Kestrel Fane", 0, true, false, false, d, null),
        };
        var none = new List<CodePair>();
        var noAuto = new List<AutoPairRow>();
        const string code = "KX7PQ-M3WZA";
        return new()
        {
            ("No pairs", new(connected with { PairsNear = 0 }, code, none, noAuto, found)),
            ("A few pairs", new(connected, code, few, auto, found)),
            ("Many pairs", new(connected, code, many, auto, new[] { "Lightless", "Snowcloak" })),
            ("Code copied", new(connected, code, few, auto, found, Copied: true)),
            ("Add error", new(connected, code, few, auto, found, Message: (AddResult.NotACode, null), Typed: "abc")),
            ("Added", new(connected, code, few, auto, found, Message: (AddResult.Added, null))),
            ("Already a pair", new(connected, code, few, auto, found, Message: (AddResult.Already, "Alexandrine"))),
            ("Widest code", new(connected, "WMWMW-WMWMW", few, auto, found)),
            ("Can't connect", new(new SyncInfo(SyncState.CantConnect, null, 0, 59, ""), null, few, noAuto, found)),
            ("Connecting", new(new SyncInfo(SyncState.Connecting, null, 0, 0, ""), null, few, noAuto, Array.Empty<string>())),
            ("Sync off", new(new SyncInfo(SyncState.Off, null, 0, 0, ""), null, few, noAuto, found)),
        };
    }
}
