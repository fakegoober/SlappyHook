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
/// slappy's configure holes in the dps window: the spots of the character being edited, picked by clicking on them and
/// tuned with slappy's sliders. its see-through and markers only last while the section is drawn
/// </summary>
public sealed class DpsHoles
{
    private readonly ISlappy slappy;
    private readonly SettingsDrawer drawer;
    private readonly DpsGpose gpose;

    /// <summary>slappy's order in its window</summary>
    private static readonly int[] Order = { 0, 2, 1 };
    private static readonly string[] PlaceOf = { "Pussy", "Ass", "Mouth" };

    /// <summary>slappy's index</summary>
    private int place;
    private readonly Dictionary<nint, (HoleSnapshot Holes, string What)> undo = new();
    private (HoleSnapshot Holes, int Place, nint Actor, Vector3 At)? armed;
    private bool drawn, wasDrawn, applied;
    private readonly Ctrl[]?[] lists = new Ctrl[]?[3];

    /// <summary>samples from the self test, nothing is sent</summary>
    public bool Testing { get; set; }
    public int Sample { get; set; }

    /// <summary>sample window, nothing is sent</summary>
    public bool DryRun { get; set; }

    private bool NoWrites => Testing || DryRun;

    public DpsHoles(ISlappy slappy, SettingsDrawer drawer, DpsGpose gpose)
    {
        this.slappy = slappy;
        this.drawer = drawer;
        this.gpose = gpose;
    }

    public bool Here => Testing ? Sample != 6 : slappy.HolesHere;

    private bool Picking => Testing ? Sample == 1 : armed != null && slappy.HolePicking == place;

    private nint Actor => slappy.HoleActor;

    private string? Who => Testing ? (Sample == 3 ? "Alexandria Moonwhisper" : null) : gpose.EditingName();

    public static IReadOnlyList<string> SamplePositions(int sample) => sample == 5 ? Array.Empty<string>() : new[] { "Bed", "Chair by the window" };

