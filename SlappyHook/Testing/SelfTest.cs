#if SELFTEST
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using SlappyHook.Windows;

namespace SlappyHook;

/// <summary>
/// only in builds with SelfTest=true (scripts/selftest.sh). looks up every slappy member we use, draws
/// every window in every state, checks that every text fits, then logs "SelfTest done". takes about 10
/// seconds
/// </summary>
internal sealed partial class SelfTest
{
    private readonly ReflectionSlappy slappy;
    private readonly MainWindow main;
    private readonly DpsWindow dps;
    private bool holesApplied;

    /// <summary>our climax heart instead of slappy's, only while the self test checks it</summary>
    public static bool HeartHold { get; set; }
    private readonly Func<bool> slappyDpsOpen;
    private (bool Hide, bool Main, int Phase) hideWas;
    private readonly List<float> hideHeights = new(), dpsHeights = new();
    private bool foldWas, sectionsFoldedWas;
    private (bool, bool) syncListWas, boxWas;
    private (bool, bool, bool, List<string>, bool) originalWas;
    private (bool, bool, bool, List<string>) userLayout = (false, false, false, new());
    private readonly List<Vector2> mainSizes = new();
    private readonly List<bool> origDps = new();
    /// <summary>fields only newer slappys have</summary>
    private static readonly Dictionary<string, string> NewerSettings = new()
    {
        ["MilkKey"] = "0.1.1514", ["PovHead"] = "0.1.1514", ["PovHeadSink"] = "0.1.1514", ["PovHeadSize"] = "0.1.1514",
        // not in a released slappy yet
        ["OverrideGameKeybinds"] = "99.0",
    };
    private readonly List<(float Actions, float Each, float TileH, float Letters, float LetterEach, float LetterH)> scaleLayouts = new();
    private readonly Action<bool> setSlappyDpsOpen;
    private readonly Configuration config;
    private int settingsMissing, needsNewer;
    private int dpsStep, settingsStep, phraseFaults, greyFaults, syncStep;
    private bool iconsWas;
    private (int View, string Section) dpsWas;
    private bool dpsWasOpen;
    private readonly Func<bool> slappyMainOpen;
    private readonly Action<bool> setSlappyMainOpen;
    private readonly Action openSlappyOwn;
    private readonly Func<bool> replacing;
    private int catchFailures;
    private long started = -1, phaseAt, frame, sitAt;
    private bool sitBeside;
    private long startFrame, startedAt;

    /// <summary>
    /// frames per state: one to draw it at the old size, one at the new, the rest for side boxes and caught
    /// windows
    /// </summary>
    private const int Frames = 4;
#if SELFTEST_WINDOWS
    public static readonly bool WindowChecks = true;
#else
    public static readonly bool WindowChecks = false;
#endif
    private int phase;
    private bool wasOpen;
    private int ok, missing, optionalMissing;
    private int pass, measuredBefore, tooLongBefore;   // the ThemeChoice being checked

    private readonly SmallWindows sit;

    public SelfTest(ReflectionSlappy slappy, MainWindow main, Func<bool> slappyMainOpen, Action<bool> setSlappyMainOpen,
        Action openSlappyOwn, Func<bool> replacing, DpsWindow dps, Func<bool> slappyDpsOpen, Action<bool> setSlappyDpsOpen, Configuration config,
        SmallWindows sit)
    {
        this.sit = sit;
        this.dps = dps;
        this.slappyDpsOpen = slappyDpsOpen;
        this.setSlappyDpsOpen = setSlappyDpsOpen;
        this.config = config;
        this.slappy = slappy;
        this.main = main;
        this.slappyMainOpen = slappyMainOpen;
        this.setSlappyMainOpen = setSlappyMainOpen;
        this.openSlappyOwn = openSlappyOwn;
        this.replacing = replacing;
    }

    private int controlFaults;

    private Action? v2Closed;
    private bool v2Buttons;

    /// <summary>
    /// contrast in slappy's look: knobs, values, ticks and outlines against what they sit on, and the same
    /// background in every window
    /// </summary>
    private void CheckContrast()
    {
        var t = Theme.Current;
        var ground = Theme.Opaque(t.Ground);
        if (!t.Cards)
        {
            var frame = Theme.Over(t.Well, ground);
            Plugin.Log.Information($"SelfTest contrast {t.Name}: frame vs window {Theme.Contrast(frame, ground):0.00} : 1 (stock theme, not checked)");
            return;
        }
        var card = Theme.Over(t.CardBg, ground);
        var faults = new List<string>();
        var parts = new List<string>();
        void Need(string what, float ratio, float least)
        {
            parts.Add($"{what} {ratio:0.00}");
            if (ratio < least) faults.Add($"{what} {ratio:0.00} < {least}");
        }
        var tinted = !t.NeutralControls;
        foreach (var (name, under) in new[] { ("card", card), ("ground", ground) })
        {
            Need($"knob vs track on the {name}", Theme.Contrast(Theme.Over(t.Knob, under), Theme.Over(t.Track, under)), tinted ? 4.5f : 7f);
            Need($"value vs {name}", Theme.Contrast(Theme.Over(t.TileText, under), under), tinted ? 9f : 10f);
        }
        Need("ticked box vs card", Theme.Contrast(Theme.Over(t.BoxOn, card), card), tinted ? 6f : 10f);
        Need("tick vs ticked box", Theme.Contrast(Theme.Over(t.Tick, card), Theme.Over(t.BoxOn, card)), 7f);
        Need("off box hairline vs card", Theme.Contrast(Theme.Over(t.BoxEdge, Theme.Over(t.Well, card)), Theme.Over(t.Well, card)), 1.3f);
        Need("greyed letter vs its tile", Theme.Contrast(Theme.Over(t.TextOff, Theme.Over(t.Well, card)), Theme.Over(t.Well, card)), 2f);
        foreach (var (what, c) in new[] { ("field hairline", t.Edge), ("box hairline", t.BoxEdge) })
            if (c.W > 0.22f + 0.001f) faults.Add($"{what} at rest {c.W:0.00} > 0.22");
        // same fill, only the letter tells them apart
        var (usable, greyed) = (Gui.TileFill(true), Gui.TileFill(false));
        if (usable != greyed) faults.Add("greyed tile fill differs from usable");
        else parts.Add("greyed tile fill = usable");
        var accents = Theme.ThemeAccents();
        var marks = new (string, System.Numerics.Vector4)[]
        {
            ("well", t.Well), ("well hover", t.WellHover), ("hairline", t.Edge), ("box edge", t.BoxEdge), ("ticked box", t.BoxOn), ("tick", t.Tick),
            ("track", t.Track), ("knob", t.Knob), ("halo", t.Halo), ("picked half", t.Picked), ("tab", t.Tab), ("tab hover", t.TabHover),
            ("rule", t.Separator), ("focus edge", t.SearchFocus), ("in-use dot", t.Marker), ("greyed words", t.TextOff), ("value", t.TileText),
        };
        var coloured = !t.NeutralControls ? new List<string>() : marks.Where(m => Chroma(m.Item2) > 0.12f || accents.Any(a => Chroma(a) > 0.12f && Near(a, m.Item2))).Select(m => m.Item1).ToList();
        if (coloured.Count > 0) faults.Add("not neutral: " + string.Join(", ", coloured));
        else if (t.NeutralControls) parts.Add($"{marks.Length} control marks neutral");
        var grounds = Theme.Grounds.Values.Select(g => (Hex(g.Ground), Hex(g.Card))).Distinct().ToList();
        var panels = Theme.Grounds.Where(g => g.Value.Panel.W > 0.001f).Select(g => g.Key).ToList();
        if (grounds.Count != 1 || panels.Count > 0)
            faults.Add($"grounds {string.Join(" / ", grounds)} in {string.Join(", ", Theme.Grounds.Keys)}{(panels.Count > 0 ? "; panels filled in " + string.Join(", ", panels) : "")}");
        else parts.Add($"one ground {grounds[0].Item1} and card {grounds[0].Item2} in {Theme.Grounds.Count} windows ({string.Join(", ", Theme.Grounds.Keys)})");
        if (Gui.WorstIconOffset >= 1f) faults.Add($"icon off its centre by {Gui.WorstIconOffset:0.00} px");
        else parts.Add($"icons centred on their ink (worst {Gui.WorstIconOffset:0.00} px)");
        if (MathF.Abs(Gui.WorstIconScale - 1) > 0.01f) faults.Add($"icons stretched x{Gui.WorstIconScale:0.00}, so not smooth");
        else parts.Add("icons drawn at the size they were made");
        controlFaults += faults.Count;
        var line = $"SelfTest contrast {t.Name}{(faults.Count > 0 ? " LOW" : "")}: {string.Join(", ", parts)}";
        if (faults.Count > 0) Plugin.Log.Warning(line + " | FAULTS: " + string.Join("; ", faults));
        else Plugin.Log.Information(line);
    }

