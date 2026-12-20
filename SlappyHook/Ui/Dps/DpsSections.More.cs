using System;
using System.Linq;
using System.Numerics;
using SlappyHook.Slappy;

namespace SlappyHook.Ui;

// the rest of slappy's sections and the tools
public static partial class DpsSections
{
    private static bool B(ISlappy s, string f, bool main = false) => s.GetSetting(f, main) is true;
    private static int I(ISlappy s, string f, bool main = false) => s.GetSetting(f, main) is { } v ? Convert.ToInt32(v) : 0;

    public const string ErectOnly = "Only for the erect penis model.";
    public const string NoPenisOn = "No penis on.";

    private static string? Erect(ISlappy s) => s.PenisMode == 0 ? null : ErectOnly;
    private static string? AnyPenis(ISlappy s) => s.PenisMode >= 0 ? null : NoPenisOn;

    private static Ctrl Cm(string label, string field, float range, string? tip = null, Func<ISlappy, string?>? when = null, string format = "%.1f cm") => new()
    {
        Kind = CtrlKind.Slider, Label = label, Field = field, Min = -range, Max = range, Format = format, Reset = 0, Tip = tip, When = when,
    };

    private static Ctrl Deg(string label, string field, float min, float max, string? tip = null, Func<ISlappy, string?>? when = null) => new()
    {
        Kind = CtrlKind.Slider, Label = label, Field = field, Min = min, Max = max, Format = "%.0f°", Tip = tip, When = when,
    };

    public static readonly string[] HardnessWords = { "Stays hard", "Soft when left alone", "Always soft" };
    public static readonly string[] SoftAfterWords =
        new[] { "Never" }.Concat(Enumerable.Range(1, 10).Select(n => n == 1 ? "After 1 climax" : $"After {n} climaxes")).ToArray();

    public static string PenisStatus(int mode) => mode switch
    {
        0 => "You have an erect penis on.",
        1 => "You have a flaccid penis on.",
        _ => "No penis on, so you don't shoot when you climax.",
    };

