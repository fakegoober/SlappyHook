using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// leashes or balloons: three places per hand, the selected one, and its settings. click a place to select
/// it, drag to move it, scroll for its length, right click for more
/// </summary>
public sealed partial class LeashWindow : SmallWindow
{
    private readonly Action openSlappyOwn;
    private nint selected;
    private HashSet<nint> seen = new();
    private readonly Dictionary<nint, string> askingNames = new();
    private readonly HashSet<nint> stoppedByUs = new();
    private (string Name, long Until)? saidNo;

    /// <summary>for the self test, null is slappy's own</summary>
    public IReadOnlyList<LeashPlace>? TestPlaces { get; set; }
    public bool TestInHand { get; set; }
    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf => Balloons
        ? (Array.Empty<Ui.KeyBlock.KeyLine>(), "/slappy balloon", Words.NoKeyMacro)
        : (new Ui.KeyBlock.KeyLine[] { new(14, Words.KeyWord) }, "/slappy leash", null);

    /// <summary>
    /// the balloon window, which isn't 18+. each shows only its own kind, and a place the other one has is
    /// greyed
    /// </summary>
    public bool Balloons { get; }

    public override bool Testing => TestPlaces != null;

    /// <summary>the look box next to it, for gpose</summary>
    public LeashLookPanel Panel { get; }

    public override SidePanel? Side => Balloons ? null : Panel;

    /// <summary>what the look box shows, null for nothing</summary>
    internal LookSubject? Subject { get; private set; }

    public LeashWindow(ISlappy slappy, Action openSlappyOwn, bool balloons = false)
        : base(slappy, balloons ? Words.BalloonTitle : Words.LeashTitle, balloons ? "SlappyHookBalloon" : "SlappyHookLeash", 284)
    {
        Balloons = balloons;
        this.openSlappyOwn = openSlappyOwn;
        Panel = new LeashLookPanel(slappy, this);
    }

    /// <summary>0 selects your next leash</summary>
    public void OpenFor(nint actor)
    {
        EndDebug();
        selected = actor;
        IsOpen = true;
    }

    public override string[] SampleNames => Samples.Leash.Select(x => x.Name).ToArray();

    protected override void ApplySample(int index)
    {
        var x = Samples.Leash[index];
        TestPlaces = x.Places;
        TestInHand = x.InHand;
        TestWalk = x.Walk;
        TestGposeLeash = x.Gpose;
        TestScene = x.Gpose;
        selected = 0;
    }

    protected override void ClearSample()
    {
        TestPlaces = null;
        TestInHand = false;
        TestWalk = 0;
        TestGposeLeash = false;
        TestScene = false;
        selected = 0;
        poseLook = null;
    }

    protected override void ResetTracking()
    {
        seen = new HashSet<nint>();
        askingNames.Clear();
        stoppedByUs.Clear();
        saidNo = null;
    }

    /// <summary>the only sample with something in the look box</summary>
    protected override int SideSample => Samples.LeashIndex("GPose");

    protected override IEnumerable<string> Labels =>
        new[] { Words.Holder, Words.Leashed, Words.InHand, Words.ChainLength, Words.ChainScale, Words.KeepsOffBody, Words.LeashVolume, Words.ChainMoving, Words.SceneBalloon.To };

    private bool GposeShown => !Balloons && ((slappy.InGpose && !Testing) || (Testing && TestGposeLeash));
    /// <summary>both kinds</summary>
    private IReadOnlyList<LeashPlace> AllPlaces() => TestPlaces ?? slappy.LeashPlaces();
    /// <summary>only this window's</summary>
    private IReadOnlyList<LeashPlace> Places() => AllPlaces().Where(p => p.Balloon == Balloons).ToList();
    private bool InHand => !Balloons && (Testing ? TestInHand : slappy.LeashInHand);
    private int WalkMode => Testing ? TestWalk : slappy.GetSetting("LeashMode", true) as int? ?? 0;
    private bool Free => WalkMode == 2;

