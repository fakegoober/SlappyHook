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
/// your two hands. click a free one to take your target's hand, a taken one to see who it is, right click
/// for styles or to let go, drag one onto the other to swap
/// </summary>
public sealed class HoldHandsWindow : SmallWindow
{
    private int selectedSide = -1;
    private HashSet<nint> seen = new();
    private readonly Dictionary<nint, string> askingNames = new();
    private readonly HashSet<nint> stoppedByUs = new();
    private (string Name, long Until)? saidNo;

    public HandPlace?[]? TestHands { get; set; }
    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (new Ui.KeyBlock.KeyLine[] { new(5, Words.KeyWord) }, "/slappy hold", null);

    public override bool Testing => TestHands != null;
    protected override bool CloseWhenEmpty => true;

    public HoldHandsWindow(ISlappy slappy) : base(slappy, Words.HoldTitle, "SlappyHookHoldHands", 300) { }

    public void OpenFor(int side)
    {
        EndDebug();
        selectedSide = side;
        IsOpen = true;
    }

    public override string[] SampleNames => Samples.Hold.Select(x => x.Name).Append(Words.DebugGposeStates[1]).ToArray();

    protected override void ApplySample(int index)
    {
        TestScene = index == Samples.Hold.Length;
        TestHands = TestScene ? new HandPlace?[2] : Samples.Hold[index].Hands;
        selectedSide = -1;
    }

    protected override void ClearSample()
    {
        TestHands = null;
        TestScene = false;
        selectedSide = -1;
    }

    protected override bool FixedWidth => SceneShown;

    /// <summary>gpose: hands held between two characters and the picked one's style (SettingsWindow.cs:1436)</summary>
    private void ScenePosed()
    {
        // slappy's gpose list is the side by side ones (GposeActions.cs:105)
        var styles = Enumerable.Range(0, slappy.HoldStyleCount(false)).Select(i => (i, Styles.HoldName(slappy, false, i))).ToList();
        ScenePart(SceneKind.Hold, Words.SceneHold, styles);
    }

    protected override void MeasureCatalogue() => MeasureScene(Words.SceneHold);

    protected override void ResetTracking()
    {
        seen = new HashSet<nint>();
        askingNames.Clear();
        stoppedByUs.Clear();
        saidNo = null;
    }

    protected override IEnumerable<string> Labels => SceneShown ? new[] { Words.SceneHold.From, Words.SceneHold.To } : Words.HoldAxes.Append(Words.Style);

    private HandPlace?[] Hands() => TestHands ?? slappy.HandPlaces();
    private string? TargetName => Testing ? "Carol" : slappy.Target?.First;

    private bool SaidNoNow => saidNo is { } no && Environment.TickCount64 < no.Until;

    private void Track(HandPlace?[] hands)
    {
        var now = hands.Where(h => h != null).Select(h => h!.Who.Actor).ToHashSet();
        foreach (var h in hands)
        {
            if (h == null) continue;
            if (!seen.Contains(h.Who.Actor)) selectedSide = h.Side;
            if (h.Asking) askingNames[h.Who.Actor] = h.Who.First;
            else askingNames.Remove(h.Who.Actor);
        }
        foreach (var (actor, name) in askingNames.ToList())
        {
            if (now.Contains(actor)) continue;
            askingNames.Remove(actor);
            if (!stoppedByUs.Remove(actor)) saidNo = (name, Environment.TickCount64 + 4000);
        }
        seen = now;
    }

    private static float SwapWidth => H;

    private bool CanMove(HandPlace h) => h.Mine || (!Testing && slappy.InChain(h));

    private string? SwapWhy(HandPlace?[] hands)
    {
        if (hands.All(h => h == null)) return Words.NobodyToSwap;
        var held = hands.FirstOrDefault(h => h != null && !CanMove(h));
        return held != null ? Words.OnlyTheyCanMove(held.Who.First) : null;
    }

    private void DrawHand(HandPlace?[] hands, HandPlace? h, int side, PlaceCell cell, Vector2 size)
    {
        var input = Ui.Places.Draw(cell, size, src => DropHint(hands, src, side));
        if (input.DroppedFrom != null && !Testing) slappy.SwapHands();
        if (h == null)
        {
            if (input.Click && TargetName != null && !Testing) slappy.TakeHand(side);
            return;
        }
        if (input.Click) selectedSide = side;
        if (input.RightClick) ImGui.OpenPopup("##menu" + cell.Id);
        using var popup = ImRaii.Popup("##menu" + cell.Id);
        if (!popup) return;
        if (!h.Asking)
        {
            Styles.HoldItems(slappy, h, hands, Testing);
            ImGui.Separator();
        }
        using (ImRaii.Disabled(!h.Mine))
            if (ImGui.Selectable(h.Asking ? Words.StopAskingWho(h.Who.First) : Words.LetGoHand(h.Who.First)) && h.Mine) LetGo(h);
        if (!h.Mine) Tip(Words.OnlyTheyLetGo(h.Who.First));
    }

    private static string? DropHint(HandPlace?[] hands, string src, int side)
    {
        var from = hands[src == "h0" ? 0 : 1];
        if (from == null) return null;
        var there = hands[side];
        return there != null ? Words.SwapHint(from.Who.First, there.Who.First) : $"Move {from.Who.First} to your {(side == 0 ? "left" : "right")} hand.";
    }

    private void LetGo(HandPlace h)
    {
        if (Testing) return;
        stoppedByUs.Add(h.Who.Actor);
        slappy.LetGo(h);
    }

