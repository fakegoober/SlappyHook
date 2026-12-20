using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// slappy's cage setup (Cages.cs) in the dps window: the pieces counted as a chastity cage, and where each one's hole and drip
/// point are. the points show on you while the section is drawn. always your own
/// </summary>
public sealed class DpsCages
{
    private readonly ISlappy slappy;
    private readonly SettingsDrawer drawer;
    private int picked = -1;
    private Cage? current;
    private Ctrl[]? editor;
    private string? asking;

    /// <summary>sample window, nothing is written</summary>
    public bool DryRun { get; set; }

    public DpsCages(ISlappy slappy, SettingsDrawer drawer)
    {
        this.slappy = slappy;
        this.drawer = drawer;
    }

    /// <summary>the same piece twice gets (1), (2), as in slappy</summary>
    private static string[] Names(IReadOnlyList<Cage> cages) => cages.Select((c, i) =>
    {
        var same = cages.Count(x => x.Name == c.Name);
        return same > 1 ? $"{c.Name} ({cages.Take(i + 1).Count(x => x.Name == c.Name)})" : c.Name;
    }).ToArray();

    public void Draw(float width)
    {
        Note(Words.CagesNote, width);
        if (slappy.Cages() is not { } cages)
        {
            Note(Words.MissingFeature, width);
            return;
        }
        if (picked >= cages.Count) picked = -1;
        current = picked >= 0 ? cages[picked] : null;
        var names = Names(cages);
        var x0 = ImGui.GetCursorPosX();
        var worn = Fit.Width(Words.CageWornNow) + Gap * 2;
        for (var i = 0; i < cages.Count; i++)
        {
            using var id = ImRaii.PushId("cage" + i);
            var c = cages[i];
            ImGui.SetCursorPosX(x0);
            var on = c.On;
            if (Gui.Check("##on", ref on) && !DryRun) slappy.SetCageOn(i, on);
            Tip(Words.CageOnTip);
            ImGui.SameLine(x0 + BoxWidth);
            var room = width - BoxWidth - worn - (picked == i ? H + Gap : 0);
            var name = Fit.Phrase("", names[i], "", room - FramePadX * 2, out var cut);
            using (Theme.Dimmed(!c.On))
                if (ImGui.Selectable(name + "##row", picked == i, ImGuiSelectableFlags.None, new Vector2(room, 0))) picked = i;
            if (cut) Tip(names[i]);
            if (c.Worn)
            {
                ImGui.SameLine(x0 + BoxWidth + room + Gap);
                TxtDim(Words.CageWornNow);
            }
            if (picked != i) continue;
            ImGui.SameLine(x0 + width - H);
            if (Icon("##remove", FontAwesomeIcon.Times, Words.RemoveCage)) { asking = names[i]; ImGui.OpenPopup("##removecage"); }
            RemoveAsk(i);
        }
        if (cages.Count == 0) TxtDim(Words.NoCages);
        ImGui.SetCursorPosX(x0);
        if (Button("##addcage", null, Words.AddCage, new Vector2(ButtonWidth(null, Words.AddCage), H)) && !DryRun)
        {
            slappy.AddCage();
            picked = cages.Count;
        }
        ImGui.Dummy(new Vector2(1, Gap));
        var keep = drawer.KeepOrder;
        drawer.KeepOrder = true;
        try { drawer.Draw(Editor(), width); }
        finally { drawer.KeepOrder = keep; }
        if (current != null) Markers(width);
    }