    /// <summary>for the self test, 2 is free</summary>
    public int TestWalk { get; set; }

    /// <summary>as last drawn</summary>
    internal IReadOnlyList<LeashPlace> Shown { get; private set; } = Array.Empty<LeashPlace>();

    /// <summary>selects whoever is new, and shows a note when someone said no</summary>
    private void Track(IReadOnlyList<LeashPlace> places)
    {
        var now = places.Select(p => p.Who.Actor).ToHashSet();
        foreach (var p in places)
        {
            if (!seen.Contains(p.Who.Actor)) selected = p.Who.Actor;
            if (p.Asking) askingNames[p.Who.Actor] = p.Who.First;
            else askingNames.Remove(p.Who.Actor);
        }
        foreach (var (actor, name) in askingNames.ToList())
        {
            if (now.Contains(actor)) continue;
            askingNames.Remove(actor);
            if (!stoppedByUs.Remove(actor)) saidNo = (name, Environment.TickCount64 + 4000);
        }
        seen = now;
    }

    private static string Key(int side, int slot) => $"{side}{slot}";

    /// <summary>click, wheel, drop and right click</summary>
    private void DrawPlace(IReadOnlyList<LeashPlace> places, LeashPlace? p, int side, int slot, PlaceCell cell, Vector2 size)
    {
        var input = Ui.Places.Draw(cell, size, src => DropHint(places, src, side, slot));
        if (p != null)
        {
            if (input.Click) selected = selected == p.Who.Actor ? 0 : p.Who.Actor;   // click again for your next leash
            if (input.RightClick) ImGui.OpenPopup("##menu" + cell.Id);
            if (input.Wheel != 0 && !Testing) slappy.SetLength(p, p.Length + MathF.Sign(input.Wheel) * 0.05f);
            Menu(places, p, cell.Id);
        }
        if (input.DroppedFrom is { } from && Source(places, from) is { } moved && !Testing) slappy.MoveLeash(moved, side, slot);
    }

    private static LeashPlace? Source(IReadOnlyList<LeashPlace> places, string id) =>
        places.FirstOrDefault(x => Key(x.Side, x.Slot) == id);

    private static string? DropHint(IReadOnlyList<LeashPlace> places, string src, int side, int slot)
    {
        if (Source(places, src) is not { } from) return null;
        var there = places.FirstOrDefault(x => x.Side == side && x.Slot == slot);
        return there != null ? Words.SwapHint(from.Who.First, there.Who.First) : Words.MoveHint(from.Who.First, side, slot);
    }

    private void Menu(IReadOnlyList<LeashPlace> places, LeashPlace p, string id)
    {
        using var popup = ImRaii.Popup("##menu" + id);
        if (!popup) return;
        var n = p.Who.First;
        if (!p.Balloon && !p.Asking)
        {
            RowText(Words.Length);
            Tip(Words.LengthTip);
            ImGui.SameLine(0, Gap);
            var v = p.Length * 100;
            CheckSlider("menu length", "%.0f %%", 10, 100, MenuSliderWidth);
            if (Slider("##menulength", ref v, Free ? 10 : 30, 100, "%.0f %%", MenuSliderWidth, flags: ImGuiSliderFlags.AlwaysClamp) && !Testing)
                slappy.SetLength(p, v / 100);
            if (ResetMenu.Draw("menulength", SettingsDrawer.Show("%.0f %%", v), LengthDefault) && !Testing) slappy.SetLength(p, LengthDefault.Value / 100);
        }
        using (ImRaii.Disabled(p.Asking))
            if (ImGui.Selectable(Words.Yank) && !p.Asking && !Testing) slappy.Yank(p);
        Tip(p.Asking ? Words.NotYetYes(n) : Words.YankTip(n, p.Balloon));
        if (p.ClipMoved)
        {
            if (ImGui.Selectable(Words.ClipBack) && !Testing) slappy.ClipBack(p);
            Tip(Words.ClipBackTip);
        }
        Gui.TxtDim(Words.MoveTo);
        for (var slot = 0; slot < 3; slot++)
        for (var side = 0; side < 2; side++)
        {
            if (side == p.Side && slot == p.Slot) continue;
            var there = places.FirstOrDefault(x => x.Side == side && x.Slot == slot);
            var label = there != null ? Words.SwapWith(there.Who.First) : Words.PlaceName(side, slot);
            if (ImGui.Selectable($"{label}##to{side}{slot}") && !Testing) slappy.MoveLeash(p, side, slot);
        }
        ImGui.Separator();
        var end = p.Asking ? Words.StopAskingWho(n) : p.Balloon ? Words.BringDown(n) : Words.PutLeashAway(n);
        if (ImGui.Selectable(end)) PutAway(p);
    }