    /// <summary>icons sit in the middle of their round buttons, within half a pixel</summary>
    private void CheckRoundButtons()
    {
        Plugin.Log.Information($"SelfTest round buttons heart: {Gui.RoundIconInk}");
        foreach (var (what, a) in new[] { ("sync", Theme.Current.Sync), ("dps", Theme.Current.Dps), ("heart", Theme.Current.Heart), ("now", Theme.Current.Now), ("fun", Theme.Current.Fun) })
            Plugin.Log.Information($"SelfTest round buttons lit {what}: icon {Theme.Contrast(Theme.Current.OnFill, Theme.Opaque(Theme.Current.LitFill(a))):0.00} : 1");
        var name = Theme.Current.Name + ": ";
        var seen = Windows.MainWindow.RoundOffsets.Where(k => k.Key.StartsWith(name, StringComparison.Ordinal)).ToList();
        var bad = seen.Where(k => k.Value >= 0.5f || k.Key.Contains("(no logo)", StringComparison.Ordinal)).ToList();
        var parts = string.Join(", ", seen.Select(k => $"{k.Key[name.Length..]} {k.Value:0.00} px"));
        if (seen.Count < 4) { controlFaults++; Plugin.Log.Warning($"SelfTest round buttons MISSING in {Theme.Current.Name}: {parts}"); }
        else if (bad.Count > 0) { controlFaults++; Plugin.Log.Warning($"SelfTest round buttons {Theme.Current.Name} OFF CENTRE: {parts}"); }
        else Plugin.Log.Information($"SelfTest round buttons {Theme.Current.Name}: {parts} (each under 0.5)");
    }

    private static float Chroma(System.Numerics.Vector4 c) => c.W < 0.001f ? 0 : MathF.Max(c.X, MathF.Max(c.Y, c.Z)) - MathF.Min(c.X, MathF.Min(c.Y, c.Z));
    private static bool Near(System.Numerics.Vector4 a, System.Numerics.Vector4 b) => MathF.Abs(a.X - b.X) + MathF.Abs(a.Y - b.Y) + MathF.Abs(a.Z - b.Z) < 0.06f;
    private static string Hex(System.Numerics.Vector4 c) => $"#{(int)(c.X * 255):x2}{(int)(c.Y * 255):x2}{(int)(c.Z * 255):x2}";

    /// <summary>every kind of control got drawn</summary>
    private void CheckControls()
    {
        var t = Theme.Current;
        var kinds = Enum.GetValues<Gui.Kind>().Where(k => (k != Gui.Kind.Card || t.Cards) && k != Gui.Kind.Tile).ToList();
        var tilesDrawn = Gui.Drawn[(int)Gui.Kind.Tile] > 0;
        var missing = kinds.Where(k => Gui.Drawn[(int)k] == 0).ToList();
        var counts = string.Join(", ", kinds.Select(k => $"{k} {Gui.Drawn[(int)k]}"));
        if (missing.Count == 0) Plugin.Log.Information($"SelfTest controls {t.Name}: {counts}");
        else
        {
            controlFaults += missing.Count;
            Plugin.Log.Warning($"SelfTest controls MISSING in {t.Name}: {string.Join(", ", missing)} ({counts})");
        }
        Array.Clear(Gui.Drawn);
        var faced = new[] { Gui.Kind.Letter }.Concat(tilesDrawn ? new[] { Gui.Kind.Tile } : Array.Empty<Gui.Kind>()).ToList();
        if (faced.All(Gui.TileFaced.Contains)) Plugin.Log.Information($"SelfTest controls {t.Name}: letters and tiles share TileFace ({string.Join(", ", faced)})");
        else
        {
            controlFaults++;
            Plugin.Log.Warning($"SelfTest controls MISSING in {t.Name}: TileFace not used by {string.Join(", ", faced.Where(k => !Gui.TileFaced.Contains(k)))}");
        }
        Gui.TileFaced.Clear();
    }

    private bool powerWas;

    private void PowerResult(string what, bool ok)
    {
        if (ok) Plugin.Log.Information($"SelfTest power OK: {what}");
        else { controlFaults++; Plugin.Log.Warning($"SelfTest power FAILED: {what}"); }
    }

