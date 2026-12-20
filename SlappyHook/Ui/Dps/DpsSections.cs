using System;
using System.Collections.Generic;
using System.Linq;
using SlappyHook.Slappy;

namespace SlappyHook.Ui;

public enum CtrlKind
{
    /// <summary>two per row when there are several</summary>
    Check,
    Slider,
    /// <summary>checkbox in the label column, slider on the right</summary>
    Tick,
    /// <summary>two sliders, kept Gap apart</summary>
    Range,
    /// <summary>one of slappy's lists of names</summary>
    Combo,
    /// <summary>which hand the rest is about ("{h}" in the paths)</summary>
    HandPick,
    Group,
    /// <summary>the female or male list, whichever is in use</summary>
    MoanVoice,
    /// <summary>drawn by its type</summary>
    Unknown,
    /// <summary>fixed words, for an int, a bool or Get/SetChoice</summary>
    Choice,
    /// <summary>checkbox, slider and dropdown in one row</summary>
    TickCombo,
    /// <summary>several in a row wrap</summary>
    Button,
    Note,
    Colour,
    /// <summary>draws itself, measured by MeasureCustom</summary>
    Custom,
}

/// <summary>
/// one control in the settings. the search and the "new" marks read these too. values are in slappy's
/// units, shown times <see cref="Scale"/>
/// </summary>
public sealed class Ctrl
{
    /// <summary>not shown at all with 18+ off</summary>
    public bool Adult { get; init; }
    /// <summary>place in its group, before the usual order</summary>
    public int? Rank { get; init; }
    public bool MainSwitch { get; init; }
    public CtrlKind Kind { get; init; }
    public string Label { get; init; } = "";
    public string? Tip { get; init; }
    /// <summary>path in slappy's settings, like "JiggleOn[3]"</summary>
    public string? Field { get; init; }
    /// <summary>the tick's amount, the range's other end, or the male voice</summary>
    public string? Field2 { get; init; }
    public float Min { get; init; }
    public float Max { get; init; }
    public float Scale { get; init; } = 1;
    /// <summary>least room between from and to</summary>
    public float Gap { get; init; }
    public string Format { get; init; } = "%.0f";
    /// <summary>right click goes back to this</summary>
    public float? Reset { get; init; }
    /// <summary>slappy's list of names</summary>
    public string? Options { get; init; }
    /// <summary>your own settings, even while editing a gpose character</summary>
    public bool Main { get; init; }
    /// <summary>needs this slappy version</summary>
    public string? Since { get; init; }
    /// <summary>a version that widened the range</summary>
    public (string Since, float Min, float Max)? Wider { get; init; }
    /// <summary>greyed unless this field is on</summary>
    public string? EnabledBy { get; init; }
    public string? EnabledByLabel { get; init; }
    /// <summary>more words to find it by, like slappy's own name for it</summary>
    public string[] Words { get; init; } = Array.Empty<string>();
    public Func<ISlappy, bool>? InUse { get; init; }
    public Type? UnknownType { get; init; }

    // ticked while the field is false
    public bool Invert { get; init; }
    /// <summary>why it's greyed, null if it isn't</summary>
    public Func<ISlappy, string?>? When { get; init; }
    /// <summary><see cref="EnabledBy"/> is in your own settings, even if this control isn't</summary>
    public bool EnabledByMain { get; init; }
    public string[]? Choices { get; init; }
    /// <summary>a dropdown even with two options</summary>
    public bool Dropdown { get; init; }
    /// <summary>shown when no option fits, else "Mixed"</summary>
    public string? NoneText { get; init; }
    public Func<ISlappy, int>? GetChoice { get; init; }
    public Action<ISlappy, int>? SetChoice { get; init; }
    /// <summary>uses slappy's own calls instead of the field</summary>
    public Func<ISlappy, bool>? GetBool { get; init; }
    /// <summary>for our own settings</summary>
    public Func<float>? GetFloat { get; init; }
    public Action<float>? SetFloat { get; init; }
    public Action<ISlappy, bool>? SetBool { get; init; }
    public string? Field3 { get; init; }
    public string? Text { get; init; }
    public Func<ISlappy, string>? DynamicText { get; init; }
    public Action<ISlappy>? Click { get; init; }
    public bool Danger { get; init; }
    public Action<SettingsDrawer, float>? Custom { get; init; }
    public Action<SettingsDrawer, float>? MeasureCustom { get; init; }
    /// <summary>for the self test</summary>
    public IEnumerable<string> AllTexts => (Choices ?? Array.Empty<string>()).Concat(Text != null ? new[] { Text } : Array.Empty<string>());