    private void PutAway(LeashPlace p)
    {
        if (Testing) return;
        stoppedByUs.Add(p.Who.Actor);
        slappy.PutAway(p);
    }

    /// <summary>lit while the box is open</summary>
    private void LookCog(string whose) => SideCog(whose + "\n" + Words.ShowLook, whose + "\n" + Words.HideLook);

    private static float MenuSliderWidth => 120 * S;

    /// <summary>in %, slappy's own default is 1 (Leash.cs:603)</summary>
    private static readonly ResetTo LengthDefault = new(100, "%.0f %%");

    private float GetF(string field, float fallback) =>
        Testing ? fallback : slappy.GetSetting(field, true) is { } v ? Convert.ToSingle(v) : fallback;

    private void SetS(string field, object value)
    {
        if (!Testing) slappy.SetSetting(field, value, main: true);
    }

    private bool openedByEquip;

    protected override bool FixedWidth => GposeShown || Balloons && SceneShown;

    public override void PreDraw()
    {
        WindowName = Balloons ? Words.BalloonTitle + "###SlappyHookBalloon" : Words.LeashTitle + "###SlappyHookLeash";
        base.PreDraw();
    }

    protected override bool HasSomeone => Places().Count > 0 || InHand || Balloons && SceneShown;

    public override bool Shows(NowRow row) => row.Who is { } who && selected == who.Actor;

    protected override (float Left, float Right) ColumnNeeds()
    {
        float Need(int side) => Places().Where(p => p.Side == side).Select(p => NameNeed(p.Who)).DefaultIfEmpty(0).Max();
        return (Need(0), Need(1));
    }

    protected override float WordsNeed() => new[]
    {
        PillsNeed(0, Words.Equip, Words.Unequip), PillsNeed(0, Words.Unclip, Words.BringDownShort), PillsNeed(0, Words.Unclip, Words.StopAsking),
        PillsNeed(0, Words.AddBalloon, Words.Yank), PillsNeed(0, Words.BringDownShort, Words.StopAsking),
        2 * MathF.Max(OpenerNeed(Words.Walking), OpenerNeed(Words.ChainAndLook)) + Gap, ChoiceNeed(Words.WalkShort), Fit.Width(Words.ClipHint),
        ColourSlab.RowNeed(Words.HandleColour, Words.LongestColour), ColourSlab.RowNeed(Words.LeatherColour, Words.LongestColour),
        BarNeed(Words.KeepsOffBody, "%.0f cm", 0, 50), BarNeed(Words.HowFarFromYou, "%.0f %%", 40, 100), BarNeed(Words.ChainLength, "%.0f %%", 10, 100),
        BarNeed(Words.LeashVolume, "%.0f %%", 0, 200),
    }.Max();

    protected override void PartClicked(string name)
    {
        openedByEquip = false;
        base.PartClicked(name);
    }