    /// <summary>opening a section or a scrollbar showing up must not change the width</summary>
    private void CheckDpsWidths()
    {
        var t = Theme.Current.Name;
        foreach (var (view, widths) in dps.AreaWidths.OrderBy(x => x.Key))
        {
            var line = $"SelfTest DPS widths {t} view {view}: {string.Join(", ", widths.OrderBy(w => w))} px";
            // the dropdown view only scrolls at the end of the screen, so two widths are fine
            if (widths.Count == 1 || (view is 0 or 9 && widths.Count == 2)) Plugin.Log.Information(line + " (one width)");
            else { controlFaults++; Plugin.Log.Warning(line + " CHANGES"); }
        }
        if (!dps.AreaWidths.ContainsKey(1)) { controlFaults++; Plugin.Log.Warning($"SelfTest DPS widths {t}: In use first not measured CHANGES"); }
        dps.AreaWidths.Clear();
    }

    /// <summary>each tab keeps its own size</summary>
    private void CheckMainSize()
    {
        var t = Theme.Current.Name;
        var sizes = main.SizesDrawn.Select(x => x.Size).Distinct().ToList();
        var tabs = main.SizesDrawn.Select(x => x.Tab).Distinct().Count();
        var line = $"SelfTest main window size {t}: {string.Join(", ", sizes.Select(v => $"{v.X:0}x{v.Y:0}"))} on {tabs} tabs, " +
                   $"Slappy tab content {main.SlappyTabHeight:0} of {main.BodyH:0} px";
        var perTab = main.SizesDrawn.GroupBy(x => x.Tab).All(g => g.Select(x => x.Size).Distinct().Count() == 1);
        if (perTab && tabs == 2) Plugin.Log.Information(line + " (one size per tab)");
        else
        {
            controlFaults++;
            var per = string.Join("; ", main.SizesDrawn.GroupBy(x => x.Tab).Select(g => $"tab {g.Key}: " +
                string.Join(", ", g.Select(x => $"{x.Size.X:0}x{x.Size.Y:0}").Distinct())));
            Plugin.Log.Warning(line + " CHANGES (" + per + ")");
        }
        main.SizesDrawn.Clear();
    }

    private bool compactWas, mainOpenWas, userIcons;
    private int tabWas;
    private (string Page, string Query) viewWas;

    private (Vector2 Min, Vector2 Max) layoutTiles;

    private void CheckLayoutButtonStays(bool compact)
    {
        if (!compact) { layoutTiles = main.LayoutRect; return; }
        var r = main.LayoutRect;
        var line = $"SelfTest Slappy tab fit {Theme.Current.Name}: layout button at {layoutTiles.Min.X:0},{layoutTiles.Min.Y:0} " +
                   $"({layoutTiles.Max.X - layoutTiles.Min.X:0}x{layoutTiles.Max.Y - layoutTiles.Min.Y:0}) tiles / {r.Min.X:0},{r.Min.Y:0} compact";
        if (Vector2.Distance(r.Min, layoutTiles.Min) < 0.5f && Vector2.Distance(r.Max, layoutTiles.Max) < 0.5f)
            Plugin.Log.Information(line + " (stays)");
        else { controlFaults++; Plugin.Log.Warning(line + " MOVES"); }
    }

    private void CatchResult(string what, bool ok)
    {
        if (ok) Plugin.Log.Information($"SelfTest catch OK: {what}");
        else { catchFailures++; Plugin.Log.Warning($"SelfTest catch FAILED: {what}"); }
    }

    /// <summary>no text with a name left empty</summary>
    private void CheckPhrases()
    {
        var row = new DpsRow(slappy, config);
        var count = 0;
        foreach (var text in row.NoTargetTexts())
        {
            count++;
            if (!Words.BrokenPhrase(text)) continue;
            phraseFaults++;
            Plugin.Log.Warning($"SelfTest phrase BROKEN with no name: \"{text}\"");
        }
        Plugin.Log.Information($"SelfTest phrases with no target: {count} checked, {phraseFaults} broken");
        CheckGreying(row);
    }