    /// <summary>the section's body, after the editing bar</summary>
    public void Draw(float width, Action<float> positionsRow)
    {
        if (!wasDrawn && !Testing) Opened();
        if (Testing) place = Sample switch { 1 => 2, _ => 0 };
        Follow();
        if (Testing ? Sample == 4 : slappy.HoleLalafell)
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
            Gui.TxtDim(Words.HoleLalafell);
            ImGui.PopTextWrapPos();
            drawn = true;
            return;
        }
        positionsRow(width);
        ImGui.Dummy(new Vector2(1, Gap));
        var keep = drawer.KeepOrder;
        drawer.KeepOrder = true;
        try { drawer.Draw(ListFor(place), width); }
        finally { drawer.KeepOrder = keep; }
        if (!NoWrites)
        {
            slappy.HoleShow(place);
            slappy.HoleSeeThroughApply();
            applied = true;
        }
        drawn = true;
    }

    /// <summary>the place in use, else the last one</summary>
    private void Opened()
    {
        foreach (var p in Order)
            if (slappy.HoleInUse(p)) { place = p; break; }
    }

    /// <summary>a click that ended picking goes to undo, a cancel doesn't</summary>
    private void Follow()
    {
        if (armed is not { } a || NoWrites || slappy.HolePicking == a.Place) return;
        armed = null;
        if (slappy.HolePicking < 0 && At(a.Place) != a.At) undo[a.Actor] = (a.Holes, Words.HoleClicked(PlaceOf[a.Place]));
    }

    private Vector3 At(int p) => new(slappy.HoleValue(p, "At", 0), slappy.HoleValue(p, "At", 1), slappy.HoleValue(p, "At", 2));

    private void Choose(int p)
    {
        if (p == place) return;
        if (armed != null) Stop();
        place = p;
    }

    private void Stop()
    {
        if (armed == null) return;
        armed = null;
        if (!NoWrites) slappy.HolePick(-1);
    }

    /// <summary>a step back to what was there before</summary>
    private void Remember(string what)
    {
        if (!NoWrites && slappy.TakeHoles() is { } now) undo[Actor] = (now, what);
    }

    public void LoadPositions(int index, string name)
    {
        if (NoWrites) return;
        Remember(Words.HolePositionsLoaded(name));
        slappy.LoadHolePreset(index);
    }

    /// <summary>at the end of every frame: a section that wasn't drawn lets go of the see-through and picking</summary>
    public void FrameEnd()
    {
        if (!drawn && wasDrawn) Cleanup();
        wasDrawn = drawn;
        drawn = false;
    }

    public void Cleanup()
    {
        Stop();
        if (applied) slappy.HoleSeeThroughOff();
        applied = false;
    }

    /// <summary>for the self test</summary>
    public bool Applied => applied;

    private Ctrl[] ListFor(int p)
    {
        if (lists[p] is { } cached) return cached;
        var list = new List<Ctrl>
        {
            new()
            {
                Kind = CtrlKind.Choice, Label = Words.HolePlace, Id = "place", Dropdown = true, Choices = Words.HolePlaces, Tip = Words.HolePlaceTip,
                GetChoice = _ => Array.IndexOf(Order, place), SetChoice = (_, i) => Choose(Order[i]),
            },
            new() { Kind = CtrlKind.Custom, Label = "Set", Id = "set", Custom = (_, w) => SetRow(w), MeasureCustom = (_, w) => MeasureSetRow(w) },
            new()
            {
                Kind = CtrlKind.Slider, Label = Words.SeeThrough, Id = "seethrough", Min = 0, Max = 85, Scale = 100, Format = "%.0f%%", Reset = 0.3f,
                Tip = Words.SeeThroughTip, GetFloat = () => Testing ? 0.3f : slappy.HoleSeeThrough,
                SetFloat = v => { if (!NoWrites) slappy.HoleSeeThrough = v; },
            },
            new()
            {
                Kind = CtrlKind.Check, Label = "Show the test toy", Id = "toy", Tip = Words.HoleToyTip,
                GetBool = s => s.TestToyShown, SetBool = (s, on) => s.ShowTestToy(on),
            },
            new() { Kind = CtrlKind.Group, Label = Words.HoleStart, Id = "start" },
            Slider(p, "start.inout", "In / out", "InOut", -1, 5),
            Slider(p, "start.x", "Left / right", "StartBy", 0, 5),
            Slider(p, "start.y", "Up / down", "StartBy", 1, 5),
            Slider(p, "start.z", "Forward / back", "StartBy", 2, 5),
            new() { Kind = CtrlKind.Group, Label = Words.HoleMiddle, Id = "middle" },
            Slider(p, "mid.along", "How far to the end", "MidAlong", -1, 0),
            Slider(p, "mid.x", "Left / right", "Mid", 0, 15),
            Slider(p, "mid.y", "Up / down", "Mid", 1, 15),
            Slider(p, "mid.z", "Forward / back", "Mid", 2, 15),
            new() { Kind = CtrlKind.Group, Label = Words.HoleEnd(p == 2), Id = "end" },
            Slider(p, "end.x", "Left / right", "Inside", 0, 15),
            Slider(p, "end.y", "Up / down", "Inside", 1, 25),
            Slider(p, "end.z", "Forward / back", "Inside", 2, 20),
        };
        var ready = list.All(c => c.Kind != CtrlKind.Slider || c.Reset != null);
        var array = list.ToArray();
        if (ready && !Testing) lists[p] = array;
        return array;
    }

    /// <summary>slappy's slider: cm either way, or how far along in %. right click goes back to the place's own default</summary>
    private Ctrl Slider(int p, string id, string label, string part, int axis, float cm)
    {
        var along = cm == 0;
        return new Ctrl
        {
            Kind = CtrlKind.Slider, Label = label, Id = id, Scale = 100, Min = along ? 5 : -cm, Max = along ? 95 : cm,
            Format = along ? "%.0f%%" : "%.1f cm", Reset = slappy.HoleDefault(p, part, axis),
            GetFloat = () => slappy.HoleValue(p, part, axis),
            SetFloat = v => { if (!NoWrites) slappy.SetHoleValue(p, part, axis, v); },
        };
    }

    private void SetRow(float width)
    {
        var picking = Picking;
        var who = Who;
        var room = width - 2 * (H + Gap) - Pad * 2;
        var text = picking ? Words.HoleClick(who) : Words.HoleSet(who);
        var cut = false;
        if (who != null)
        {
            var before = (picking ? Words.HoleClick("") : Words.HoleSet(""));
            text = Fit.Phrase(before, who, "", room, out cut);
        }
        else Fit.Check(text, room);
        if (Button("##holeset", null, text, new Vector2(ButtonWidth(null, text), H)) && !NoWrites)
        {
            if (picking) Stop();
            else if (slappy.TakeHoles() is { } now)
            {
                armed = (now, place, Actor, At(place));
                slappy.HolePick(place);
            }
        }
        Tip((cut ? who + "\n" : "") + Words.HoleSetTip);
        var isDefault = !Testing && slappy.HoleIsDefault(place);
        ImGui.SameLine(0, Gap);
        if (Icon("##holereset", FontAwesomeIcon.UndoAlt, isDefault ? Words.AlreadyDefault : Words.HoleReset, enabled: !isDefault) && !NoWrites)
        {
            Remember(Words.HoleWasReset(PlaceOf[place]));
            slappy.ResetHole(place);
        }
        var step = Testing ? (Sample == 2 ? Words.HoleClicked(PlaceOf[2]) : null) : undo.TryGetValue(Actor, out var u) ? u.What : null;
        ImGui.SameLine(0, Gap);
        if (Icon("##holeundo", FontAwesomeIcon.Undo, step == null ? Words.HoleNothingToUndo : Words.HoleUndo(step), enabled: step != null) && !NoWrites
            && undo.Remove(Actor, out var back))
        {
            Stop();
            slappy.PutHoles(back.Holes);
        }
    }

    private static void MeasureSetRow(float width)
    {
        var room = width - 2 * (H + Gap) - Pad * 2;
        foreach (var t in new[] { Words.HoleSet(null), Words.HoleClick(null) }) Fit.Check(t, room);
        // the name is cut, the words around it aren't
        Fit.CheckWidth("hole set, name cut", Fit.Width(Words.HoleClick("")) + Fit.Width(Fit.Ellipsis) * 4, room);
        foreach (var t in new[] { Words.HoleSetTip, Words.AlreadyDefault, Words.HoleReset, Words.HoleNothingToUndo,
                     Words.HoleUndo(Words.HolePositionsLoaded("Chair by the window")), Words.HolePlaceTip, Words.SeeThroughTip, Words.HoleToyTip })
            foreach (var line in t.Split('\n')) Fit.CheckWrapped(line, 320 * S, 2);
        foreach (var p in PlaceOf)
            Fit.CheckWrapped(Words.HoleUndo(Words.HoleClicked(p)), 320 * S, 1);
        Fit.CheckWrapped(Words.HoleLalafell, width, 2);
    }

    /// <summary>the texts of every place, without drawing</summary>
    public void Measure(float width)
    {
        for (var p = 0; p < 3; p++) drawer.Measure(ListFor(p), width);
        foreach (var t in new[] { Words.HolePresetNone, Words.HolePresetEmpty, Words.HolePresetsMissing, Words.HolePresetTaken })
            Fit.CheckWrapped(t, width, 2);
        Fit.CheckWrapped(Words.DeleteHolePresetAsk("Chair by the window"), 300 * S, 2);
    }
}