    protected override void Body()
    {
        if (!Testing) slappy.SyncHandLook();   // slappy only did this while its own window was open
        Subject = null;
        if (GposeShown)
        {
            Gpose();
            return;
        }
        if (Balloons && SceneShown)
        {
            // balloons between two characters (SettingsWindow.cs:1447)
            ScenePart(SceneKind.Balloon, Words.SceneBalloon, Array.Empty<(int, string)>());
            return;
        }
        var places = Places();
        Shown = places;
        Track(places);
        var sel = places.FirstOrDefault(p => p.Who.Actor == selected);
        var inHand = InHand;

        // left and right hand, or a note for a moment
        if (saidNo is { } no && Environment.TickCount64 < no.Until) SaidNoRow(no.Name, centred: true);
        else if (inHand) Head(Words.ClipHint, left, W, Theme.Current.Tint(Theme.Current.Dps));
        else
        {
            Head(Words.LeftHand, left, ColumnWidth(0));
            ImGui.SameLine();
            Head(Words.RightHand, left + ColumnWidth(0) + Gap, ColumnWidth(1));
        }
        for (var slot = 0; slot < 3; slot++)
        for (var side = 0; side < 2; side++)
        {
            if (side == 0) ImGui.SetCursorPosX(left);
            else ImGui.SameLine(left + ColumnWidth(0) + Gap);
            var p = places.FirstOrDefault(x => x.Side == side && x.Slot == slot);
            // greyed, says what's in it
            var other = p == null ? AllPlaces().FirstOrDefault(x => x.Side == side && x.Slot == slot && x.Balloon != Balloons) : null;
            var cell = other != null
                ? Cell(Key(side, slot), null, other.Balloon ? Words.HeldBalloon : Words.HeldLeash, false,
                    other.Balloon ? Words.HeldBalloonTip(other.Who.First) : Words.HeldLeashTip(other.Who.First), enabled: false)
                : p == null
                ? Cell(Key(side, slot), null, Words.EmptyPlace, false, Balloons ? Words.FreeBalloonTip : Words.FreeLeashTip, drop: true)
                : Cell(Key(side, slot), p.Who, "", p.Who.Actor == selected, Words.LeashPlaceTip(p),
                    p.Asking ? FontAwesomeIcon.HourglassHalf : p.Balloon ? Glyph.ForBalloon : null, drag: true, drop: true, wheel: !p.Balloon && !p.Asking);
            DrawPlace(places, p, side, slot, cell, new Vector2(ColumnWidth(side), H));
        }
        ImGui.Dummy(new Vector2(1, 0));
        if (Balloons)
        {
            BalloonButtons(places, sel);
            Parts(new[] { new Part(Words.RopeAndLook, Words.RopeAndLookTip, () => BalloonPart(sel)), KeysPart() });
            return;
        }
        Buttons(places, sel, inHand);
        Parts(new[]
        {
            new Part(Words.Walking, Words.WalkingTip, WalkingPart),
            new Part(Words.ChainAndLook, Words.ChainAndLookTip, () => ChainPart(places, sel, inHand)),
            KeysPart(),
        });
    }