    /// <summary>unique within its section</summary>
    /// <summary>for controls that share a label and have no field</summary>
    public string? Id { get; init; }

    public string Key => Id ?? Field ?? Label;
}

public enum SectionBody { Controls, Fallback, ConfigureHoles, TestToy, NewFromSlappy, Dangle, Gpose, GposeGrab }

public sealed class DpsSection
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    /// <summary>one word for the lists, the whole name shows on hover</summary>
    public string? Short { get; init; }
    public string? Since { get; init; }
    public bool Tool { get; init; }
    /// <summary>slappy tags it as new, so it's new here until opened</summary>
    public bool SlappyNew { get; init; }
    /// <summary>where slappy draws it</summary>
    public string? Source { get; init; }
    public bool GposeOnly { get; init; }
    /// <summary>slappy's own number for it, for its section reset (DpsReset.cs:102)</summary>
    public int? SlappyIndex { get; init; }
    /// <summary>not 18+, so also shown with 18+ off</summary>
    public bool Sfw { get; init; }
    public SectionBody Body { get; init; } = SectionBody.Controls;
    public string[] Words { get; init; } = Array.Empty<string>();
    public Ctrl[] Controls { get; set; } = Array.Empty<Ctrl>();
    public Func<ISlappy, bool> InUse { get; init; } = _ => false;
}

/// <summary>slappy's sections, names and order, with the controls each has there</summary>
public static partial class DpsSections
{
    public const string V1356 = "0.1.1356";
    public const string V1385 = "0.1.1385";
    public const string V1514 = "0.1.1514";
    public const string V1519 = "0.1.1519";

    private static bool Any(ISlappy s, DpsLetter l) => s.DpsUsing(l, true) || s.DpsUsing(l, false);

    private static bool AnyDps(ISlappy s) => Enum.GetValues<DpsLetter>().Any(l => Any(s, l));

    private static Ctrl Percent(string label, string field, float max, string? tip = null, float? reset = null, string? enabledBy = null,
        string? enabledByLabel = null) => new()
    {
        Kind = CtrlKind.Slider, Label = label, Field = field, Min = 0, Max = max, Scale = 100, Format = "%.0f%%", Tip = tip, Reset = reset,
        EnabledBy = enabledBy, EnabledByLabel = enabledByLabel,
    };

    private static Ctrl TickPercent(string label, string on, string amount, float max, string? tip = null, string[]? words = null) => new()
    {
        Kind = CtrlKind.Tick, Label = label, Field = on, Field2 = amount, Min = 0, Max = max, Scale = 100, Format = "%.0f%%", Tip = tip,
        Words = words ?? Array.Empty<string>(),
    };

    private static Ctrl HeardWithin(string label, string field, float otherwise, string tipBefore = "") => new()
    {
        Kind = CtrlKind.Slider, Label = label, Field = field, Min = 0.5f, Max = 40f, Format = "%.1f m", Reset = otherwise, Main = true,
        Since = V1385, Tip = tipBefore + "Heard up to this far from the camera. Only for you.", Words = new[] { "Heard within", "distance" },
    };

    private static Ctrl SoundRow(string label, string on, string volume, string tip) => new()
    {
        Kind = CtrlKind.Tick, Label = label, Field = on, Field2 = volume, Min = 0, Max = 200, Scale = 100, Format = "%.0f%%", Since = V1385,
        Tip = tip, Words = new[] { "sound", "volume" },
    };

    private static Ctrl HandOffset(string label, string field, float range, string? tip = null) => new()
    {
        Kind = CtrlKind.Slider, Label = label, Field = "HandStrokes[{h}]." + field, Min = -range, Max = range, Scale = 100,
        Format = "%.1f cm", Reset = 0, Tip = tip,
    };