    private static readonly ResetTo NudgeDefault = new(0, "%.2f m");

    protected override bool HasSomeone => SceneShown || Hands().Any(h => h != null);

    public override bool Shows(NowRow row) => selectedSide == row.Side;

    protected override float Between => SwapWidth + Gap * 2;

    private static FontAwesomeIcon? StateIcon(HandPlace h) => h.Asking ? FontAwesomeIcon.HourglassHalf : h.Paused ? FontAwesomeIcon.Pause : null;

    protected override (float Left, float Right) ColumnNeeds()
    {
        float Need(int side) => Hands()[side] is { } h ? NameNeed(h.Who) : 0;
        return (Need(0), Need(1));
    }

    protected override float WordsNeed() => new[]
    {
        PillsNeed(0, Words.Label(SlappyAction.HoldHands), Words.StopAsking), Styles.ComboNeed(Styles.HoldNames(slappy)),
        Words.HoldAxes.Max(a => BarNeed(a, "%.2f m", -2, 2)),
        MathF.Max(Fit.Width(Words.LeftHand), Fit.Width(Words.RightHand)) * 2 + 4 * Ui.Places.PadX + 12 * S + Between,
    }.Max();

    protected override void Body()
    {
        if (SceneShown)
        {
            ScenePosed();
            return;
        }
        var hands = Hands();
        Track(hands);
        if ((selectedSide is < 0 or > 1 || hands[selectedSide] == null) && !SaidNoNow) selectedSide = hands[0] != null ? 0 : hands[1] != null ? 1 : -1;
        var target = TargetName;
        var swapWhy = SwapWhy(hands);
        for (var side = 0; side < 2; side++)
        {
            ImGui.SetCursorPosX(left);
            if (side == 1)
            {
                ImGui.SameLine(left + ColumnWidth(0) + Gap);
                if (Icon("##swap", FontAwesomeIcon.ArrowsAltH, swapWhy ?? Words.SwapHandsTip, swapWhy == null, size: SwapWidth) && !Testing) slappy.SwapHands();
                ImGui.SameLine(0, Gap);
            }
            var h = hands[side];
            var cell = h == null
                ? Cell($"h{side}", null, side == 0 ? Words.LeftHand : Words.RightHand, false, Words.TakeHandIn(target, side), enabled: NoTarget.Ready(target != null), drop: swapWhy == null)
                : Cell($"h{side}", h.Who, "", side == selectedSide || (h.BothHands && h.Facing),
                    Words.HandPlaceTip(h, Styles.HoldName(slappy, h.Facing, Math.Max(0, h.Style))), StateIcon(h), drag: swapWhy == null, drop: swapWhy == null);
            DrawHand(hands, h, side, cell, new Vector2(ColumnWidth(side), H));
        }
        ImGui.Dummy(new Vector2(1, 0));
        var sel = selectedSide is >= 0 and <= 1 ? hands[selectedSide] : null;
        var free = hands[0] == null ? 0 : hands[1] == null ? 1 : -1;
        var n = sel?.Who.First ?? "";
        PillRow(0,
            ("##take", Words.Label(SlappyAction.HoldHands), (free < 0 ? Words.HandsFull : Words.TakeHandIn(target, free)) + "\n" + Words.RightClickPosition,
                NoTarget.Ready(target != null) && free >= 0, () => { if (target != null && !Testing) slappy.TakeHand(free); }, () => TogglePart(Words.Position)),
            ("##letgo", sel?.Asking == true ? Words.StopAsking : Words.LetGoShort,
                sel == null ? Words.NobodyToSwap : !sel.Mine ? Words.OnlyTheyLetGo(n) : sel.Asking ? Words.StopAskingWho(n) + ". " + Words.StopAskingTip : Words.LetGoHand(n) + ".",
                sel is { Mine: true }, () => LetGo(sel!), null));
        if (sel is { Paused: true }) Note(Words.PausedNote);
        ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorPosX(left);
        var here = sel is { Asking: false } ? sel : null;
        if (here != null) Styles.HoldCombo("##style", slappy, here, hands, W, Testing);
        else if (sel == null && saidNo is { } no && SaidNoNow) SaidNoRow(no.Name);
        else EmptyCombo("##style", W, sel != null ? Words.NotYetYes(n) : Words.Style + ". " + Words.NobodyToSwap);

        var pos = here != null && !Testing ? slappy.HoldPosition(here) : Vector2.Zero;
        Parts(new[] { KeysPart(), new Part(Words.Position, Words.WhereTheyStand, () => PositionPart(here, pos)) },
            (pos != Vector2.Zero, Words.HoldResetTip, () => slappy.SetHoldPosition(here!, Vector2.Zero, true)));
    }

    private void PositionPart(HandPlace? h, Vector2 pos)
    {
        var (min, max) = h != null && !Testing ? slappy.HoldRangeX(h) : (-2f, 2f);
        var tip = h != null ? Words.NudgeTip(h.Who.First) : Words.NobodyToSwap;
        bool changed = false, save = false;
        for (var axis = 0; axis < 2; axis++)
        {
            var v = pos[axis];
            if (BarRow($"##pos{axis}", Words.HoldAxes[axis], ref v, axis == 0 ? min : -2, axis == 0 ? max : 2, "%.2f m", tip, h != null, NudgeDefault))
            {
                pos[axis] = v;
                changed = true;
            }
            save |= EditDone;
        }
        if (h != null && !Testing && (changed || save)) slappy.SetHoldPosition(h, pos, save);
    }
}