    /// <summary>the greying rules against slappy's own refusals, written out a second time on made up bodies</summary>
    private void CheckGreying(DpsRow row)
    {
        var bodies = new (string Name, BodyRead Body)[]
        {
            ("penis", new BodyRead(true, true, false, false, true)),
            ("no penis", new BodyRead(true, false, true, true, false)),
            ("unknown", default),
            ("no bones", new BodyRead(true, false, false, false, false)),
        };
        const string who = "Alice";
        var count = 0;
        foreach (var l in DpsRow.Letters)
        foreach (var receive in new[] { true, false })
        foreach (var ass in new[] { false, true })
        foreach (var (youName, you) in bodies)
        foreach (var (themName, them) in bodies)
        {
            count++;
            var penisNeededFromThem = (l is DpsLetter.P or DpsLetter.A && receive) || (l == DpsLetter.T && !receive);
            var penisNeededFromYou = (l is DpsLetter.P or DpsLetter.A && !receive) || (l == DpsLetter.T && receive);
            string? expected = null;
            if (penisNeededFromThem && them.Penis == false) expected = Words.NoPenis(who);
            if (penisNeededFromYou && you.Penis == false) expected = Words.YouNoPenis;
            if (l is DpsLetter.L or DpsLetter.R && !ass)
            {
                if (receive && youName == "no bones") expected = Words.YouNoShaft;
                if (!receive && themName == "no bones") expected = Words.NoShaft(who);
            }
            var got = DpsRow.Refusal(l, receive, ass, who, them, you, false);
            if (got == expected) continue;
            greyFaults++;
            Plugin.Log.Warning($"SelfTest greying WRONG: {l} {(receive ? "Receive" : "Give")}{(ass ? " ass" : "")}, you {youName}, " +
                               $"target {themName}: \"{got ?? "usable"}\", expected \"{expected ?? "usable"}\"");
        }
        // receive uses their part, give uses yours
        foreach (var (receive, youHave, theyHave, p) in new (bool, bool, bool, bool)[]
                 {
                     (true, true, true, true), (true, true, false, false), (true, false, true, true), (true, false, false, false),
                     (false, true, true, false), (false, true, false, false), (false, false, true, true), (false, false, false, true),
                 })
        foreach (var l in DpsRow.Letters)
        {
            count++;
            var expected = l switch { DpsLetter.P => p, DpsLetter.A => !receive, _ => receive };
            if (DpsRow.Act(l, receive, bodies[theyHave ? 0 : 1].Body, bodies[youHave ? 0 : 1].Body) == expected) continue;
            greyFaults++;
            Plugin.Log.Warning($"SelfTest button WRONG: {l} {(receive ? "Receive" : "Give")}, you {(youHave ? "" : "no ")}penis, target {(theyHave ? "" : "no ")}penis");
        }
        // your own hands work without a target, the rest needs one
        foreach (var l in DpsRow.Letters)
        foreach (var (youName, you) in bodies)
        {
            count++;
            var expected = l is DpsLetter.L or DpsLetter.R ? youName == "no bones" ? Words.YouNoShaft : null : Words.TargetFirst;
            var got = DpsRow.Refusal(l, true, false, null, default, you, false);
            if (got == expected) continue;
            greyFaults++;
            Plugin.Log.Warning($"SelfTest greying WRONG: {l} with nobody targeted, you {youName}: \"{got ?? "usable"}\", expected \"{expected ?? "usable"}\"");
        }
        // slappy does nothing with a lalafell, so it's all greyed
        foreach (var l in DpsRow.Letters)
        {
            count++;
            if (DpsRow.Refusal(l, true, false, who, new BodyRead(true, true, false, false, true, true), default, false) == Words.Lalafell) continue;
            greyFaults++;
            Plugin.Log.Warning($"SelfTest greying WRONG: {l} on a Lalafell target is usable");
        }
        foreach (var l in DpsRow.Letters)
        {
            count++;
            var items = row.MenuItems(l, System.Array.Empty<NowRow>(), null, default, bodies[1].Body);
            var targetItems = items.Where(i => i.Text.Contains(Words.YourTarget, System.StringComparison.OrdinalIgnoreCase)).ToList();
            var selfOk = l is DpsLetter.L or DpsLetter.R ? items.Count > 0 && items[0].Why == null && !items[0].Text.Contains(Words.YourTarget) : true;
            if (targetItems.Count >= 2 && targetItems.All(i => i.Why != null) && items.All(i => i.Text != Words.TargetFirst) && selfOk) continue;
            greyFaults++;
            Plugin.Log.Warning($"SelfTest greying WRONG: {l} menu with nobody targeted: {string.Join(" | ", items.Select(i => $"{i.Text} ({i.Why ?? "usable"})"))}");
        }
        // the setting only affects the missing target, every other reason still greys
        foreach (var greys in new[] { false, true })
        {
            NoTarget.Greys = greys;
            foreach (var (why, ready) in new (string?, bool)[] { (null, true), (Words.TargetFirst, !greys), (Words.YouNoPenis, false), (Words.Lalafell, false) })
            {
                count++;
                if (NoTarget.Ready(why) == ready) continue;
                greyFaults++;
                Plugin.Log.Warning($"SelfTest greying WRONG: setting {(greys ? "on" : "off")}, \"{why ?? "usable"}\" is {(ready ? "greyed" : "ready")}");
            }
        }
        Plugin.Log.Information($"SelfTest greying table: {count} checked, {greyFaults} wrong");
    }

    /// <summary>every field the dps sections use exists, or needs a newer slappy</summary>
    private void CheckSettings()
    {
        CheckPhrases();
        var fields = main.Settings.Pages.SelectMany(p => p.Controls).SelectMany(c => new[] { c.Field, c.Field2, c.EnabledBy })
            .Where(f => f != null).Select(f => f!)
            .Concat(Words.ConsentRows.SelectMany(r => r.Kind == Words.EmotesKind ? new[] { "PairEmotes" } : r.Kind == Words.AnimKind ? new[] { "AnimSync" } : r.Kind == "Touch" ? new[] { "DefTouchOk" } : new[] { $"Def{r.Kind}Ok", $"AutoDeny{r.Kind}" }))
            .Concat(Words.Keys.SelectMany(k => new[] { k.Field, k.Toggle, k.Note }).Where(f => f != null).Select(f => f!))
            .Concat(Words.ToyRows.SelectMany(r => Words.ToyTakenOnly(r.Key) ? new[] { $"Toys{r.Key}Taken", $"Toys{r.Key}Strength" } : new[] { $"Toys{r.Key}Taken", $"Toys{r.Key}Given", $"Toys{r.Key}Strength" }))
            .Concat(Words.StatRows.SelectMany(r => new[] { r.Field1, r.Field2 }).Where(f => f != null).Select(f => f!))
            .Concat(Words.DepthFrom.Select(d => d.Field))
            .Concat(new[] { "AutoPair", "ToysOn", "ToysUrl", "ToysMax", "ToysDevicesOff", "KeybindJobs", "KeybindHuds", "KeybindNoWeapon", "SyncPairs" })
            .Distinct();
        foreach (var f in fields)
        {
            if (slappy.HasSetting(f)) Plugin.Log.Debug($"SelfTest setting OK {f}");
            else if (NewerSettings.TryGetValue(f, out var since) && !DpsSections.Has(slappy.SlappyVersion, since)) { needsNewer++; Plugin.Log.Information($"SelfTest setting needs {since}: {f}"); }
            else { settingsMissing++; Plugin.Log.Warning($"SelfTest setting MISSING settings page: {f}"); }
        }
        Plugin.Log.Information($"SelfTest settings state: {slappy.Jobs().Count} jobs, {slappy.CodePairs().Count} code pairs, sync code {(slappy.SyncCode != null ? "known" : "not yet")}, " +
                               $"sync plugins found {slappy.SyncPluginsFound().Count}, toys {(slappy.Toys() is { Running: true } t ? $"{t.Toys.Count} ({t.Status})" : "off")}, " +
                               $"penis model {slappy.PenisMode}, test toy into {slappy.TestToyInto}, kept cum {slappy.CumKept}, key label {slappy.KeyLabel(0x12)}");
        var version = slappy.SlappyVersion;
        foreach (var section in DpsSections.All)
        foreach (var c in section.Controls)
        {
            var paths = new[] { c.Field, c.Field2, c.EnabledBy }.Where(p => p != null).Select(p => p!.Replace("{h}", "0").Replace("{f}", ""));
            foreach (var path in paths)
            {
                if (!DpsSections.Has(version, c.Since)) { needsNewer++; Plugin.Log.Information($"SelfTest setting needs {c.Since}: {path}"); }
                else if (slappy.HasSetting(path)) Plugin.Log.Debug($"SelfTest setting OK {path}");
                else { settingsMissing++; Plugin.Log.Warning($"SelfTest setting MISSING {section.Name}: {path}"); }
            }
            if (c.Options != null && slappy.Names(c.Options) == null) { settingsMissing++; Plugin.Log.Warning($"SelfTest setting MISSING names {c.Options}"); }
        }
        var unknown = slappy.UnknownSettings(new HashSet<string>(KnownSettings.Fields.Concat(KnownSettings.Ignored)));
        Plugin.Log.Information($"SelfTest New from Slappy: {unknown.Count} unknown fields" + (unknown.Count > 0 ? ": " + string.Join(", ", unknown.Select(u => u.Field)) : ""));
        Plugin.Log.Information($"SelfTest presets: {(slappy.Presets() is { } p ? $"{p.Count} saved" : "not reachable")}, " +
                               $"ass variant {(slappy.HasAssVariant ? "available" : "needs 0.1.1385")}, adjust ready {slappy.AdjustReady}, speed {slappy.DpsSpeed:0.##}, letter font {(LetterFont.Available ? "ready" : "NOT READY")}");
    }

