using System.Collections.Generic;
using System.Numerics;
using SlappyHook.Slappy;

namespace SlappyHook;

public static partial class Samples
{
    public static readonly string[] PropTabs = { "Bar", "Cafe", "Snacks", "Smokes", "More" };

    public static readonly PropShelf[] PropShelves =
    {
        new("Bar", "Glasses", new PropKind[] { new("rp_rocks", "Whiskey", true), new("rp_highball", "Highball", true), new("rp_soda", "Tall glass", true) }),
        new("Bar", "Bottles", new PropKind[] { new("rp_liqueur", "Herbal liqueur", false), new("rp_champagne", "Champagne", false) }),
        new("Cafe", "Cups", new PropKind[] { new("rp_shake", "Milkshake glass", true), new("rp_espresso", "Espresso cup", true) }),
        new("Smokes", "Cigars", new PropKind[] { new("rp_cigar", "Cigar", false), new("rp_ashtray_big", "Marble ashtray", false) }),
        new("Snacks", "Sweet", new PropKind[] { new("rp_lolly", "Lollipop", false), new("rp_chocolate", "Chocolate bar", false) }),
        new("Smokes", "They burn down", new PropKind[] { new("rp_burn_cigarette", "Burning cigarette", false), new("rp_burn_cigar", "Burning cigar", false) }),
        new("Smokes", "Smoking", new PropKind[] { new("rp_cigarette", "Cigarette", false), new("rp_pack", "Cigarette pack", false) }),
        new("More", "Stage and camera", new PropKind[] { new("rp_pressmic", "News mic", false), new("rp_newscam", "News camera", false) }),
    };

    public static readonly HeldProp[] PropsHeld =
    {
        new(1, "rp_highball", "Highball")
        {
            Kind = "drink", Uses = new PropUse[] { new("Finish", "Drink", "") }, CanPutDown = true, Fill = 0.65f, Capacity = 250, Strength = 0.125f, StrengthName = "Medium", Wakes = 0.4f, Colour = new Vector3(6, 4, 1) / 10,
            Breakable = true, Poses = new PropPose[] { new(0, "Normal", "The hand round it."), new(1, "From the top", "By its rim, from over it."), new(2, "At your side", "By its rim, the arm hanging down.") },
            Fizzy = true, Open = true, Tops = new PropTop[] { new(2048, "Ice", true), new(2, "Whipped cream", false), new(64, "On the rim", true) },
        },
        new(2, "rp_cigarette", "Cigarette")
        {
            Kind = "smoke", Uses = new PropUse[] { new("Puff", "Puff", "A drag, then breathed out."), new("ToLips", "To lips", ""), new("Tap", "Tap ash", ""), new("StubOut", "Stub out", "") },
            Lit = true, CanPutDown = true, Auto = true, Pose = 1, Lips = 0.4f, Lipping = true, Burns = true,
        },
        new(3, "rp_pistol", "Pistol")
        {
            Kind = "pistol", CanPutDown = true, Pose = 2,
            Poses = new PropPose[] { new(0, "Down", "By your side."), new(1, "Up", "By your shoulder, pointing up."), new(2, "At the chest", "Held in front of you, pointing up."), new(3, "Ahead", "Arm out in front of you.") },
            Paint = new PropPaint(new[] { "Top", "Bottom", "Small parts", "Glitter" }, "f0559f1c1b20f0559fffd9ec", "1f1e242624291514174a4954",
                new[] { ("Pink top, black bottom", "f0559f1c1b20f0559fffd9ec"), ("Baby pink", "f7b3cffbd3e2f3f0f2ffffff"), ("Baby blue", "7db4eac7dff62a3340f0f8ff") }),
        },
    };

    public static readonly PropForThem[] PropForThem =
    {
        new("Give to Alexandrine", "Held out to them till they take it.", false, () => { }), new("Pour for Alexandrine", "Into the glass they hold.", true, () => { }),
    };

    public static readonly PropDrink[] PropDrinks = { new("mojito", "Mojito", "Cocktails"), new("latte", "Latte", "Coffee") };

    public static readonly (string Shelf, IReadOnlyList<(string Id, string Name)> Things)[] PropThings = { ("Spirits", new[] { ("vodka", "Vodka"), ("gin", "Gin") }) };

    public static readonly (string Name, Vector3 Colour)[] PropColours = { ("Water", new Vector3(8, 9, 9) / 10), ("Whisky", new Vector3(6, 4, 1) / 10) };
}