    public static readonly DpsSection Penis = new()
    {
        Id = "penis", SlappyIndex = 13, Name = "Penis", SlappyNew = true, Source = "OptionsWindow.cs:532",
        Words = new[] { "Penis", "Balls", "Hardness", "Soft", "Erect", "Dynamic penis", "Perma soft", "Tip", "Shots", "Drips" },
        InUse = s => s.DpsUsing(DpsLetter.P, true) || s.DpsUsing(DpsLetter.A, true),
        Controls = new[]
        {
            new Ctrl { Kind = CtrlKind.Note, Label = "Penis model", DynamicText = s => PenisStatus(s.PenisMode) },
            HaveOne("I have a penis", "IHavePenis", "IHavePussy", Words.HavePenisTip),
            new Ctrl
            {
                Kind = CtrlKind.Choice, Label = "Hardness", Field = "PenisRests", Choices = HardnessWords, Words = new[] { "Dynamic penis", "Perma soft" },
                Tip = "Changes the erect model only. Stays hard softens only after a climax, if set below. Soft, a hand taps it instead of stroking.",
                GetChoice = s => B(s, "PenisPermaSoft", true) ? 2 : B(s, "PenisRests") ? 1 : 0,
                SetChoice = (s, i) =>
                {
                    if (i == 2) { s.SetSetting("PenisPermaSoft", true, main: true); return; }
                    s.SetSetting("PenisPermaSoft", false, main: true);
                    s.SetSetting("PenisRests", i == 1);
                },
            },
            new Ctrl
            {
                Kind = CtrlKind.Choice, Label = "Goes soft after climax", Field = "PenisSoftens", Choices = SoftAfterWords, When = Erect,
                Tip = "Still stroked, it only goes half soft and firms up again 10 to 20 seconds later.",
                GetChoice = s => B(s, "PenisSoftens") ? Math.Clamp(I(s, "PenisSoftAfterCums"), 1, 10) : 0,
                SetChoice = (s, i) =>
                {
                    s.SetSetting("PenisSoftens", i > 0);
                    if (i > 0) s.SetSetting("PenisSoftAfterCums", i);
                },
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Stays hard for", Field = "PenisStaysHard", Min = 0.5f, Max = 30, Format = "%.1f min",
                Tip = "Left alone this long, it starts to go soft. A touch firms it up again.",
                When = s => Erect(s) ?? (B(s, "PenisPermaSoft", true) || !B(s, "PenisRests") ? "Choose Soft when left alone first." : null),
            },
            // slappy's /slappy soft and hard (Plugin.cs:1010)
            new Ctrl { Kind = CtrlKind.Button, Label = "Go soft", Text = "Go soft", When = Erect, Tip = "It goes soft now. A touch firms it up again.", Words = new[] { "Soft" }, Click = s => s.RunSlappy("soft") },
            new Ctrl { Kind = CtrlKind.Button, Label = "Get hard", Text = "Get hard", When = Erect, Tip = "It gets hard now.", Words = new[] { "Hard" }, Click = s => s.RunSlappy("hard") },
            new Ctrl { Kind = CtrlKind.Check, Label = "Penis physics", Field = "PenisPhysicsOn", Tip = "Swings and bounces as you move, more when soft." },
            new Ctrl { Kind = CtrlKind.Group, Label = "When soft" },
            Deg("Swing up", "PenisSwingUp", 0, 180, "How far up toward your tummy it may go.", Erect),
            Deg("Swing down", "PenisSwingDown", 0, 180, "How far down toward your legs it may go.", Erect),
            Deg("Swing sideways", "PenisSwingSides", 0, 180, "How far to your left or right it may go.", Erect),
            Cm("Position in / out", "PenisSoftOut", 5, "Moves it in toward your body or out from it.", Erect, "%.2f cm"),
            Cm("Position down / up", "PenisSoftUp", 5, null, Erect, "%.2f cm"),
            new Ctrl { Kind = CtrlKind.Group, Label = "Balls" },
            new Ctrl { Kind = CtrlKind.Check, Label = "Ball physics", Field = "BallPhysics", Tip = "They swing as you move and droop toward the ground." },
            new Ctrl { Kind = CtrlKind.Check, Label = "Balls draw up after climax", Field = "BallsShrink", Tip = "Back to normal after 3 minutes." },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Droop", Field = "BallDroop", Min = 0, Max = 100, Format = "%.0f%%", EnabledBy = "BallPhysics",
                EnabledByLabel = "Ball physics", Tip = "How far they fall toward the ground when you lie down or bend over.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Droop limit", Field = "BallDroopMost", Min = 0, Max = 120, Format = "%.0f°", EnabledBy = "BallPhysics",
                EnabledByLabel = "Ball physics", Tip = "The furthest they may go off where they normally hang.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Hang lower when soft", Field = "BallLower", Min = 0, Max = 3, Format = "%.1f cm", EnabledBy = "BallPhysics",
                EnabledByLabel = "Ball physics",
            },
            new Ctrl { Kind = CtrlKind.Group, Label = "Tip" },
            new Ctrl
            {
                Kind = CtrlKind.Check, Label = "Show where shots come out", Field = "CumShowTip", When = AnyPenis,
                Tip = "A pink dot where the shots come out, with a line the way they go. Only while this section is open.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Set the tip", Text = "Set the tip", When = AnyPenis,
                DynamicText = s => s.TipPicking ? "Click the tip on your character" : "Set the tip",
                Tip = "Click the very end of your penis on your character: drips come out there (blue dot). Esc: cancel.",
                Click = s => s.ToggleTipPicking(),
            },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Reset the tip", Text = "Reset the tip", When = AnyPenis, Tip = "Back to where Slappy puts it.",
                Click = s =>
                {
                    if (s.PenisMode == 1) s.SetSetting("PenisTipSetF", false);
                    else { s.SetSetting("PenisTip", s.DefaultPenisTip); s.SetSetting("PenisTipSet", true); }
                },
            },
            new Ctrl { Kind = CtrlKind.Group, Label = "Drips" },
            Cm("Along", "DripTipAlong", 5, "Moved from the tip (blue dot).", AnyPenis),
            Cm("Down / up", "DripTipUp", 3, null, AnyPenis),
            Cm("Left / right", "DripTipSide", 3, null, AnyPenis),
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Reset drips", Text = "Reset drips", When = AnyPenis,
                Click = s => { s.SetSetting("DripTipAlong", 1.5f); s.SetSetting("DripTipUp", -0.8f); s.SetSetting("DripTipSide", -0.2f); },
            },
            new Ctrl { Kind = CtrlKind.Group, Label = "Shots" },
            Cm("Along", "CumTipAlong{f}", 5, "Where the shots come out (pink dot), for the model you have on.", AnyPenis),
            Cm("Down / up", "CumTipUp{f}", 3, null, AnyPenis),
            Cm("Left / right", "CumTipSide{f}", 3, null, AnyPenis),
            Deg("Aim down / up", "CumTipPitch{f}", -180, 180, null, AnyPenis),
            Deg("Aim left / right", "CumTipYaw{f}", -180, 180, null, AnyPenis),
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Reset shots", Text = "Reset shots", When = AnyPenis,
                Click = s =>
                {
                    var f = s.PenisMode == 1 ? "F" : "";
                    foreach (var n in new[] { "CumTipAlong", "CumTipSide", "CumTipPitch", "CumTipYaw" }) s.SetSetting(n + f, 0f);
                    s.SetSetting("CumTipUp" + f, f == "" ? 0.5f : 0f);
                },
            },
            // slappy's Cage Setup at the end of its penis settings, hidden there while a gpose character is edited (OptionsWindow.cs:817)
            new Ctrl { Kind = CtrlKind.Group, Label = "Chastity cage", Words = new[] { "Cage", "Chastity" } },
            new Ctrl { Kind = CtrlKind.Custom, Rank = 0, Id = "cageworn", Label = "Cage worn", Custom = (d, w) => CageWornRow(d, w), MeasureCustom = (_, w) => MeasureCageWorn(w) },
            new Ctrl
            {
                Kind = CtrlKind.Check, Label = "Squirt in a cage", Field = "CageSquirt", When = CagesMine, Words = new[] { "Cage", "Squirt" },
                Tip = "Coming in a cage, it squirts from the cage's hole instead of shooting cum.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Choice, Label = "Squirt as", Field = "CageSquirtStyle", Choices = new[] { "Stream", "Splash" }, When = CagesMine,
                EnabledBy = "CageSquirt", EnabledByLabel = "Squirt in a cage", Words = new[] { "Cage", "Stream", "Splash" },
            },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = Words.SetUpCages, Text = Words.SetUpCages, Tip = Words.SetUpCagesTip, Words = new[] { "Cage", "Setup cages" },
                When = s => s.CagesHere ? CagesMine(s) : Words.MissingFeature, Click = _ => OpenSection?.Invoke("cages"),
            },
        },
    };

    private static string? CagesMine(ISlappy s) => s.PoseEditing != 0 ? Words.CagesAlwaysYours : null;

    /// <summary>which cage you wear now. its name is the player's own, so it's cut with the whole of it on hover</summary>
    private static void CageWornRow(SettingsDrawer d, float width)
    {
        var s = d.Slappy;
        if (!s.CagesHere) return;
        var worn = s.Cages()?.FirstOrDefault(c => c.Worn);
        if (worn == null)
        {
            Gui.TxtDim(Words.NoCageWorn);
            return;
        }
        var before = Words.CageWorn("");
        var at = before.IndexOf(':');
        var text = Fit.Phrase(before[..(at - 1)] + " ", worn.Name, before[at..], width, out var cut);
        Gui.TxtDim(text);
        if (cut) Gui.Tip(worn.Name);
    }

    private static void MeasureCageWorn(float width)
    {
        Fit.Check(Words.NoCageWorn, width);
        Fit.CheckWidth("cage worn, name cut", Fit.Width(Words.CageWorn("")) + Fit.Width(Fit.Ellipsis) * 4, width);
    }

    public static readonly DpsSection Dangle = new()
    {
        Id = "dangle", SlappyIndex = 11, Name = "Dangling limbs", Short = "Dangle", Source = "OptionsWindow.cs:537", Body = SectionBody.Dangle, Words = new[] { "Dangling limbs", "Loose limbs", "Dangle", "Limbs" },
    };

    public static readonly DpsSection Knot = new()
    {
        Id = "knot", SlappyIndex = 10, Name = "Knot (Experimental)", Short = "Knot", Source = "OptionsWindow.cs:505", Words = new[] { "Knot" },
        InUse = s => s.DpsUsing(DpsLetter.P, true) || s.DpsUsing(DpsLetter.A, true),
        Controls = new[]
        {
            new Ctrl
            {
                Kind = CtrlKind.Check, Label = "Knot", Field = "KnotOn",
                Tip = "Held a moment at the opening, then it pops in. Pairs see it on yours.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "From the base", Field = "KnotAtCm", Min = 0, Max = 40, Format = "%.1f cm", EnabledBy = "KnotOn",
                EnabledByLabel = "Knot", Tip = "Where the knot is on the shaft.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Pops in after", Field = "KnotGiveCm", Min = 0.5f, Max = 10, Format = "%.1f cm", EnabledBy = "KnotOn",
                EnabledByLabel = "Knot", Tip = "How much further it is pushed at the opening before it pops in.",
            },
        },
    };

    public static readonly DpsSection Climax = new()
    {
        Id = "climax", SlappyIndex = 14, Name = "Climax", SlappyNew = true, Source = "OptionsWindow.cs:510", Words = new[] { "Climax", "Heart", "Climax UI" },
        InUse = AnyDps,
        Controls = new[]
        {
            new Ctrl
            {
                Kind = CtrlKind.Check, Label = "Show the climax heart", Field = "ClimaxUi", Words = new[] { "Climax UI" },
                // while ours replaces slappy's, slappy's own is held off and this is the real one
                GetBool = s => s.ClimaxUiShown, SetBool = (s, on) => s.SetClimaxUi(on),
                Tip = "The heart button: climax, cum, clean up, and the DPS speed on its wheel. /slappy climax still shows it.",
            },
            new Ctrl { Kind = CtrlKind.Check, Label = "Hide with the game's UI", Field = "HeartHideWithUi", Main = true, Tip = "Off: it stays up when the game's UI is hidden." },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Heart size", Field = "HeartScale", Min = 50, Max = 200, Scale = 100, Format = "%.0f%%", Reset = 1,
                When = HeartOff,
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Heart opacity", Field = "HeartOpacity", Min = 10, Max = 100, Scale = 100, Format = "%.0f%%", Reset = 1,
                When = HeartOff,
            },
        },
    };

    private static string? HeartOff(ISlappy s) => s.ClimaxUiShown ? null : Words.TurnOnFirst("Show the climax heart");

    // liquids came with slappy 0.1.1514
    public static readonly DpsSection Liquids = new()
    {
        Id = "liquids", SlappyIndex = 18, Name = "Liquids", SlappyNew = true, Source = "OptionsWindow.cs:597",
        Words = new[] { "Liquids", "Milk", "Lactate", "Lactating", "Squirt", "Squirting", "Drip", "Drips", "Nipple", "Fluids" },
        Controls = new[]
        {
            new Ctrl { Kind = CtrlKind.Note, Label = "Your pairs see them within 8 m of you." },
            new Ctrl { Kind = CtrlKind.Group, Label = "Milk" },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Pick nipple spot", Text = "Pick nipple spot", Since = V1514,
                DynamicText = s => s.FluidPicking == 2 ? "Click a nipple (Esc: cancel)" : "Pick nipple spot",
                Tip = "Click one of the nipples on your character: the other gets the same spot. Not picked: the breasts' tips.",
                Click = s => s.FluidPicking = s.FluidPicking == 2 ? 0 : 2,
            },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Clear nipple spot", Text = "Clear nipple spot", Since = V1514, Tip = "Back to the breasts' tips.",
                When = s => s.GetSetting("MilkSpotSet") is true ? null : "No spot picked.", Click = s => s.SetSetting("MilkSpotSet", false),
            },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Thickness", Field = "MilkThickness", Min = 30, Max = 600, Scale = 100, Format = "%.0f%%", Reset = 1, Since = V1514, Words = new[] { "Milk thickness" } },
            new Ctrl { Kind = CtrlKind.Check, Label = "Drip during titjob", Field = "MilkDrips", Since = V1514, Tip = "Your nipples drip milk while your breasts are round a shaft." },
            new Ctrl { Kind = CtrlKind.Check, Label = "Drip during DPS", Field = "MilkDripsDps", Since = V1514, Tip = "Half a minute into any DPS with your mouth, anus, pussy or penis, your nipples drip milk till it's over." },
            new Ctrl { Kind = CtrlKind.Check, Label = "Squirt milk on climax", Field = "LactateOnClimax", Since = V1514, Tip = "Coming makes your breasts squirt milk, and the heart gets a Shoot milk button." },
            new Ctrl { Kind = CtrlKind.Group, Label = "Pussy" },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Pick pussy spot", Text = "Pick pussy spot", Since = V1514,
                DynamicText = s => s.FluidPicking == 1 ? "Click where it comes out (Esc: cancel)" : "Pick pussy spot",
                Tip = "Click on your character where it comes out. Not picked: the pussy's hole (Configure holes).",
                Click = s => s.FluidPicking = s.FluidPicking == 1 ? 0 : 1,
            },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Clear pussy spot", Text = "Clear pussy spot", Since = V1514, Tip = "Back to the pussy's hole.",
                When = s => s.GetSetting("SquirtSpotSet") is true ? null : "No spot picked.", Click = s => s.SetSetting("SquirtSpotSet", false),
            },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Thickness", Field = "SquirtThickness", Min = 30, Max = 600, Scale = 100, Format = "%.0f%%", Reset = 1, Since = V1514, Words = new[] { "Pussy liquid thickness" } },
            new Ctrl { Kind = CtrlKind.Check, Label = "Drip when fingered", Field = "PussyDrips", Since = V1514, Tip = "Fingered for half a minute, your pussy drips till the fingers are out." },
            new Ctrl { Kind = CtrlKind.Check, Label = "Squirt on climax", Field = "SquirtOnClimax", Since = V1514, Tip = "With a pussy: coming makes you squirt, a stream, or bursting round what's in it." },
            new Ctrl { Kind = CtrlKind.Group, Label = "Aim (yours, on every actor)" },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Milk up / down", Field = "MilkAim", Main = true, Min = -60, Max = 60, Format = "%.0f°", Reset = 0, Since = V1514, Words = new[] { "Aim" } },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Milk left / right", Field = "MilkAimSide", Main = true, Min = -60, Max = 60, Format = "%.0f°", Reset = 0, Since = V1514, Words = new[] { "Aim" } },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Milk strength", Field = "MilkPower", Main = true, Min = 30, Max = 250, Scale = 100, Format = "%.0f%%", Reset = 1, Since = V1514, Tip = "How hard it comes: how far it goes.", Words = new[] { "Power" } },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Pussy up / down", Field = "SquirtAim", Main = true, Min = -60, Max = 60, Format = "%.0f°", Reset = 0, Since = V1514, Words = new[] { "Aim" } },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Pussy left / right", Field = "SquirtAimSide", Main = true, Min = -60, Max = 60, Format = "%.0f°", Reset = 0, Since = V1514, Words = new[] { "Aim" } },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Pussy strength", Field = "SquirtPower", Main = true, Min = 30, Max = 250, Scale = 100, Format = "%.0f%%", Reset = 1, Since = V1514, Tip = "How hard it comes: how far it goes.", Words = new[] { "Power" } },
            new Ctrl { Kind = CtrlKind.Custom, Label = "liquid spots", Custom = (d, _) => d.Slappy.DrawFluidSpots() },
        },
    };

    public static readonly DpsSection Cum = new()
    {
        Id = "cum", SlappyIndex = 12, Name = "Cum", SlappyNew = true, Source = "OptionsWindow.cs:527",
        Words = new[] { "Cum", "Splats", "Shape", "Drops", "Droplets", "Colour", "Clean up", "Ropes", "Thickness", "Eyes" },
        InUse = AnyDps,
        Controls = new[]
        {
            new Ctrl { Kind = CtrlKind.Check, Label = "Show cum", Field = "CumOn", Main = true, Tip = "Off: no cum shown at all, yours or anyone's. Only on your screen." },
            new Ctrl { Kind = CtrlKind.Colour, Label = "Colour", Field = "CumColor", EnabledBy = "CumOn", EnabledByMain = true, EnabledByLabel = "Show cum" },
            new Ctrl
            {
                Kind = CtrlKind.Choice, Label = "Style", Field = "CumDroplets", Choices = new[] { "Ropes", "Ropes and droplets" }, EnabledBy = "CumOn",
                EnabledByMain = true, EnabledByLabel = "Show cum", Tip = "Droplets fly with the ropes.", Words = new[] { "Droplets" },
            },
            new Ctrl
            {
                Kind = CtrlKind.Choice, Label = "Shape", Field = "CumSplats", Choices = new[] { "Smooth", "Splats" }, EnabledBy = "CumOn", EnabledByMain = true,
                EnabledByLabel = "Show cum",
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Drop size", Field = "CumThickness", Min = 40, Max = 200, Scale = 100, Format = "%.0f%%", EnabledBy = "CumOn",
                EnabledByMain = true, EnabledByLabel = "Show cum", Tip = "How big the drops and drips are.", Words = new[] { "Thickness" },
            },
            new Ctrl
            {
                Kind = CtrlKind.Range, Label = "Rope thickness", Field = "CumRopeThickMin", Field2 = "CumRopeThickMax", Min = 30, Max = 100, Scale = 100,
                Format = "%.0f%%", EnabledBy = "CumOn", EnabledByMain = true, EnabledByLabel = "Show cum", Tip = "Each rope gets a thickness between these.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Amount", Field = "CumAmount", Min = 25, Max = 300, Scale = 100, Format = "%.0f%%", EnabledBy = "CumOn",
                EnabledByMain = true, EnabledByLabel = "Show cum", Tip = "How much comes out.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Range, Label = "Distance", Field = "CumDistanceMin", Field2 = "CumDistanceMax", Min = 10, Max = 150, Scale = 100,
                Format = "%.0f%%", EnabledBy = "CumOn", EnabledByMain = true, EnabledByLabel = "Show cum", Tip = "How far the shots go.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Spread", Field = "CumSpread", Min = 0, Max = 100, Scale = 100, Format = "%.0f%%", EnabledBy = "CumOn",
                EnabledByMain = true, EnabledByLabel = "Show cum", Tip = "How scattered the shots are.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Check, Label = "Eyes close when hit", Field = "CumEyeClose", EnabledBy = "CumOn", EnabledByMain = true, EnabledByLabel = "Show cum",
                Tip = "Landing on or by an eye shuts that eye.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Clean up", Text = "Clean up", Tip = "Takes away the cum that has settled.",
                When = s => s.CumKept == 0 ? "Nothing to clean up." : null, Click = s => s.CleanUpCum(),
            },
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Clean me", Text = "Clean me", Tip = "Takes the cum off you only. Clean up takes it off everyone around.",
                Click = s => s.RunSlappy("clean me"),
            },
        },
    };

    public static readonly string[] ToyPlaces = { "Each one in turn", "Pussy", "Ass", "Mouth", "Left hand", "Right hand", "Both hands" };
    private static readonly string[] ToyPositionNames = { "Pussy", "Ass", "Mouth", "Hands" };

    private static bool ToyInHands(ISlappy s) => I(s, "DpsToyHole", true) is >= 3 and <= 5;

    /// <summary>same rule as slappy's</summary>
    public static int ToyPositionPlace(ISlappy s)
    {
        var hole = I(s, "DpsToyHole", true);
        if (hole is >= 3 and <= 5) return 3;
        if (hole is >= 0 and <= 2) return hole;
        if (s.TestToyInto is >= 0 and <= 2 and var into) return into;
        return 0;
    }

    public static string ToyPositionHeading(int place) => "Position at " + ToyPositionNames[Math.Clamp(place, 0, 3)];

    public static readonly DpsSection TestToy = new()
    {
        Id = "testtoy", Name = "Test toy", Short = "Toy", Tool = true, Body = SectionBody.TestToy, Words = new[] { "Test toy", "Prop", "Offset" },
        InUse = s => s.TestToyShown,
        Controls = new[]
        {
            new Ctrl { Kind = CtrlKind.Note, Label = "Test toy settings are always yours." },
            new Ctrl
            {
                Kind = CtrlKind.Check, Label = "Show the test toy", GetBool = s => s.TestToyShown, SetBool = (s, on) => s.ShowTestToy(on),
                Tip = "A toy only you see, to try your settings on.",
            },
            new Ctrl
            {
                Kind = CtrlKind.Choice, Label = "Goes into", Field = "DpsToyHole", Main = true, Choices = ToyPlaces, Words = new[] { "Into" },
                Tip = "The hands: held up in front of you, your own hands stroking it. Only on your screen.",
                GetChoice = s => Math.Clamp(I(s, "DpsToyHole", true), -1, 5) + 1,
                SetChoice = (s, i) => s.SetSetting("DpsToyHole", i - 1, main: true),
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Strokes a minute", Field = "DpsToySpeed", Main = true, Min = 5, Max = 150,
                When = s => ToyInHands(s) ? "Hands: set in the Hands section." : null,
            },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Size", Field = "DpsToySize", Main = true, Min = 50, Max = 200, Scale = 100, Format = "%.0f%%", Reset = 1, Words = new[] { "Scale" } },
            new Ctrl { Kind = CtrlKind.Group, Label = "Position", DynamicText = s => ToyPositionHeading(ToyPositionPlace(s)), Words = new[] { "Position at Mouth", "Offset" } },
            new Ctrl { Kind = CtrlKind.Custom, Label = "Position", Custom = (d, w) => d.ToyPosition(w), MeasureCustom = (d, w) => d.MeasureToyPosition(w) },
        },
    };
}