    /// <summary>dry run: looks everything up and tries two bad codes. no pair is added or removed</summary>
    private void CheckSyncCalls()
    {
        var missingPair = slappy.PairMembersMissing();
        if (missingPair.Count > 0) Plugin.Log.Warning($"SelfTest sync MISSING: {string.Join(", ", missingPair)}");
        var empty = slappy.AddPair("", out _);
        var bad = slappy.AddPair("ABC-12", out _);
        var ok = empty == AddResult.Empty && bad == (missingPair.Count == 0 ? AddResult.NotACode : AddResult.NotReady);
        Plugin.Log.Information($"SelfTest sync calls: {(missingPair.Count == 0 ? "every member resolved" : missingPair.Count + " missing")}, " +
                               $"can edit {slappy.CanEditPairs}, add \"\" = {empty}, add \"ABC-12\" = {bad}, " +
                               $"{slappy.CodePairs().Count} code pairs, {slappy.AutoPairs().Count} auto pairs, defaults {slappy.DefaultChoices}");
        if (!ok) Plugin.Log.Warning("SelfTest sync FAILED: AddPair's checks did not answer as Slappy's would.");
    }

    private static List<(string What, SyncView.TestState State)> SyncStates() => Samples.Sync().Select(x => (x.Name, x.State)).ToList();

    private void StartSituational()
    {
        ResetMenu.Drawn.Clear();
        sit.Start(slappy, replacing(), main);
        sitBeside = true;
        sitAt = frame;
    }