    private void Buttons(IReadOnlyList<LeashPlace> places, LeashPlace? sel, bool inHand)
    {
        var full = places.Count >= 6;
        var n = sel?.Who.First ?? "";
        PillRow(0,
            ("##equip", inHand ? Words.Unequip : Words.Equip,
                (inHand ? Words.UnequipTip : full ? Words.EquipFull : Words.EquipTip) + "\n" + Words.EquipRightClick, inHand || !full, () => Equip(inHand),
                () =>
                {
                    openedByEquip = false;
                    TogglePart(Words.ChainAndLook);
                }),
            ("##yank", Words.Yank, sel == null ? Words.NothingSelectedLeash : sel.Asking ? Words.NotYetYes(n) : Words.YankTip(n, sel.Balloon),
                sel is { Asking: false }, () => { if (!Testing) slappy.Yank(sel!); }, null));
        var balloon = sel?.Balloon == true;
        PillRow(0,
            ("##unclip", Words.Unclip, sel == null ? Words.NothingSelectedLeash : sel.Asking ? Words.NotYetYes(n) : balloon ? Words.NoClipOnBalloons : Words.UnclipTip(n),
                sel is { Asking: false, Balloon: false }, () =>
                {
                    if (Testing) return;
                    stoppedByUs.Add(sel!.Who.Actor);
                    slappy.Unclip(sel);
                }, null),
            ("##away", sel?.Asking == true ? Words.StopAsking : balloon ? Words.BringDownShort : Words.PutAwayShort,
                sel == null ? Words.NothingSelectedLeash : sel.Asking ? Words.StopAskingWho(n) + ". " + Words.StopAskingTip : (balloon ? Words.BringDown(n) : Words.PutLeashAway(n)) + ".",
                sel != null, () => PutAway(sel!), null));
    }

    /// <summary>add, yank and bring down, or stop asking</summary>
    private void BalloonButtons(IReadOnlyList<LeashPlace> places, LeashPlace? sel)
    {
        var target = Testing ? "Carol" : slappy.Target?.First;
        var n = sel?.Who.First ?? "";
        PillRow(0,
            ("##addballoon", Words.AddBalloon, places.Count >= 6 ? Words.EquipFull : target != null ? Words.AddBalloonTip(target) : Words.TargetFirst,
                target != null && places.Count < 6, () => { if (!Testing) slappy.Run(SlappyAction.Balloon); }, null),
            ("##yank", Words.Yank, sel == null ? Words.NothingSelectedBalloon : sel.Asking ? Words.NotYetYes(n) : Words.YankTip(n, true),
                sel is { Asking: false }, () => { if (!Testing) slappy.Yank(sel!); }, null));
        PillRow(0,
            ("##away", sel?.Asking == true ? Words.StopAsking : Words.BringDownShort,
                sel == null ? Words.NothingSelectedBalloon : sel.Asking ? Words.StopAskingWho(n) + ". " + Words.StopAskingTip : Words.BringDown(n) + ".",
                sel != null, () => PutAway(sel!), null));
    }

    /// <summary>the rope, then the selected balloon's colours</summary>
    private void BalloonPart(LeashPlace? sel)
    {
        var size = Math.Clamp(GetF("LeashChainScale", 1), 0.5f, 2f) * 100;
        if (BarRow("##ropescale", Words.RopeScale, ref size, 50, 200, "%.0f %%", Words.SizeTip + "\n" + Words.CtrlClickType, true,
                DefaultOf("LeashChainScale", 100, "%.0f %%")))
            SetS("LeashChainScale", size / 100);
        var yank = Testing || slappy.GetSetting("LeashYankOnClick", true) is true;
        if (ToggleRow("##yank", Words.YankOnClick, ref yank, Words.YankOnClickTip)) SetS("LeashYankOnClick", yank);
        if (sel == null) return;
        Over(Fit.Phrase("", sel.Who.First, Words.WhoseLeash("", true), W - BarPad * 2, out _));
        Look(sel.Look, look => { if (!Testing) slappy.SetLook(sel, look); }, typeRow: false);
    }

    private void Equip(bool inHand)
    {
        if (!inHand && OpenPart != Words.ChainAndLook)
        {
            ShowPart(Words.ChainAndLook);
            openedByEquip = true;
        }
        else if (inHand && openedByEquip)
        {
            if (OpenPart == Words.ChainAndLook) ShowPart(null);
            openedByEquip = false;
        }
        if (Testing) return;
        if (inHand) slappy.Unequip();
        else slappy.Equip();
    }

