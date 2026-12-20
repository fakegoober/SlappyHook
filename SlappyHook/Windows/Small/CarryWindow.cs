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
/// everyone you carry. click a free place to pick your target up, a taken one to see who it is, right click
/// for the style or to put them down. slappy can't move someone to another place, so no dragging
/// </summary>
public sealed class CarryWindow : SmallWindow
{
    private int selectedSlot = -1;
    private HashSet<nint> seen = new();
    private readonly Dictionary<nint, string> askingNames = new();
    private readonly HashSet<nint> stoppedByUs = new();
    private (string Name, long Until)? saidNo;

    public IReadOnlyList<CarryPlace>? TestPlaces { get; set; }
    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (new Ui.KeyBlock.KeyLine[] { new(13, Words.KeyWord) }, "/slappy carry", null);

    public override bool Testing => TestPlaces != null;
    protected override bool CloseWhenEmpty => true;

    public CarryWindow(ISlappy slappy) : base(slappy, Words.CarryTitle, "SlappyHookCarry", 236) { }

    public void OpenFor(int slot)
    {
        EndDebug();
        selectedSlot = slot;
        IsOpen = true;
    }

    public override string[] SampleNames => Samples.Carry.Select(x => x.Name).Append(Words.DebugGposeStates[1]).ToArray();

    protected override void ApplySample(int index)
    {
        TestScene = index == Samples.Carry.Length;
        TestPlaces = TestScene ? Array.Empty<CarryPlace>() : Samples.Carry[index].Places;
        selectedSlot = -1;
    }

    protected override void ClearSample()
    {
        TestPlaces = null;
        TestScene = false;
        selectedSlot = -1;
    }

    protected override bool FixedWidth => SceneShown;

    protected override void ResetTracking()
    {
        seen = new HashSet<nint>();
        askingNames.Clear();
        stoppedByUs.Clear();
        saidNo = null;
    }

    protected override IEnumerable<string> Labels => SceneShown ? new[] { Words.SceneCarry.From, Words.SceneCarry.To } : new[] { Words.Style };

    private IReadOnlyList<CarryPlace> Places() => TestPlaces ?? slappy.CarryPlaces();
    private string? TargetName => Testing ? "Carol" : slappy.Target?.First;

    private bool SaidNoNow => saidNo is { } no && Environment.TickCount64 < no.Until;

