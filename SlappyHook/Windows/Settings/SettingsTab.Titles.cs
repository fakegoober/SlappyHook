using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

// your stats as your title, by the honorific plugin (slappy 0.1.1933)
public sealed partial class SettingsTab
{
    private const int GlowNone = 0, GlowOne = 1, GlowGradient = 2;

    private static string? NeedsHonorific(ISlappy s) =>
        !s.HasSetting("HonorificOn") ? Words.MissingSetting : PluginLinks.Here("Honorific").State != PluginLinks.State.Running ? Words.TitleNeeds : null;

    private static string? NeedsTitle(ISlappy s) => NeedsHonorific(s) ?? (s.GetSetting("HonorificOn", true) is true ? null : Words.TurnOnFirst(Words.TitleOn));

    private static int TitleInt(ISlappy s, string field) => s.GetSetting(field, true) as int? ?? 0;
    private static bool TitleBool(ISlappy s, string field) => s.GetSetting(field, true) is true;

    private static string? NeedsGradient(ISlappy s) => NeedsTitle(s) ?? (TitleInt(s, "HonorificGlowKind") != GlowGradient ? Words.TitleGradientWhy
        : !TitleBool(s, "HonorificSupporter") ? Words.TurnOnFirst(Words.TitleSupporter) : null);

    private Page TitlePage() => new("title", Words.PageTitle, Words.GroupPlugin, new[]
    {
        new Ctrl
        {
            MainSwitch = true, Kind = CtrlKind.Check, Label = Words.TitleOn, Field = "HonorificOn", Since = DpsSections.V1933, Tip = Words.TitleOnTip, When = NeedsHonorific,
            Words = new[] { "Honorific", "Nameplate" },
        },
        new Ctrl { Kind = CtrlKind.Note, Label = Words.TitleSeen, Since = DpsSections.V1933 },
        new Ctrl
        {
            Kind = CtrlKind.Choice, Dropdown = true, Label = Words.TitleWhen, Choices = Words.TitleWhens, Since = DpsSections.V1933, Tip = Words.TitleWhenTip, When = NeedsTitle,
            GetChoice = s => TitleBool(s, "HonorificAlways") ? 1 : 0, SetChoice = (s, i) => s.SetSetting("HonorificAlways", i == 1, true), Words = new[] { "Honorific", "Always" },
        },
        new Ctrl
        {
            Kind = CtrlKind.Choice, Dropdown = true, Label = Words.TitlePosition, Choices = Words.TitlePositions, Since = DpsSections.V1933, When = NeedsTitle,
            GetChoice = s => TitleBool(s, "HonorificUnder") ? 1 : 0, SetChoice = (s, i) => s.SetSetting("HonorificUnder", i == 1, true), Words = new[] { "Honorific", "Title" },
        },
        new Ctrl
        {
            Kind = CtrlKind.Slider, Label = Words.TitleFor, Field = "HonorificSeconds", Since = DpsSections.V1933, Min = 1, Max = 5, Format = "%.0f s", Tip = Words.TitleForTip,
            When = s => NeedsTitle(s) ?? (TitleBool(s, "HonorificAlways") ? Words.TitleForWhy : null), Words = new[] { "Honorific", "Title", "Seconds" },
        },
        new Ctrl { Kind = CtrlKind.Group, Label = Words.TitleGroupStats, Since = DpsSections.V1933 },
        new Ctrl
        {
            Kind = CtrlKind.Custom, Label = Words.TitleGroupStats, Since = DpsSections.V1933, Words = new[] { "Honorific", "Title", "Message" },
            Custom = (_, w) => TitleBody(w), MeasureCustom = (_, w) => MeasureTitle(w),
        },
        new Ctrl { Kind = CtrlKind.Group, Label = Words.TitleGroupStyle, Since = DpsSections.V1933 },
        new Ctrl { Kind = CtrlKind.Check, Label = Words.TitleColourOn, Field = "HonorificColourOn", Since = DpsSections.V1933, Tip = Words.TitleColourOnTip, When = NeedsTitle, Words = new[] { "Honorific", "Title" } },
        new Ctrl { Kind = CtrlKind.Check, Label = Words.TitleSupporter, Field = "HonorificSupporter", Since = DpsSections.V1933, Tip = Words.TitleSupporterTip, When = NeedsTitle, Words = new[] { "Title", "Ko-fi", "Gradient" } },
        new Ctrl
        {
            Kind = CtrlKind.Choice, Dropdown = true, Label = Words.TitleGlow, Field = "HonorificGlowKind", Choices = Words.TitleGlows, Since = DpsSections.V1933, When = NeedsTitle,
            Words = new[] { "Honorific", "Title" },
        },
        new Ctrl
        {
            Kind = CtrlKind.Choice, Dropdown = true, Label = Words.TitleGradient, Options = "TitleGradients", Since = DpsSections.V1933, When = NeedsGradient,
            // slappy has -1 for two colours of your own
            GetChoice = s => TitleInt(s, "HonorificGradient") + 1, SetChoice = (s, i) => s.SetSetting("HonorificGradient", i - 1, true), Words = new[] { "Honorific", "Title", "Rainbow" },
        },
        new Ctrl
        {
            Kind = CtrlKind.Choice, Dropdown = true, Label = Words.TitleMotion, Field = "HonorificMotion", Options = "TitleMotions", Since = DpsSections.V1933, When = NeedsGradient,
            Words = new[] { "Honorific", "Title", "Pulse", "Wave" },
        },
        new Ctrl
        {
            Kind = CtrlKind.Colour, Label = Words.TitleColour, Field = "HonorificColour", Since = DpsSections.V1933, Words = new[] { "Honorific", "Title" },
            When = s => NeedsTitle(s) ?? (TitleBool(s, "HonorificColourOn") ? null : Words.TurnOnFirst(Words.TitleColourOn)),
        },
        new Ctrl
        {
            Kind = CtrlKind.Colour, Label = Words.TitleGlowColour, Field = "HonorificGlow", Since = DpsSections.V1933, Words = new[] { "Honorific", "Title" },
            When = s => NeedsTitle(s) ?? TitleInt(s, "HonorificGlowKind") switch { GlowNone => Words.TitleGlowWhy, GlowOne => null, _ => TwoColours(s) },
        },
        new Ctrl { Kind = CtrlKind.Colour, Label = Words.TitleGlowColour2, Field = "HonorificGlow2", Since = DpsSections.V1933, When = TwoColours, Words = new[] { "Honorific", "Title" } },
    }, NeedsSlappyOn: false);