    private void WalkingPart()
    {
        ImGui.SetCursorPosX(left);
        var mode = WalkMode;
        Fit.CheckWidth("walk modes", ChoiceNeed(Words.WalkShort), W);
        if (Choice("##walk", Words.WalkShort, ref mode, W, Words.WalkShortTips)) SetS("LeashMode", mode);
        var far = GetF("LeashDistanceScale", 1) * 100;
        if (BarRow("##far", Words.HowFarFromYou, ref far, 40, 100, "%.0f %%", Free ? Words.DistanceFree : Words.HowFarTip, !Free,
                DefaultOf("LeashDistanceScale", 100, "%.0f %%"))) SetS("LeashDistanceScale", far / 100);
        if (EditDone && !Testing && !Free) slappy.Relocate();
        var yank = Testing || slappy.GetSetting("LeashYankOnClick", true) is true;
        if (ToggleRow("##yank", Words.YankOnClick, ref yank, Words.YankOnClickTip)) SetS("LeashYankOnClick", yank);
    }

    private void ChainPart(IReadOnlyList<LeashPlace> places, LeashPlace? sel, bool inHand)
    {
        var leashes = places.Where(p => !p.Balloon && !p.Asking).ToList();
        var balloons = places.Any(p => p.Balloon);
        Over(Words.AllHeading(leashes.Count > 0 || !balloons, balloons), first: true);
        var min = Free ? 10f : 30f;
        var mixed = leashes.Select(l => MathF.Round(l.Length * 100)).Distinct().Count() > 1;
        var v = leashes.Count > 0 ? MathF.Max(leashes[0].Length * 100, min) : 100;
        if (BarRow("##chainlength", Words.ChainLength, ref v, min, 100, mixed ? Words.Mixed : "%.0f %%",
                leashes.Count > 0 ? Words.LengthOfAllSlider : Words.ChainLengthNone, leashes.Count > 0, LengthDefault) && !Testing)
            foreach (var l in leashes) slappy.SetLength(l, v / 100);
        var ropes = leashes.Count == 0 && balloons;
        var size = Math.Clamp(GetF("LeashChainScale", 1), 0.5f, 2f) * 100;
        if (BarRow("##chainscale", ropes ? Words.RopeScale : Words.ChainScale, ref size, 50, 200, "%.0f %%",
                (balloons && !ropes ? Words.SizeBothTip : Words.SizeTip) + "\n" + Words.CtrlClickType, true, DefaultOf("LeashChainScale", 100, "%.0f %%")))
            SetS("LeashChainScale", size / 100);
        var off = GetF("LeashClearance", 0.19f) * 100;
        if (BarRow("##keepsoff", Words.KeepsOffBody, ref off, 0, 50, "%.0f cm", Words.GapFromBodyTip + "\n" + Words.CtrlClickType, true,
                DefaultOf("LeashClearance", 100, "%.0f cm"))) SetS("LeashClearance", off / 100);

        if (Testing || slappy.HasSetting("SoundLeashVolume"))
        {
            var volume = GetF("SoundLeashVolume", 1) * 100;
            if (BarRow("##leashvolume", Words.LeashVolume, ref volume, 0, 200, "%.0f %%", Words.LeashVolumeTip + "\n" + Words.CtrlClickType, true,
                    DefaultOf("SoundLeashVolume", 100, "%.0f %%"))) SetS("SoundLeashVolume", volume / 100);
        }
        if (Testing || slappy.HasSetting("SoundChainMoving"))
        {
            var clink = Testing || slappy.GetSetting("SoundChainMoving", true) is true;
            if (ToggleRow("##chainclink", Words.ChainMoving, ref clink, Words.ChainMovingTip)) SetS("SoundChainMoving", clink);
        }

        var whose = sel != null ? Fit.Phrase("", sel.Who.First, Words.WhoseLeash("", sel.Balloon), W - BarPad * 2, out _) : inHand ? Words.LeashInYourHand : Words.NextLeash;
        Over(whose);
        if (sel != null) Look(sel.Look, look => { if (!Testing) slappy.SetLook(sel, look); }, typeRow: !sel.Balloon);
        else Look(Testing ? new LeashLook("chain", "steel", null) : slappy.NextLook, look => { if (!Testing) slappy.SetNextLook(look); }, typeRow: true);
        if (sel is not { ClipMoved: true, Asking: false }) return;
        ImGui.SetCursorPosX(left);
        if (Button("##clipback", null, Words.ClipBack, new Vector2(W, H)) && !Testing) slappy.ClipBack(sel);
        Tip(Words.ClipBackTip);
    }