    private void RemoveAsk(int index)
    {
        using var popup = ImRaii.Popup("##removecage");
        if (!popup) return;
        Txt(Words.RemoveCageAsk(asking ?? ""));
        TxtDim(Words.CantUndo);
        if (Button("##removeyes", null, Words.RemoveCage, new Vector2(ButtonWidth(null, Words.RemoveCage), H), danger: true))
        {
            if (!DryRun) slappy.RemoveCage(index);
            picked = -1;
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##removeno", null, Words.Cancel, new Vector2(ButtonWidth(null, Words.Cancel), H))) ImGui.CloseCurrentPopup();
    }

    private void Markers(float width)
    {
        if (DryRun || slappy.CagePoints(picked) is not { } p) return;
        var draw = ImGui.GetForegroundDrawList();
        if (Plugin.GameGui.WorldToScreen(p.Hole, out var at))
        {
            draw.AddCircleFilled(at, 5 * S, Theme.CageHole);
            if (Plugin.GameGui.WorldToScreen(p.Hole + p.Way * 0.08f, out var ahead)) draw.AddLine(at, ahead, Theme.CageHole, 2 * S);
        }
        if (p.Drip is { } drip && Plugin.GameGui.WorldToScreen(drip, out var dripAt)) draw.AddCircleFilled(dripAt, 4 * S, Theme.CageDrip);
        if (current is { Worn: false }) Note(Words.CageNotWorn, width);
    }

    private string? NoneYet(ISlappy _) => current == null ? Words.PickCageFirst : null;

    private Ctrl Place(string id, string label, float range, string format, float reset, Func<Cage, float> get, Func<Cage, float, Cage> with) => new()
    {
        Kind = CtrlKind.Slider, Id = id, Label = label, Min = -range, Max = range, Format = format, Reset = reset, When = NoneYet,
        GetFloat = () => current is { } c ? get(c) : reset,
        SetFloat = v =>
        {
            if (current is not { } c || DryRun) return;
            var n = with(c, v);
            current = n;
            slappy.SetCagePlace(picked, n.Hole, n.Pitch, n.Yaw, n.Drip);
        },
    };

    /// <summary>labels and order as our own sliders: least to most. slappy's pitch is down and its yaw left, so both are turned round</summary>
    private Ctrl[] Editor()
    {
        // the body parts come from slappy, so it's made again once they're there
        var slots = slappy.CageSlots().Count;
        if (editor != null && slots == editorSlots) return editor;
        editorSlots = slots;
        return editor = MakeEditor();
    }

    private int editorSlots = -1;

    private Ctrl[] MakeEditor() => new[]
    {
        new Ctrl
        {
            Kind = CtrlKind.Choice, Id = "slot", Label = Words.CageBodyPart, Dropdown = true, When = NoneYet,
            Choices = slappy.CageSlots().Select(s => s.Name).DefaultIfEmpty("Legs").ToArray(),
            GetChoice = s => current is { } c ? s.CageSlots().Select(x => x.Slot).ToList().IndexOf(c.Slot) : -1,
            SetChoice = (s, i) => { if (!DryRun && i < s.CageSlots().Count) s.SetCageSlot(picked, s.CageSlots()[i].Slot); },
        },
        new Ctrl { Kind = CtrlKind.Custom, Id = "piece", Label = Words.CagePiece, Custom = (_, w) => Piece(w), MeasureCustom = (_, w) => MeasurePiece(w) },
        new Ctrl
        {
            Kind = CtrlKind.Button, Id = "worn", Label = Words.CageUseWorn, Text = Words.CageUseWorn, Tip = Words.CageUseWornTip, When = NoneYet,
            Click = s => s.CageFromWorn(picked),
        },
        new Ctrl { Kind = CtrlKind.Group, Id = "hole", Label = Words.CageHole },
        // slappy's starting values (Cages.cs:21-23)
        Place("hx", "Right / left", 25, "%.1f cm", 0, c => c.Hole.X, (c, v) => c with { Hole = c.Hole with { X = v } }),
        Place("hy", "Down / up", 25, "%.1f cm", -9, c => c.Hole.Y, (c, v) => c with { Hole = c.Hole with { Y = v } }),
        Place("hz", "Back / front", 25, "%.1f cm", 8, c => c.Hole.Z, (c, v) => c with { Hole = c.Hole with { Z = v } }),
        Place("pitch", "Aim down / up", 90, "%.0f°", -40, c => -c.Pitch, (c, v) => c with { Pitch = -v }),
        Place("yaw", "Aim left / right", 90, "%.0f°", 0, c => -c.Yaw, (c, v) => c with { Yaw = -v }),
        new Ctrl { Kind = CtrlKind.Group, Id = "drip", Label = Words.CageDrip },
        Place("dx", "Right / left", 10, "%.1f cm", 0, c => c.Drip.X, (c, v) => c with { Drip = c.Drip with { X = v } }),
        Place("dy", "Down / up", 10, "%.1f cm", 0, c => c.Drip.Y, (c, v) => c with { Drip = c.Drip with { Y = v } }),
        Place("dz", "Back / front", 10, "%.1f cm", 0, c => c.Drip.Z, (c, v) => c with { Drip = c.Drip with { Z = v } }),
    };

    private void Piece(float width)
    {
        var x0 = ImGui.GetCursorPosX();
        var why = NoneYet(slappy);
        ImGui.AlignTextToFramePadding();
        if (why != null) TxtDim(Words.CagePiece); else Txt(Words.CagePiece);
        Fit.Check(Words.CagePiece, drawer.Column);
        ImGui.SameLine(x0 + drawer.Column);
        var w = width - drawer.Column;
        if (slappy.Wardrobe() is not { } wardrobe)
        {
            TxtDim(Words.ClothesNotRead);
            return;
        }
        using (ImRaii.Disabled(why != null))
        {
            var c = current;
            var none = c == null || (c.Item == 0 && c.Name.Length == 0);
            if (ItemPicker.Draw("##cagepiece", c?.Slot ?? 7, c?.Item ?? 0, none ? Words.CagePickPiece : c!.Name, none, w, wardrobe, out var item, rightClickNothing: false)
                && !DryRun && c != null && item != 0)
                slappy.SetCagePiece(picked, item);
            if (why != null) Tip(why);
        }
        if (current is { NoModel: true }) TxtBad(Words.CageNoModel, width);
        else if (current is { Invisible: true }) TxtBad(Words.CageInvisible, width);
    }

    private void MeasurePiece(float width)
    {
        Fit.Check(Words.CagePiece, drawer.Column);
        Fit.Check(Words.CagePickPiece, ComboRoom(width - drawer.Column));
        Fit.CheckWrapped(Words.CageNoModel, width, 2);
        Fit.CheckWrapped(Words.CageInvisible, width, 2);
    }

    /// <summary>the texts, without drawing</summary>
    public void Measure(float width)
    {
        foreach (var t in new[] { Words.CagesNote, Words.MissingFeature, Words.CageNotWorn }) Fit.CheckWrapped(t, width, 3);
        Fit.Check(Words.NoCages, width);
        Fit.Check(Words.AddCage, width - Pad * 2);
        Fit.CheckWidth("cage worn now", Fit.Width(Words.CageWornNow) + Fit.Width(Fit.Ellipsis) * 4 + BoxWidth + H + Gap * 3, width);
        foreach (var t in new[] { Words.CageOnTip, Words.RemoveCage, Words.CageUseWornTip, Words.PickCageFirst }) Fit.CheckWrapped(t, 320 * S, 2);
        Fit.CheckWidth("remove cage ask", Fit.Width(Words.RemoveCageAsk("Alexandrine's Chastity Belt of the Moon (2)")), 480 * S);
        drawer.Measure(Editor(), width);
    }

    private static void Note(string text, float width)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        TxtDim(text);
        ImGui.PopTextWrapPos();
    }
}