    public void Tick()
    {
        var now = Environment.TickCount64;
        frame++;
        if (started < 0) started = now;
        if (sitBeside && frame - sitAt >= Frames)
        {
            sitAt = frame;
            sitBeside = !sit.StepBeside();
        }
        switch (phase)
        {
            case 0 when now - started >= 3000:   // slappy settles after loading
                if (!slappy.Available)
                {
                    Plugin.Log.Warning("SelfTest skipped: Slappy & Grabby is not loaded.");
                    Plugin.Log.Information("SelfTest done");
                    phase = 9;
                    return;
                }
                Plugin.Log.Information($"SelfTest start: Slappy {slappy.Version}");
                (startFrame, startedAt) = (frame, now);
                foreach (var (owner, name, kind, args) in ReflectionSlappy.Members)
                {
                    var key = $"{owner}.{name}";
                    if (slappy.Resolve(owner, name, kind, args) != null) { ok++; Plugin.Log.Information($"SelfTest member OK {key}"); }
                    else if (ReflectionSlappy.Optional.Contains(key)) { optionalMissing++; Plugin.Log.Information($"SelfTest member MISSING (needs 0.1.1385) {key}"); }
                    else { missing++; Plugin.Log.Warning($"SelfTest member MISSING {key}"); }
                }
                // your own windows, put back at the end
                tabWas = main.Tab;
                viewWas = main.Settings.View;
                compactWas = config.CompactActions;
                userLayout = (config.ActionsGrouped, config.DpsTwoRows, config.BigStop, config.MainOrder);
                config.UseLayout(false);
                userIcons = config.DpsIcons;
                config.DpsIcons = true;
                sit.Save();
                Fit.Reset();
                Fit.Measuring = true;
                pass = 0;
                Theme.Choice = ThemeChoice.Default;
                var closed = main.Closed;
                main.Closed = null;   // else the dps settings would close with it
                (v2Closed, v2Buttons) = (closed, config.DpsMainButtons);
                Layout.Still = true;
                Array.Clear(Gui.Drawn);
                Plugin.Log.Information("SelfTest theme: Slappy (every window)");
                wasOpen = main.IsOpen;
                mainOpenWas = wasOpen;
                main.SelectTab(0);
                main.SizesDrawn.Clear();
                main.IsOpen = true;
                main.MeasureCatalogueNext = true;
                StartSituational();
                phase = 1;
                phaseAt = frame;
                break;
            case 1 when frame - phaseAt >= Frames:
                main.SelectTab(1);
                settingsStep = 0;
                phase = 10;
                phaseAt = frame;
                break;
            case 10 when frame - phaseAt >= Frames:
                var pages = main.Settings.Pages;
                if (settingsStep < pages.Count) main.Settings.TestPage = pages[settingsStep].Id;
                else if (settingsStep == pages.Count) { main.Settings.TestPage = null; main.Settings.TestQuery = "on"; }
                else
                {
                    main.Settings.TestQuery = null;
                    Plugin.Log.Information($"SelfTest Settings tab: {pages.Count} pages drawn, and search results");
                    syncStep = 0;
                    phase = 12;
                }
                settingsStep++;
                phaseAt = frame;
                break;
            case 12 when frame - phaseAt >= Frames:
                if (syncStep == 0) CheckSyncCalls();
                var states = SyncStates();
                if (syncStep >= states.Count * 2)
                {
                    main.Sync.Test = null;
                    main.Settings.TestPage = null;
                    main.SelectTab(0);
                    Plugin.Log.Information($"SelfTest sync: {states.Count} states drawn on both tabs");
                    phase = 2;
                    phaseAt = frame;
                    break;
                }
                var (what, state) = states[syncStep / 2];
                main.Sync.Test = state;
                if (syncStep % 2 == 0) main.SelectTab(0);
                else { main.SelectTab(1); main.Settings.TestPage = "sync"; }
                if (syncStep % 2 == 0) Plugin.Log.Debug($"SelfTest sync state: {what}");
                syncStep++;
                phaseAt = frame;
                break;
            case 2 when frame - phaseAt >= Frames:
                Plugin.Log.Information($"SelfTest Slappy tab content height {Theme.Current.Name}: {main.SlappyTabHeight:0} of {main.BodyH:0} px (live, compact {config.CompactActions})");
                compactWas = config.CompactActions;
                main.TestNoRows = true;
                config.CompactActions = false;
                phase = 30;
                phaseAt = frame;
                break;
            case 30 when frame - phaseAt >= Frames:
                CheckLayoutButtonStays(false);
                main.SizesDrawn.Clear();
                main.SelectTab(1);
                phase = 34;
                phaseAt = frame;
                break;
            case 34 when frame - phaseAt >= Frames:
                main.SelectTab(0);
                phase = 35;
                phaseAt = frame;
                break;
            case 35 when frame - phaseAt >= Frames:
                CheckMainSize();
                config.CompactActions = true;
                phase = 31;
                phaseAt = frame;
                break;
            case 31 when frame - phaseAt >= Frames:
                CheckLayoutButtonStays(true);
                main.SizesDrawn.Clear();
                main.SelectTab(1);
                phase = 32;
                phaseAt = frame;
                break;
            case 32 when frame - phaseAt >= Frames:
                main.SelectTab(0);
                phase = 33;
                phaseAt = frame;
                break;
            case 33 when frame - phaseAt >= Frames:
                CheckMainSize();
                config.CompactActions = compactWas;
                main.TestNoRows = false;
                main.SelectTab(0);
                main.IsOpen = false;
                CheckSettings();
                dpsWas = (config.DpsSectionView, config.DpsSection);
                sectionsFoldedWas = config.DpsFolded;
                config.DpsFolded = false;   // every section has to draw
                dpsWasOpen = dps.IsOpen;
                dps.AreaWidths.Clear();
                dps.IsOpen = true;
                dps.MeasureCatalogueNext = true;
                dps.TestGpose = true;
                iconsWas = config.DpsIcons;
                dpsStep = 0;
                phase = 20;
                phaseAt = frame;
                break;
            case 20 when frame - phaseAt >= Frames:
                var sections = DpsSections.All.Where(x => DpsSections.Has(slappy.SlappyVersion, x.Since) && (!x.GposeOnly || slappy.InGpose || dps.TestGpose)).ToList();
                // configure holes once per sample
                var holeSteps = sections.SelectMany(x => x.Body == SectionBody.ConfigureHoles
                    ? Enumerable.Range(0, Words.HoleSamples.Length).Select(k => (Section: x, Sample: k)) : new[] { (Section: x, Sample: 0) }).ToList();
                if (dpsStep >= holeSteps.Count * 3)
                {
                    // closed or open, the width has to stay the same
                    config.DpsSectionView = 1;
                    dps.SelectSection("");
                    dps.HolesSample = 0;
                    Plugin.Log.Information($"SelfTest DPS window: {sections.Count} sections drawn in 3 views, Configure holes as {Words.HoleSamples.Length} samples");
                    phase = 26;
                    phaseAt = frame;
                    break;
                }
                config.DpsSectionView = dpsStep / holeSteps.Count;
                config.DpsIcons = dpsStep % 4 >= 2;
                config.DpsMainButtons = dps.TestSide = dpsStep / holeSteps.Count == 1;
                dps.SelectSection(holeSteps[dpsStep % holeSteps.Count].Section.Id);
                dps.HolesSample = holeSteps[dpsStep % holeSteps.Count].Sample;
                dpsStep++;
                phaseAt = frame;
                break;
            case 26 when frame - phaseAt >= Frames:
                // configure holes for real: its see-through has to go when another section is picked
                dps.TestGpose = false;
                config.DpsSectionView = 0;
                dps.SelectSection("holecfg");
                phase = 27;
                phaseAt = frame;
                break;
            case 27 when frame - phaseAt >= Frames:
                holesApplied = dps.HolesApplied;
                dps.SelectSection("penis");
                phase = 28;
                phaseAt = frame;
                break;
            case 28 when frame - phaseAt >= Frames:
                if (!slappy.HolesHere)
                    Plugin.Log.Information("SelfTest holes cleanup: skipped, this Slappy has no Configure holes members");
                else if (holesApplied && !dps.HolesApplied && !slappy.HoleSeeThroughOn && slappy.HolePicking < 0)
                    Plugin.Log.Information("SelfTest holes cleanup: see-through on in the section, off and no picking after leaving it");
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning($"SelfTest holes cleanup FAILED: put on {holesApplied}, still on {dps.HolesApplied || slappy.HoleSeeThroughOn}, picking {slappy.HolePicking}");
                }
                dps.TestGpose = true;
                config.DpsSectionView = 1;
                dps.SelectSection("");
                phase = 22;
                phaseAt = frame;
                break;
            case 22 when frame - phaseAt >= Frames:
                CheckDpsWidths();
                dps.TestGpose = false;
                config.DpsIcons = iconsWas;
                config.DpsMainButtons = v2Buttons;
                dps.TestSide = false;
                (config.DpsSectionView, config.DpsSection) = dpsWas;
                config.DpsFolded = sectionsFoldedWas;
                dps.IsOpen = dpsWasOpen;
                phase = pass == 0 ? 23 : 21;
                phaseAt = frame;
                hideWas = (config.HideDpsInMain, main.IsOpen, phase);
                main.IsOpen = dps.IsOpen = config.DpsMainButtons = true;
                config.HideDpsInMain = false;
                main.SelectTab(0);
                hideHeights.Clear();
                dpsHeights.Clear();
                mainSizes.Clear();
                origDps.Clear();
                scaleLayouts.Clear();
                ButtonScale.LastPushedPx = 0;
                foldWas = config.DpsFolded;
                syncListWas = (config.SyncListInMain, config.SyncListOpen);
                (config.SyncListInMain, config.SyncListOpen) = (false, false);
                config.DpsFolded = false;
                phase = 45;
                break;
            case 45 when frame - phaseAt >= Frames + 2:
                // the bigger icon font takes a few frames the first time
                if (hideHeights.Count == 12 && ButtonScale.LastPushedPx == 0 && frame - phaseAt < Frames + 120) break;
                hideHeights.Add(main.SlappyTabHeight);
                mainSizes.Add(main.WindowSize);
                origDps.Add(main.OriginalDps);
                scaleLayouts.Add(main.ScaleLayout());
                dpsHeights.Add(dps.LastSize.Y);
                phaseAt = frame;
                if (hideHeights.Count < 19)
                {
                    if (hideHeights.Count == 16) { config.ActionsGrouped = false; config.BoxMode = boxWas.Item1; }
                    if (hideHeights.Count == 16) { originalWas = (config.ActionsGrouped, config.DpsTwoRows, config.BigStop, config.MainOrder, config.CompactActions); config.UseLayout(true); config.CompactActions = false; }
                    if (hideHeights.Count == 17) config.CompactActions = true;
                    if (hideHeights.Count == 18) (config.ActionsGrouped, config.DpsTwoRows, config.BigStop, config.MainOrder, config.CompactActions) = originalWas;
                    if (hideHeights.Count == 18) config.BoxMode = boxWas.Item1;
                    if (hideHeights.Count == 14) { boxWas = (config.BoxMode, config.CompactActions); (config.BoxMode, config.CompactActions) = (true, false); }
                    if (hideHeights.Count == 15) { (config.BoxMode, config.CompactActions) = boxWas; config.BoxMode = false; config.ActionsGrouped = true; }
                    ButtonScale.Together = ButtonScale.Fun = ButtonScale.Dps = hideHeights.Count == 12 ? 2 : 1;
                    main.TestExtra = hideHeights.Count is 9 or 10 ? new Vector2(60, 80) : Vector2.Zero;
                    config.HideDpsInMain = hideHeights.Count is 1 or 2;
                    config.DpsMainButtons = hideHeights.Count != 2;
                    config.DpsFolded = hideHeights.Count == 4;
                    config.SyncListInMain = hideHeights.Count is 6 or 7;
                    config.SyncListOpen = hideHeights.Count == 7;
                    break;
                }
                var listLine = $"SelfTest pairs in Slappy {Theme.Current.Name}: main window {hideHeights[5]:0}, with the arrow {hideHeights[6]:0}, " +
                    $"unfolded {hideHeights[7]:0}, folded {hideHeights[8]:0} px";
                if (hideHeights[6] <= hideHeights[5] + 0.5f && hideHeights[7] > hideHeights[6] + 10 * Gui.S && MathF.Abs(hideHeights[8] - hideHeights[6]) < 1)
                    Plugin.Log.Information(listLine);
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning(listLine + " WRONG");
                }
                (config.SyncListInMain, config.SyncListOpen) = syncListWas;
                var orig = mainSizes[16];
                var origLine = $"SelfTest original look {Theme.Current.Name}: main window {orig.X:0}x{orig.Y:0}, boxes {main.OriginalBoxSize.X:0}x{main.OriginalBoxSize.Y:0}, back {mainSizes[18].X:0}x{mainSizes[18].Y:0}, " +
                    $"small {mainSizes[17].X:0}x{mainSizes[17].Y:0}, Give and Receive both: big {origDps[16]}, small {origDps[17]}, after {origDps[18]}";
                if (orig.X >= 500 * Gui.S - 1 && mainSizes[18].X < orig.X && main.OriginalSquare && origDps[16] && origDps[17] && !origDps[18]) Plugin.Log.Information(origLine);
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning(origLine + " WRONG");
                }
                var boxed = scaleLayouts[14];
                var boxLine = $"SelfTest box mode {Theme.Current.Name}: boxes {boxed.Each:0}x{boxed.TileH:0}, actions {boxed.Actions:0} px tall";
                if (boxed.Each >= 60 * Gui.S && boxed.TileH >= 56 * Gui.S - 0.5f) Plugin.Log.Information(boxLine);
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning(boxLine + " WRONG");
                }
                var grew = hideHeights[12] - hideHeights[11];
                var (one, two) = (scaleLayouts[11], scaleLayouts[12]);
                var expect = two.Actions - one.Actions + two.Letters - one.Letters;
                var squares = (!config.CompactActions || MathF.Abs(two.Each - two.TileH) < 0.5f) && MathF.Abs(two.LetterEach - two.LetterH) < 0.5f
                    && two.TileH >= (config.CompactActions ? 60 : 52) * Gui.S - 0.5f
                    && (config.CompactActions ? MathF.Abs(two.LetterEach - two.Each) < 0.5f : two.LetterH >= 104 * Gui.S - 0.5f);
                var scaleLine = $"SelfTest button scale {Theme.Current.Name}: Slappy tab {hideHeights[11]:0}, at +100 % {hideHeights[12]:0} " +
                    $"(taller by {grew:0}, expected {expect:0}), back {hideHeights[13]:0} px, bigger icon font {ButtonScale.LastPushedPx} px; " +
                    $"tiles {one.Each:0}x{one.TileH:0} then {two.Each:0}x{two.TileH:0}, letters {one.LetterEach:0}x{one.LetterH:0} then {two.LetterEach:0}x{two.LetterH:0}";
                if (squares && MathF.Abs(grew - expect) < 1.5f && MathF.Abs(hideHeights[13] - hideHeights[11]) < 1 && ButtonScale.LastPushedPx > 0) Plugin.Log.Information(scaleLine);
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning(scaleLine + " WRONG");
                }
                var (own, wide, still, back) = (mainSizes[8], mainSizes[9], mainSizes[10], mainSizes[11]);
                var dragLine = $"SelfTest main window dragged {Theme.Current.Name}: {own.X:0}x{own.Y:0}, 60 wider and 80 taller {wide.X:0}x{wide.Y:0}, " +
                    $"a moment later {still.X:0}x{still.Y:0}, back {back.X:0}x{back.Y:0} (buttons' rows {scaleLayouts[9].Actions + scaleLayouts[9].Letters - scaleLayouts[8].Actions - scaleLayouts[8].Letters:+0;-0;0} px)";
                // wider can fit more buttons to a row, so count the rows too
                var rowsMoved = scaleLayouts[9].Actions - scaleLayouts[8].Actions + scaleLayouts[9].Letters - scaleLayouts[8].Letters;
                if (MathF.Abs(wide.X - own.X - 60 * Gui.S) < 1 && MathF.Abs(wide.Y - own.Y - 80 * Gui.S - rowsMoved) < 1 && wide == still && back == own) Plugin.Log.Information(dragLine);
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning(dragLine + " WRONG");
                }
                var foldLine = $"SelfTest fold DPS settings {Theme.Current.Name}: {dpsHeights[3]:0}, folded {dpsHeights[4]:0}, back {dpsHeights[5]:0} px";
                if (dpsHeights[4] < dpsHeights[3] - 20 * Gui.S && MathF.Abs(dpsHeights[5] - dpsHeights[3]) < 1) Plugin.Log.Information(foldLine);
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning(foldLine + " WRONG");
                }
                var (shown, hidden, noButtons, again) = (hideHeights[0], hideHeights[1], hideHeights[2], hideHeights[3]);
                var hideLine = $"SelfTest hide DPS {Theme.Current.Name}: main window {shown:0}, hidden {hidden:0}, without the buttons there {noButtons:0}, off {again:0} px";
                if (hidden < shown - 50 * Gui.S && MathF.Abs(noButtons - shown) < 1 && MathF.Abs(again - shown) < 1) Plugin.Log.Information(hideLine);
                else
                {
                    controlFaults++;
                    Plugin.Log.Warning(hideLine + " WRONG");
                }
                config.DpsMainButtons = v2Buttons;
                config.DpsFolded = foldWas;
                (config.HideDpsInMain, main.IsOpen, phase) = hideWas;
                dps.IsOpen = dpsWasOpen;
                break;
            case 23 when frame - phaseAt >= Frames:
                // turns slappy off and on again
                powerWas = slappy.Enabled;
                slappy.SetEnabled(!powerWas);
                phase = 24;
                phaseAt = frame;
                break;
            case 24 when frame - phaseAt >= Frames:
                PowerResult($"Slappy turned {(powerWas ? "off" : "on")}", slappy.Enabled == !powerWas);
                slappy.SetEnabled(powerWas);
                phase = 25;
                phaseAt = frame;
                break;
            case 25 when frame - phaseAt >= Frames:
                PowerResult($"Slappy turned {(powerWas ? "on" : "off")} again", slappy.Enabled == powerWas);
                if (slappy.Enabled != powerWas) slappy.SetEnabled(powerWas);
                phase = 21;
                phaseAt = frame;
                break;
            case 21 when frame - phaseAt >= Frames:
                var rows = slappy.Now();
                var sync = slappy.Sync();
                Plugin.Log.Information($"SelfTest state: Slappy {(slappy.Enabled ? "on" : "off")}, {rows.Count} Right Now rows " +
                                       $"({string.Join(", ", rows.Select(r => r.Kind))}), target {(slappy.Target != null ? "yes" : "none")}, " +
                                       $"sync {sync.State}, {sync.PairsNear} pairs near");
                if (!WindowChecks)
                {
                    phase = 40;
                    phaseAt = frame;
                    break;
                }
                main.IsOpen = false;
                if (replacing()) setSlappyMainOpen(true);
                phase = 3;
                phaseAt = frame;
                break;
            case 3 when frame - phaseAt >= Frames:
                if (replacing())
                {
                    CatchResult("Slappy's main window replaced by ours", !slappyMainOpen() && main.IsOpen);
                    main.IsOpen = false;
                    openSlappyOwn();
                }
                else Plugin.Log.Information("SelfTest catch skipped: Replace Slappy's windows is off.");
                phase = 4;
                phaseAt = frame;
                break;
            case 4 when frame - phaseAt >= Frames:
                if (replacing())
                {
                    CatchResult("Open Slappy's own window stays open", slappyMainOpen() && !main.IsOpen);
                    setSlappyMainOpen(false);
                }
                phase = 5;
                phaseAt = frame;
                break;
            case 5 when frame - phaseAt >= Frames:
                if (replacing())
                {
                    setSlappyMainOpen(true);
                }
                phase = 6;
                phaseAt = frame;
                break;
            case 6 when frame - phaseAt >= Frames:
                if (replacing()) CatchResult("caught again after Slappy's own window closed", !slappyMainOpen() && main.IsOpen);
                setSlappyMainOpen(false);
                main.IsOpen = wasOpen;
                dpsWasOpen = dps.IsOpen;
                dps.IsOpen = false;
                if (replacing()) setSlappyDpsOpen(true);
                phase = 7;
                phaseAt = frame;
                break;
            case 7 when frame - phaseAt >= Frames:
                if (replacing()) CatchResult("Slappy's DPS window replaced by ours", !slappyDpsOpen() && dps.IsOpen);
                setSlappyDpsOpen(false);
                dps.IsOpen = dpsWasOpen;
                phase = 40;
                phaseAt = frame;
                break;
            case 40 when !sitBeside && frame - phaseAt >= Frames:
                phaseAt = frame;
                if (!sit.Step()) break;
                Plugin.Log.Information($"SelfTest theme {Theme.Current.Name}: {Fit.Measured - measuredBefore} texts measured, {Fit.TooLong - tooLongBefore} do not fit");
                CheckContrast();
                CheckRoundButtons();
                CheckControls();
                // catppuccin lays out like the default, only dalamud's moves things
                if (pass < (int)ThemeChoice.Dalamud)
                {
                    pass++;
                    (measuredBefore, tooLongBefore) = (Fit.Measured, Fit.TooLong);
                    Theme.Choice = (ThemeChoice)pass;
                    Theme.Grounds.Clear();   // else the last theme's windows count too
                    Plugin.Log.Information($"SelfTest theme: {Theme.Current.Name} (every window again)");
                    wasOpen = main.IsOpen;
                    main.SelectTab(0);
                    main.SizesDrawn.Clear();
                    main.IsOpen = true;
                    main.MeasureCatalogueNext = true;
                    StartSituational();
                    phase = 1;
                    break;
                }
                Theme.Choice = config.Theme;
                Fit.Measuring = false;
                Layout.Still = false;
                main.Closed = v2Closed;
                sit.Restore();
                main.SelectTab(tabWas);
                main.Settings.View = viewWas;
                main.IsOpen = mainOpenWas;
                config.CompactActions = compactWas;
                (config.ActionsGrouped, config.DpsTwoRows, config.BigStop, config.MainOrder) = userLayout;
                config.DpsIcons = userIcons;
                catchFailures += sit.CatchFailures;
                sit.CheckAskingSizes();
                settingsMissing += sit.SettingsMissing;
                var listed = ReflectionSlappy.Members.Select(m => $"{m.Owner}.{m.Name}").ToHashSet();
                var unlisted = slappy.Used.Where(u => !u.StartsWith("Tuple.", StringComparison.Ordinal) && !listed.Contains(u)).ToList();
                foreach (var u in unlisted) Plugin.Log.Warning($"SelfTest member UNLISTED {u}");
                Plugin.Log.Information($"SelfTest summary: {ok} members OK, {missing} missing, {optionalMissing} optional missing, " +
                                       $"{unlisted.Count} unlisted, {settingsMissing} settings missing, {needsNewer} settings need a newer Slappy, " +
                                       $"{slappy.Failures} member calls failed, {catchFailures} catch checks failed, " +
                                       $"{Fit.Measured} texts measured, {Fit.TooLong} do not fit, " +
                                       $"{sit.States} window states drawn, {sit.PanelFaults} side panel faults, {sit.DebugFaults} debug mode faults, {sit.AskingFaults} asking size faults, {phraseFaults} broken phrases, {greyFaults} greying wrong, {controlFaults} control faults");
                var took = (Environment.TickCount64 - startedAt) / 1000f;
                Plugin.Log.Information($"SelfTest frames: {frame - startFrame} in {took:0.0} s ({(frame - startFrame) / took:0} per second)");
                Plugin.Log.Information("SelfTest done");
                phase = 9;
                break;
        }
    }
}
#endif