    /// <summary>the type, then a row per colour</summary>
    private void Look(LeashLook look, Action<LeashLook> set, bool typeRow)
    {
        var types = Testing ? new[] { ("chain", "Chain"), ("cuffs", "Handcuffs"), ("nipple", "Nipple chain") } : slappy.LeashTypes();
        if (typeRow && types.Count > 0)
        {
            ImGui.SetCursorPosX(left);
            ImGui.SetNextItemWidth(W);
            using (var combo = Gui.Combo("##type", types.FirstOrDefault(t => t.Id == look.Type).Name ?? look.Type))
            {
                if (combo)
                    foreach (var (id, name) in types)
                        if (ImGui.Selectable(name, id == look.Type) && id != look.Type) set(look with { Type = id });
            }
            Tip(Words.Type);
        }
        var metals = Testing
            ? new[] { ("steel", "Steel", Theme.SampleSteel), ("gold", "Rose gold", Theme.SampleGold), ("d", "Black", Theme.SampleBlack) }
            : slappy.LeashMetals();
        var handles = Testing
            ? Enumerable.Range(0, 8).Select(i => (i == 0 ? "Brown" : $"Colour {i}", i == 0 ? (Vector3?)null : Theme.SampleBlack)).ToArray()
            : slappy.HandleColours();

        ImGui.SetCursorPosX(left);
        var metal = metals.FirstOrDefault(x => x.Item1 == look.Metal);
        var metalLabel = look.Type is "chain" or "thin" or "nipple" ? Words.ChainColour : Words.MetalColour;
        colours.Row(new ColourSlab.Menu(metalLabel,
                metals.Select(x => (x.Item2, (Vector3?)x.Item3, x.Item1 == look.Metal, (Action)(() => set(look with { Metal = x.Item1 })))).ToList(), null, null),
            metalLabel, metal.Item2 ?? Words.None, metal.Item2 == null ? null : metal.Item3, W, Words.MetalColourTip, null);

        // slappy has no handle colour on the default metal, so it's greyed
        var plain = look.Metal == "classic";
        var handle = handles.FirstOrDefault(h => LeashLookPanel.Same(h.Item2, look.Handle));
        var handleLabel = look.Type == "leather" ? Words.LeatherColour : Words.HandleColour;
        ImGui.SetCursorPosX(left);
        colours.Row(new ColourSlab.Menu(handleLabel,
                handles.Select(h => (h.Item1, h.Item2, LeashLookPanel.Same(h.Item2, look.Handle), (Action)(() => set(look with { Handle = h.Item2 })))).ToList(),
                look.Handle, c => { if (!LeashLookPanel.Same(c, look.Handle)) set(look with { Handle = c }); }),
            handleLabel, plain ? handles.FirstOrDefault().Item1 ?? Words.None : handle.Item1 ?? Words.OwnColour, plain ? null : look.Handle, W,
            look.Type == "leather" ? Words.LeatherColourTip : Words.HandleColourRowTip, plain ? Words.HandleColourDefaultTip : null, held: Testing);
    }

    private readonly ColourSlab colours = new("leash");

    /// <summary>something of ours is there</summary>
    public Func<Vector2, Vector2, bool>? Covered { get; set; }

    public override void PostDraw()
    {
        base.PostDraw();
        if (!GposeShown && DrawnFrame == ImGui.GetFrameCount()) colours.Draw(LastPos, LastSize, Self, Focused, Covered);
    }
}
