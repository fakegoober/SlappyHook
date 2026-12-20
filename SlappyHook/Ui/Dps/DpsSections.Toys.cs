using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;

namespace SlappyHook.Ui;

// your worn toys a pair's toy remote buzzes (slappy's remote window, its My toys tab, RemoteToy.cs:686)
public static partial class DpsSections
{
    /// <summary>slappy's names and order (RemoteToy.cs:39-42)</summary>
    public static readonly string[] RemoteToyNames = { "Vibrator", "Butt plug", "Penis ring", "Nipple clamps" };
    public static readonly string[] RemoteSlotNames = { "Head", "Body", "Hands", "Legs", "Feet", "Earrings", "Necklace", "Bracelets", "Right ring", "Left ring" };
    public static readonly string[] RemoteSpotNames = { "Pussy", "Butthole" };
    public static readonly string[] RemoteToyWhose = { "Slappy's", "My own item" };

    public const string OwnItemOnly = "Only for My own item.";
    public const string SlappysOnly = "Only for Slappy's toy.";

    /// <summary>the frame "Show them on me" was last drawn, so the preview ends with the section</summary>
    public static int RemotePreviewFrame { get; private set; } = -10;

    private static string? Own(ISlappy s, int i, bool own) => s.GetSetting($"RemoteToys[{i}].Own", true) is bool o && o != own ? own ? OwnItemOnly : SlappysOnly : null;

    private static IEnumerable<Ctrl> RemoteToyRows(int i)
    {
        var f = $"RemoteToys[{i}].";
        var name = RemoteToyNames[i];
        var words = new[] { "Remote", name };
        yield return new Ctrl { Kind = CtrlKind.Group, Id = "toy" + i, Label = name, Words = words };
        yield return new Ctrl { Kind = CtrlKind.Check, Rank = 0, Label = "Wear it", Field = f + "On", Main = true, Tip = "A pair's toy remote can buzz it.", Words = words };
        yield return new Ctrl
        {
            Kind = CtrlKind.Choice, Rank = 1, Label = "Toy", Field = f + "Own", Main = true, Choices = RemoteToyWhose, EnabledBy = f + "On", EnabledByLabel = "Wear it",
            Tip = "My own item: something you wear stands in for this toy. It shakes on its own bones if it has any.", Words = words,
        };
        yield return new Ctrl
        {
            Kind = CtrlKind.Choice, Rank = 2, Label = "Worn in", Field = f + "Slot", Main = true, Choices = RemoteSlotNames, Dropdown = true, EnabledBy = f + "On",
            EnabledByLabel = "Wear it", When = s => Own(s, i, true), Words = words,
        };
        yield return new Ctrl
        {
            Kind = CtrlKind.Slider, Rank = 3, Label = "Size", Field = f + "Size", Main = true, Min = 30, Max = 300, Scale = 100, Format = "%.0f%%", Reset = 1,
            EnabledBy = f + "On", EnabledByLabel = "Wear it", When = s => Own(s, i, false), Words = words,
        };
        yield return new Ctrl
        {
            Kind = CtrlKind.Colour, Rank = 4, Label = "Colour", Field = f + "Color", Main = true, EnabledBy = f + "On", EnabledByLabel = "Wear it",
            When = s => Own(s, i, false), Words = words,
        };
        if (i != 0) yield break;
        yield return new Ctrl
        {
            Kind = CtrlKind.Choice, Rank = 5, Label = "In my", Field = f + "Spot", Main = true, Choices = RemoteSpotNames, EnabledBy = f + "On", EnabledByLabel = "Wear it",
            Words = words,
        };
        yield return new Ctrl
        {
            Kind = CtrlKind.Slider, Rank = 6, Label = "How deep", Field = f + "Depth", Main = true, Min = 0, Max = 100, Scale = 100, Format = "%.0f%%", Reset = 0.5f,
            EnabledBy = f + "On", EnabledByLabel = "Wear it", When = s => Own(s, i, false), Words = words,
        };
    }

    private static void PreviewRow(SettingsDrawer d, float width)
    {
        var s = d.Slappy;
        RemotePreviewFrame = ImGui.GetFrameCount();
        var on = s.RemoteToyPreview;
        var why = !s.RemoteToyHere ? Words.MissingFeature : null;
        using (Dalamud.Interface.Utility.Raii.ImRaii.Disabled(why != null))
            if (Gui.Check(ShowOnMe, ref on) && why == null) s.RemoteToyPreview = on;
        Gui.Tip(why ?? ShowOnMeTip);
    }

    private const string ShowOnMe = "Show them on me";
    private const string ShowOnMeTip = "Your toys on you as pairs see them, nothing buzzing. Only on your screen.";

    public static readonly DpsSection MyToys = new()
    {
        Id = "mytoys", Name = "My toys", Short = "My toys", SlappyNew = true, Source = "RemoteToy.cs:686",
        Words = new[] { "My toys", "Remote", "Toy remote", "Vibrator", "Plug", "Ring", "Clamps", "Worn toys" },
        InUse = s => s.RemoteToy() != null,
        Controls = new[]
            {
                new Ctrl
                {
                    Kind = CtrlKind.Note, Label = "Toys a pair's toy remote can buzz. Pairs are asked first, as for a DPS. Always yours.",
                },
                new Ctrl
                {
                    Kind = CtrlKind.Custom, Id = "preview", Label = ShowOnMe, Custom = PreviewRow,
                    MeasureCustom = (d, w) => { Fit.Check(ShowOnMe, w - SettingsDrawer.BoxWidth); Fit.CheckWrapped(ShowOnMeTip, 320 * Gui.S, 2); },
                },
            }
            .Concat(Enumerable.Range(0, 4).SelectMany(RemoteToyRows))
            .Concat(new[]
            {
                new Ctrl { Kind = CtrlKind.Group, Label = "When they buzz", Words = new[] { "Remote", "Hand", "Tremble", "Shake" } },
                new Ctrl
                {
                    Kind = CtrlKind.Check, Label = "A hand goes to it", Field = "RemoteToyHands", Main = true,
                    Tip = "When it's strong for a while, a free hand of yours goes to it.",
                },
                new Ctrl
                {
                    Kind = CtrlKind.Tick, Label = "My body trembles", Field = "RemoteToyShake", Field2 = "RemoteToyShakeStrength", Main = true, Min = 0, Max = 300, Scale = 100,
                    Format = "%.0f%%", Reset = 1, Tip = "How hard your body trembles while they buzz. Pairs see it too.",
                },
                new Ctrl { Kind = CtrlKind.Note, Label = "Face, moans and real toys follow their own settings." },
            })
            .ToArray(),
    };
}