    private void Track(IReadOnlyList<CarryPlace> places)
    {
        var now = places.Select(p => p.Who.Actor).ToHashSet();
        foreach (var p in places)
        {
            if (!seen.Contains(p.Who.Actor)) selectedSlot = p.Slot;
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

    private void DrawPlace(CarryPlace? p, int slot, PlaceCell cell, Vector2 size)
    {
        var input = Ui.Places.Draw(cell, size);
        if (p == null)
        {
            if (input.Click && TargetName != null && !Testing) slappy.PickUp(slot);
            return;
        }
        if (input.Click) selectedSlot = slot;
        if (input.RightClick) ImGui.OpenPopup("##menu" + cell.Id);
        using var popup = ImRaii.Popup("##menu" + cell.Id);
        if (!popup) return;
        if (!p.Asking)
        {
            Styles.CarryMenu(slappy, p, Testing);
            ImGui.Separator();
        }
        if (ImGui.Selectable(p.Asking ? Words.StopAskingWho(p.Who.First) : Words.PutDown(p.Who.First))) PutDown(p);
    }

    private void PutDown(CarryPlace p)
    {
        if (Testing) return;
        stoppedByUs.Add(p.Who.Actor);
        slappy.PutDown(p);
    }

    protected override bool HasSomeone => SceneShown || Places().Count > 0;

    public override bool Shows(NowRow row) => selectedSlot == row.Slot;

    protected override (float Left, float Right) ColumnNeeds()
    {
        float Need(int column) => Places().Where(p => p.Slot % 2 == column).Select(p => NameNeed(p.Who)).DefaultIfEmpty(0).Max();
        return (Need(0), Need(1));
    }

    protected override float WordsNeed() => new[]
    {
        PillsNeed(H + Gap, Words.PickUp, Words.StopAsking), Styles.ComboNeed(Styles.Carry(slappy).Select(x => x.Name)),
        Words.CarryMoveAxes.Max(a => BarNeed(a, "%.2f m", -2, 2)), Words.CarryTurnAxes.Max(a => BarNeed(a, "%.0f°", -180, 180)),
    }.Max();

    protected override void Body()
    {
        if (SceneShown)
        {
            ScenePosed();
            return;
        }
        var places = Places();
        Track(places);
        if (places.All(p => p.Slot != selectedSlot) && !SaidNoNow) selectedSlot = places.OrderBy(p => p.Slot).FirstOrDefault()?.Slot ?? -1;
        var target = TargetName;
        for (var slot = 0; slot < 4; slot++)
        {
            if (slot % 2 == 0) ImGui.SetCursorPosX(left);
            else ImGui.SameLine(left + ColumnWidth(0) + Gap);
            var p = places.FirstOrDefault(x => x.Slot == slot);
            var cell = p == null
                ? Cell($"c{slot}", null, Words.EmptyPlace, false, Words.PickUpHere(target), enabled: NoTarget.Ready(target != null))
                : Cell($"c{slot}", p.Who, "", slot == selectedSlot, Words.CarryPlaceTip(p, Styles.CarryName(slappy, p.Style)),
                    p.Asking ? FontAwesomeIcon.HourglassHalf : null);
            DrawPlace(p, slot, cell, new Vector2(ColumnWidth(slot % 2), H));
        }
        ImGui.Dummy(new Vector2(1, 0));
        var sel = places.FirstOrDefault(x => x.Slot == selectedSlot);
        var free = Enumerable.Range(0, 4).FirstOrDefault(i => places.All(x => x.Slot != i), -1);
        PillRow(H + Gap,
            ("##pickup", Words.PickUp, (free < 0 ? Words.CarryFull : Words.PickUpTip(target)) + "\n" + Words.RightClickPosition, NoTarget.Ready(target != null) && free >= 0,
                () => { if (target != null && !Testing) slappy.PickUp(free); }, () => TogglePart(Words.Position)),
            ("##down", sel?.Asking == true ? Words.StopAsking : Words.PutDownShort,
                sel == null ? Words.NobodyCarriedTip : sel.Asking ? Words.StopAskingWho(sel.Who.First) + ". " + Words.StopAskingTip : Words.PutDown(sel.Who.First) + ".",
                sel != null, () => PutDown(sel!), null));
        ImGui.SameLine(left + W - H);
        if (Icon("##everyone", FontAwesomeIcon.AngleDoubleDown, places.Count > 1 ? Words.PutEveryoneDownTip : Words.PutEveryoneDown + ".", places.Count > 1) && !Testing)
        {
            foreach (var x in places) stoppedByUs.Add(x.Who.Actor);
            slappy.PutEveryoneDown();
        }
        ImGui.Dummy(new Vector2(1, 0));
        ImGui.SetCursorPosX(left);
        if (sel is { Asking: false }) Styles.CarryCombo("##style", slappy, sel, W, Testing);
        else if (sel == null && saidNo is { } no && SaidNoNow) SaidNoRow(no.Name);
        else EmptyCombo("##style", W, sel != null ? Words.NotYetYes(sel.Who.First) : Words.Style + ". " + Words.NobodyCarriedTip);

        var here = sel is { Asking: false } ? sel : null;
        var pos = here == null || Testing ? null : slappy.CarryPosition(here);
        var moved = pos is { } x0 && (x0.Move != Vector3.Zero || x0.Turn != Vector3.Zero);
        Parts(new[] { KeysPart(), new Part(Words.Position, Words.PositionTip, () => PositionPart(here, pos)) },
            (moved, Words.CarryResetTip, () => slappy.SetCarryPosition(here!, Vector3.Zero, Vector3.Zero, true)));
    }

    /// <summary>gpose: carries between two characters, the picked one's style and position (SettingsWindow.cs:1418)</summary>
    private void ScenePosed()
    {
        var picked = ScenePart(SceneKind.Carry, Words.SceneCarry, Styles.Carry(slappy));
        var pos = picked == null || Testing ? null : slappy.ScenePosition(picked);
        var moved = pos is { } x0 && (x0.Move != Vector3.Zero || x0.Turn != Vector3.Zero);
        Parts(new[] { new Part(Words.Position, Words.PositionTip, () => PositionPart(picked != null, picked == null ? Words.ScenePickRow : null, pos,
                (m, t, _) => slappy.SetScenePosition(picked!, m, t))) },
            (moved, Words.CarryResetTip, () => slappy.SetScenePosition(picked!, Vector3.Zero, Vector3.Zero)));
    }

    protected override void MeasureCatalogue() => MeasureScene(Words.SceneCarry);

    private void PositionPart(CarryPlace? p, (Vector3 Move, Vector3 Turn)? at) =>
        PositionPart(p != null, p == null ? Words.PickUpFirst : null, at, (m, t, save) => slappy.SetCarryPosition(p!, m, t, save));

    /// <summary>why is the tooltip while it's greyed</summary>
    private void PositionPart(bool someone, string? why, (Vector3 Move, Vector3 Turn)? at, Action<Vector3, Vector3, bool> set)
    {
        var (move, turn) = at ?? (Vector3.Zero, Vector3.Zero);
        var enabled = someone && (at != null || Testing);
        var tip = why ?? Words.CtrlClickType;
        bool changed = false, save = false;
        for (var axis = 0; axis < 6; axis++)
        {
            var turning = axis >= 3;
            var v = turning ? turn : move;
            var value = v[axis % 3];
            if (BarRow($"##pos{axis}", turning ? Words.CarryTurnAxes[axis - 3] : Words.CarryMoveAxes[axis], ref value, turning ? -180 : -2, turning ? 180 : 2,
                    turning ? "%.0f°" : "%.2f m", tip, enabled, turning ? new ResetTo(0, "%.0f°") : new ResetTo(0, "%.2f m")))
            {
                v[axis % 3] = value;
                if (turning) turn = v;
                else move = v;
                changed = true;
            }
            save |= EditDone;
        }
        if (Testing || !enabled || !(changed || save)) return;
        set(move, turn, save);
    }
}