    public static readonly DpsSection Hands = new()
    {
        Id = "hands", SlappyIndex = 0, Name = "Hands", Source = "HandDps.cs:582", Words = new[] { "Hands", "Fingering", "Stroking", "Handjob", "L Hand", "R Hand" },
        InUse = s => Any(s, DpsLetter.L) || Any(s, DpsLetter.R),
        Controls = new[]
        {
            new Ctrl { Kind = CtrlKind.HandPick, Label = "Hand", Tip = "Each hand has its own settings." },
            new Ctrl { Kind = CtrlKind.Slider, Label = "Strokes a minute", Field = "HandStrokes[{h}].Speed", Min = 10, Max = 240, Words = new[] { "Speed" } },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Stroke length / depth", Field = "HandStrokes[{h}].Amount", Min = 10, Max = 100, Scale = 100,
                Format = "%.0f%%", Words = new[] { "Amount" },
                Tip = "On a penis: how much of it each stroke takes. On a pussy: from rubbing (low) to fingers inside (high).",
            },
            new Ctrl { Kind = CtrlKind.Group, Label = "Fingering" },
            HandOffset("Right / left", "FingerLeft", 5, "Toward their right or their left."),
            HandOffset("Down / up", "FingerHigh", 5, "Down toward their feet, or up their body."),
            HandOffset("Back / front", "FingerForward", 5, "Toward their back or their front."),
            new Ctrl { Kind = CtrlKind.Group, Label = "Stroking" },
            new Ctrl { Kind = CtrlKind.Combo, Label = "Grip from", Field = "HandStrokes[{h}].From", Options = "HandStrokeFroms", Tip = "Where your hand holds it." },
            new Ctrl { Kind = CtrlKind.Combo, Label = "Thumb toward", Field = "HandStrokes[{h}].Thumb", Options = "HandThumbWays" },
            HandOffset("Left / right", "Left", 10),
            HandOffset("Up / down", "Up", 10),
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Grip narrower / wider", Field = "HandStrokes[{h}].Thick", Min = -2, Max = 4, Scale = 100,
                Format = "%+.1f cm", Reset = 0, Tip = "Holds it as if it were thinner or thicker.", Words = new[] { "Thickness" },
            },
        },
    };

    /// <summary>also on the sound page</summary>
    public static readonly Ctrl[] SoundDistances =
    {
        HeardWithin("Impacts", "PlapFar", 16),
        HeardWithin("Moans", "MoanFar", 13),
        HeardWithin("Sucks and licks", "MouthFar", 10),
        HeardWithin("Stroking", "SndStrokeFar", 8),
        HeardWithin("Fingering", "SndFingerFar", 5),
        HeardWithin("Titjob", "SndTitsFar", 5),
        HeardWithin("Wet holes", "SndSquelchFar", 3),
        HeardWithin("Cum", "SndThrobFar", 10),
    };

    // slappy's six sounds, then its three groups, then room echo
    public static readonly DpsSection Sounds = new()
    {
        Id = "sounds", SlappyIndex = 17, Name = "Sounds", SlappyNew = true, Source = "OptionsWindow.cs:344",
        Words = new[] { "Sounds", "Plap", "Plap impact sounds", "Impact sounds", "Moans", "Voice", "Heard within", "Wet holes", "Heartbeat", "Sucks", "Gags", "Room echo" },
        InUse = AnyDps,
        Controls = new[]
        {
            SoundRow("Stroking", "SndStrokeOn", "SndStrokeVolume", "A hand stroking a penis, each stroke."),
            SoundRow("Fingering", "SndFingerOn", "SndFingerVolume", "Fingers pushing in, each push."),
            SoundRow("Titjob", "SndTitsOn", "SndTitsVolume", "A penis between breasts, each stroke."),
            SoundRow("Wet holes", "SndSquelchOn", "SndSquelchVolume", "Squelches as it pulls back, louder the wetter it gets."),
            SoundRow("Cum", "SndThrobOn", "SndThrobVolume", "Each throb while coming."),
            SoundRow("Heartbeat", "SndHeartOn", "SndHeartVolume", "Your heartbeat through a climax you start. Only you hear it."),
            new Ctrl
            {
                Kind = CtrlKind.Check, Label = "Room echo", Field = "RoomEcho",
                Tip = "Your impact sounds get a little echo and sound duller further off. Everyone hears them so.",
            },
            new Ctrl { Kind = CtrlKind.Group, Label = "Heard within" },
            HeardWithin("Stroking", "SndStrokeFar", 8),
            HeardWithin("Fingering", "SndFingerFar", 5),
            HeardWithin("Titjob", "SndTitsFar", 5),
            HeardWithin("Wet holes", "SndSquelchFar", 3),
            HeardWithin("Cum", "SndThrobFar", 10),
            new Ctrl { Kind = CtrlKind.Group, Label = "Plap impact sounds" },
            TickPercent("Impact sounds", "PlapOn", "PlapBoost", 200, "They sound from the one being entered, as loud as they set it.", new[] { "Plap" }),
            new Ctrl { Kind = CtrlKind.Combo, Label = "Impact sound", Field = "PlapSound", Options = "PlapNames", EnabledBy = "PlapOn", EnabledByLabel = "Impact sounds" },
            HeardWithin("Heard within", "PlapFar", 16),
            new Ctrl { Kind = CtrlKind.Group, Label = "Moans" },
            TickPercent("Moans", "MoanOn", "MoanVolume", 200, "Your own moans in a DPS, now and then and more with each thrust. Pairs hear them."),
            new Ctrl { Kind = CtrlKind.Combo, Label = "Voice set", Field = "MoanGender", Options = "MoanGenderNames", EnabledBy = "MoanOn", EnabledByLabel = "Moans" },
            new Ctrl { Kind = CtrlKind.MoanVoice, Label = "Voice", Field = "MoanVoice", Field2 = "MoanVoiceMale", EnabledBy = "MoanOn", EnabledByLabel = "Moans", Tip = "Picking one plays a moan in it.", Words = new[] { "Hear one" } },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "How often", Field = "MoanRate", Min = 10, Max = 200, Scale = 100, Format = "%.0f%%",
                EnabledBy = "MoanOn", EnabledByLabel = "Moans", Tip = "Higher: moans come more often.",
            },
            HeardWithin("Heard within", "MoanFar", 13),
            new Ctrl { Kind = CtrlKind.Group, Label = "Blowjob sucks and gags" },
            TickPercent("Sucks", "BjSucks", "BjVolume", 200),
            new Ctrl { Kind = CtrlKind.Combo, Label = "Suck sound", Field = "BjSuckSound", Options = "BjSuckNames", EnabledBy = "BjSucks", EnabledByLabel = "Sucks" },
            TickPercent("Gags", "BjGags", "BjGagVolume", 200),
            new Ctrl { Kind = CtrlKind.Combo, Label = "Gag sound", Field = "BjGagSound", Options = "BjGagNames", EnabledBy = "BjGags", EnabledByLabel = "Gags" },
            HeardWithin("Heard within", "MouthFar", 10, "Licks too. "),
        },
    };

    private static Ctrl JiggleRow(string label, int i) => new()
    {
        Kind = CtrlKind.TickCombo, Label = label, Field = $"JiggleOn[{i}]", Field2 = $"JiggleStrength[{i}]", Field3 = $"JigglePartStyle[{i}]",
        Options = "JiggleStyleNames", Min = 0, Max = 300, Scale = 100, Format = "%.0f%%", Words = new[] { "Style" },
    };

    public const string Mixed = "Mixed";

    public static readonly DpsSection Jiggle = new()
    {
        Id = "jiggle", SlappyIndex = 3, Name = "Jiggle", Source = "OptionsWindow.cs:349",
        Words = new[] { "Jiggle", "Breasts", "Butt", "Thighs", "Body", "Whole-body response", "Style" },
        InUse = s => Any(s, DpsLetter.P) || Any(s, DpsLetter.A),
        Controls = new[]
        {
            new Ctrl
            {
                Kind = CtrlKind.Choice, Label = "All three", Field = "JigglePartStyle", Options = "JiggleStyleNames", Words = new[] { "Style" },
                Tip = "One style for breasts, butt and thighs. Each can still be changed on its own row.",
                GetChoice = s =>
                {
                    var a = Enumerable.Range(0, 3).Select(i => I(s, $"JigglePartStyle[{i}]")).ToArray();
                    return a.All(x => x == a[0]) ? a[0] : -1;
                },
                SetChoice = (s, n) => { for (var i = 0; i < 3; i++) s.SetSetting($"JigglePartStyle[{i}]", n); },
            },
            JiggleRow("Breasts", 0),
            JiggleRow("Butt", 1),
            JiggleRow("Thighs", 2),
            new Ctrl
            {
                Kind = CtrlKind.Tick, Label = "Whole body", Field = "ReactOn", Field2 = "ReactStrength", Min = 0, Max = 300, Scale = 100, Format = "%.0f%%",
                Tip = "Hips jolt and the upper body rocks with each impact.", Words = new[] { "Body", "React" },
            },
        },
    };

    public static readonly DpsSection Bulge = new()
    {
        Id = "bulge", SlappyIndex = 4, Name = "Bulge", Source = "OptionsWindow.cs:385", Words = new[] { "Bulge", "Belly", "Belly bulge", "Depth" },
        InUse = s => s.DpsUsing(DpsLetter.P, false) || s.DpsUsing(DpsLetter.A, false),
        Controls = new[]
        {
            new Ctrl
            {
                Kind = CtrlKind.Tick, Label = "Belly bulge", Field = "JiggleOn[3]", Field2 = "JiggleStrength[3]", Min = 0, Max = 1000, Scale = 100,
                Format = "%.0f%%", Words = new[] { "Belly" },   // JiggleMostOf(belly) 10
            },
            new Ctrl
            {
                Kind = CtrlKind.Range, Label = "Depth", Field = "BellyDepthFrom", Field2 = "BellyDepthTo", Min = 0, Max = 60,
                Scale = 100, Gap = 0.01f, Format = "%.0f cm", Words = new[] { "Bulge depth" },   // BellyDeepest 0.6 m
                Tip = "From how deep in it starts to show, to how deep it is all the way.",
            },
        },
    };

    public static readonly DpsSection Blowjob = new()
    {
        Id = "blowjob", SlappyIndex = 5, Name = "Blowjob", Source = "OptionsWindow.cs:406",
        Words = new[] { "Blowjob", "Oral", "Mouth", "Throat", "Bobbing", "Head bobbing" },
        InUse = s => Any(s, DpsLetter.M) && !s.Licking,
        Controls = new[]
        {
            new Ctrl
            {
                Kind = CtrlKind.Tick, Label = "Head bobbing", Field = "OralBob", Field2 = "OralBobSpeed", Min = 10, Max = 120,
                Format = "%.0f a minute", Tip = "Your head bobs on it by itself. Others see it as you set it.", Words = new[] { "Bob" },
            },
            new Ctrl
            {
                Kind = CtrlKind.Range, Label = "How deep", Field = "OralBobFrom", Field2 = "OralBobTo", Min = 2, Max = 95, Scale = 100,
                Gap = 0.02f, Format = "%.0f%%", EnabledBy = "OralBob", EnabledByLabel = "Head bobbing", Words = new[] { "Bob range", "Depth" },
            },
            new Ctrl
            {
                Kind = CtrlKind.Tick, Label = "Mouth opens", Field = "MouthOpens", Field2 = "MouthJaw", Min = 25, Max = 200, Scale = 100f / 18f,
                Format = "%.0f%%", Tip = "How wide: 100% is as the mouth was made.",
            },
            TickPercent("Throat bulge", "ThroatOn", "ThroatStrength", 300),
            new Ctrl
            {
                Kind = CtrlKind.Range, Label = "Throat bulge from / to", Field = "ThroatDepthFrom", Field2 = "ThroatDepthTo", Min = 0,
                Max = 40, Scale = 100, Gap = 0.01f, Format = "%.0f cm", Words = new[] { "Throat bulge depth", "Depth" },   // ThroatDeepest 0.4 m
            },
        },
    };

    public static readonly DpsSection Titjob = new()
    {
        Id = "titjob", SlappyIndex = 16, Name = "Titjob", Since = V1356, SlappyNew = true, Source = "OptionsWindow.cs:450",
        Words = new[] { "Titjob", "Tits", "Breasts", "Paizuri", "Mirror tits" },
        InUse = s => Any(s, DpsLetter.T),
        Controls = new[]
        {
            Percent("Breast movement", "TitsMove", 200, "How far your breasts go up and down it.", reset: 0.5f),
            new Ctrl { Kind = CtrlKind.Check, Label = "Breasts move in turn", Field = "TitsMirror", Tip = "One goes up as the other goes down.", Words = new[] { "Mirror tits" } },
            // slappy keeps where your hands go but has no way to forget it
            new Ctrl
            {
                Kind = CtrlKind.Button, Label = "Forget the grab spot", Text = "Forget the grab spot", Since = V1514,
                Tip = "Grab tits keeps where your hands were the last time you took over a grab. This goes back to Slappy's own spot.",
                Words = new[] { "Grab tits", "Hands", "Spot" },
                When = s => s.GetSetting("GrabTitsSpotSet", true) is true ? null : "No spot kept.", Click = s => s.SetSetting("GrabTitsSpotSet", false, true),
            },
            new Ctrl { Kind = CtrlKind.Check, Label = "Crouch to the shaft", Field = "TitsCrouch", Since = V1385, Tip = "You go down to it as it starts." },
            Percent("Body bob", "TitsBob", 300, "How much your body bobs with them.", reset: 0.25f),
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Depth", Field = "TitsDepth", Min = -4, Max = 4, Scale = 100, Format = "%.1f cm", Reset = 0,
                Wider = (V1385, -10, 4), Tip = "How deep it sits between them. More is closer to your chest.",
            },
        },
    };

    public static readonly DpsSection Licking = new()
    {
        Id = "licking", SlappyIndex = 15, Name = "Licking (pussy, rimjob)", Short = "Licking", SlappyNew = true, Source = "OptionsWindow.cs:473",
        Words = new[] { "Licking", "Licks", "Pussy licking", "Rimjob", "Oral", "Tongue" },
        InUse = s => s.Licking,
        Controls = new[]
        {
            new Ctrl
            {
                Kind = CtrlKind.Tick, Label = "Licks", Field = "OralLick", Field2 = "OralLickSpeed", Min = 10, Max = 150,
                Format = "%.0f a minute", Tip = "Your head licks up and down by itself on a pussy or an ass.", Words = new[] { "Licking", "Rimjob" },
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Length", Field = "OralLickLength", Min = 1, Max = 10, Scale = 100, Format = "%.0f cm",
                EnabledBy = "OralLick", EnabledByLabel = "Licks", Tip = "How long each lick is.", Words = new[] { "Lick length" },
            },
            new Ctrl { Kind = CtrlKind.Check, Label = "Tongue out", Field = "OralTongue", EnabledBy = "OralLick", EnabledByLabel = "Licks" },
            Percent("Lick sounds", "OralLickVolume", 200, "How loud the licks are.", enabledBy: "OralLick", enabledByLabel: "Licks"),
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Distance, pussy", Field = "OralLickGap", Min = -20, Max = 20, Format = "%.1f cm", Reset = 0, Since = V1514,
                Tip = "Your mouth further off her pussy, or (below 0) pressed in closer.", Words = new[] { "Gap", "Closer" },
            },
            new Ctrl
            {
                Kind = CtrlKind.Slider, Label = "Distance, anus", Field = "OralRimGap", Min = -20, Max = 20, Format = "%.1f cm", Reset = 0, Since = V1514,
                Tip = "Your mouth further off their anus in a rimjob, or (below 0) pressed in closer.", Words = new[] { "Gap", "Closer", "Rimjob" },
            },
        },
    };

    // ticking one unticks the other, like in slappy
    internal static Ctrl HaveOne(string label, string field, string other, string tip, bool main = false) => new()
    {
        Adult = true, Kind = CtrlKind.Check, Label = label, Field = field, Since = V1519, Tip = tip, Words = new[] { "Has", "Counted as", "Body" },
        GetBool = s => s.GetSetting(field, main) is true,
        SetBool = (s, on) => { s.SetSetting(field, on, main); if (on) s.SetSetting(other, false, main); },
    };

    private static Ctrl[] Hole(string opens, string strength, string gapes, bool belly)
    {
        var list = new List<Ctrl>
        {
            TickPercent("Opens", opens, strength, 200, "Opens round what is in it."),
            new Ctrl { Kind = CtrlKind.Check, Label = "Fits what's in it", Field = "HolesFit", Main = true, Since = V1356, Tip = "Opens as wide as it's thick. For both holes." },
            new Ctrl { Kind = CtrlKind.Check, Label = "Stays open after", Field = gapes, Tip = "After a climax inside, or 2 minutes of use.", Words = new[] { "Gapes" } },
        };
        if (belly) list.Add(new Ctrl { Kind = CtrlKind.Check, Label = "Belly fills up", Field = "BellyFills", Tip = "Swells with each climax inside. Push out to empty it." });
        return list.ToArray();
    }

    public static readonly DpsSection Anus = new()
    {
        Id = "anus", SlappyIndex = 6, Name = "Anus", Source = "OptionsWindow.cs:495", Words = new[] { "Anus", "Butthole", "Ass", "Gapes", "Opens", "Belly" },
        InUse = s => s.DpsUsing(DpsLetter.A, false),
        Controls = Hole("ButtholeOpens", "ButtholeStrength", "ButtholeGapes", belly: true),
    };

    public static readonly DpsSection Pussy = new()
    {
        Id = "pussy", SlappyIndex = 7, Name = "Pussy", Source = "OptionsWindow.cs:496", Words = new[] { "Pussy", "Gapes", "Opens" },
        InUse = s => s.DpsUsing(DpsLetter.P, false),
        Controls = new[] { HaveOne("I have a pussy", "IHavePussy", "IHavePenis", Words.HavePussyTip) }
            .Concat(Hole("PussyOpens", "PussyStrength", "PussyGapes", belly: false)).ToArray(),
    };

    public static readonly DpsSection Faces = new()
    {
        Id = "faces", SlappyIndex = 8, Name = "Facial expressions", Short = "Expression", Source = "OptionsWindow.cs:500", Words = new[] { "Facial expressions", "Faces", "Reactive faces", "Face" },
        InUse = AnyDps,
        Controls = new[]
        {
            TickPercent("Reactive faces", "FacesOn", "FaceStrength", 150, "Your face reacts in a DPS."),
        },
    };

    public static readonly DpsSection NewFromSlappy = new() { Id = "newfromslappy", Name = Ui.Words.NewFromSlappy, Short = "New", Body = SectionBody.NewFromSlappy };

    private static DpsSection[]? all;

    /// <summary>
    /// made on first use. the sections are in two files, and the order static fields get set in isn't fixed
    /// across files
    /// </summary>
    public static DpsSection[] All => all ??= new[]
    {
        new DpsSection
        {
            Id = "gposegrab", Name = "Grab & Kiss", Short = "Grab", Tool = true, GposeOnly = true, Sfw = true, Body = SectionBody.GposeGrab,
            Words = new[] { "Hand lock", "Crouch to reach", "Let go", "Export pose", "Pose", "Kiss", "Grab", "Brio" },
        },
        Hands,
        Sounds,
        Jiggle,
        Bulge,
        Blowjob,
        Titjob,
        Licking,
        Anus,
        Pussy,
        Faces,
        Knot,
        Climax,
        Liquids,
        Cum,
        Penis,
        Dangle,
        NewFromSlappy,
        new DpsSection { Id = "holecfg", Name = "Configure holes", Short = "Holes", Tool = true, Body = SectionBody.ConfigureHoles, Words = new[] { "Configure holes", "Spots", "See-through" } },
        TestToy,
        new DpsSection { Id = "gpose", Name = "GPose", Tool = true, GposeOnly = true, Body = SectionBody.Gpose, Words = new[] { "GPose", "Pose", "Giver", "Receiver" } },
    };

    /// <summary>an unknown version counts as new enough</summary>
    public static bool Has(Version? slappy, string? since) =>
        since == null || slappy == null || !Version.TryParse(since, out var v) || slappy >= v;
}