    private static string? TwoColours(ISlappy s) => NeedsGradient(s) ?? (TitleInt(s, "HonorificGradient") >= 0 ? Words.TitleTwoWhy : null);

    /// <summary>a row each: its switch, its message, what's wrong with that, back to slappy's text</summary>
    private void TitleBody(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        var why = NeedsTitle(slappy);
        var stats = slappy.TitleStats;
        Wrapped(Words.TitleCount);
        // no 18+ stats with 18+ off
        foreach (var adult in MainWindow.AdultOn ? new[] { false, true } : new[] { false })
        {
            SubHeading(adult ? Words.Stats18 : Words.StatsGeneral, width);
            if (adult) Wrapped(Words.TitleAdult);
            foreach (var s in stats.Where(s => s.Adult == adult && (MainWindow.AdultOn || s.Key is not ("LeashesClipped" or "TimesLeashed"))))
            {
                using var id = ImRaii.PushId(s.Key);
                using var off = ImRaii.Disabled(why != null);
                ImGui.SetCursorPosX(x0);
                var on = s.On;
                if (Check(s.Name + "##on", ref on)) slappy.SetTitleStat(s, on);
                Tip(why ?? Words.TitleStatTip);
                ImGui.SameLine(x0 + Col);
                var text = s.Text;
                var (title, problem) = slappy.TitleOf(text, s.Count);
                if (Input("##text", s.Usual, ref text, 96, width - Col - 2 * (H + Gap))) slappy.TypeTitle(s, text);
                if (ImGui.IsItemDeactivatedAfterEdit()) slappy.SaveTitles();
                Tip(why ?? (problem.Length > 0 ? problem : Words.TitleShows(title)));
                ImGui.SameLine(x0 + width - 2 * H - Gap);
                if (problem.Length > 0) Icon("##problem", FontAwesomeIcon.ExclamationTriangle, problem, colour: T.Bad);
                else ImGui.Dummy(new Vector2(H, H));
                ImGui.SameLine(x0 + width - H);
                if (Icon("##back", FontAwesomeIcon.UndoAlt, why ?? Words.TitleReset, s.Text != s.Usual))
                {
                    slappy.TypeTitle(s, null);
                    slappy.SaveTitles();
                }
            }
        }

        void Wrapped(string text)
        {
            ImGui.SetCursorPosX(x0);
            ImGui.PushTextWrapPos(x0 + width);
            TxtDim(text);
            ImGui.PopTextWrapPos();
        }
    }

    private void MeasureTitle(float width)
    {
        Fit.CheckWrapped(Words.TitleCount, width, 2);
        Fit.CheckWrapped(Words.TitleAdult, width, 3);
        foreach (var name in TitleNames) Fit.Check(name, Col - Gap - SettingsDrawer.BoxWidth);
    }

    /// <summary>the longest of slappy's, the others are shorter</summary>
    private static readonly string[] TitleNames = { "Leashes clipped on", "Strokes received" };

    /// <summary>it isn't only here any more once it's your title</summary>
    private void StatsNote(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        ImGui.PushTextWrapPos(x0 + width);
        TxtDim(TitleBool(slappy, "HonorificOn") ? Words.StatsKeptTitle : Words.StatsKept);
        ImGui.PopTextWrapPos();
    }
}
