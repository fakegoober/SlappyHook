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

/// <summary>the look, and how to change it</summary>
internal sealed record LookSubject(LeashLook Look, Action<LeashLook> Set);

/// <summary>
/// type, metal and handle colour for leashes in gpose, next to the leash window. it's as wide as slappy's
/// nine handle colours
/// </summary>
public sealed class LeashLookPanel : SidePanel
{
    private readonly LeashWindow leash;

    internal LeashLookPanel(ISlappy slappy, LeashWindow leash) : base(slappy, leash, Words.LookTitle, "SlappyHookLeashLook", 230)
    {
        this.leash = leash;
    }

    protected override IEnumerable<string> Labels => new[] { Words.Type };

    protected override bool HasContent => leash.Subject != null;

    protected override void PanelBody()
    {
        if (leash.Subject is not { } s) return;
        Look(s);
    }

    private void Look(LookSubject s)
    {
        var look = s.Look;
        var types = Testing ? new[] { ("chain", "Chain"), ("cuffs", "Handcuffs"), ("nipple", "Nipple chain") } : slappy.LeashTypes();
        if (types.Count > 0)
        {
            Label(Words.Type);
            var names = types.Select(t => t.Name).ToList();
            var w = ControlWidth - H - Gap;
            Fit.CheckWidth("leash type dropdown, longest option", Styles.ComboNeed(names), w);
            ImGui.SetNextItemWidth(w);
            var current = types.FirstOrDefault(t => t.Id == look.Type).Name ?? look.Type;
            using (var combo = Gui.Combo("##type", current))
            {
                if (combo)
                    foreach (var (id, name) in types)
                        if (ImGui.Selectable(name, id == look.Type) && id != look.Type) s.Set(look with { Type = id });
            }
            Close();
        }
        var metals = Testing
            ? new[] { ("steel", "Steel", Theme.SampleSteel), ("gold", "Gold", Theme.SampleGold), ("a", "Silver", Theme.SampleSteel), ("b", "Rose gold", Theme.SampleGold),
                      ("c", "Copper", Theme.SampleGold), ("d", "Black", Theme.SampleBlack), ("e", "Default", Theme.SampleSteel) }
            : slappy.LeashMetals();
        ImGui.SetCursorPosX(left);
        if (types.Count > 0) Dim(Words.Metal, W);
        else
        {
            RowText(Words.Metal, dim: true);
            Close();
        }
        ImGui.SetCursorPosX(left);
        for (var i = 0; i < metals.Count; i++)
        {
            if (i > 0) ImGui.SameLine(0, Gap);
            var (id, name, colour) = metals[i];
            if (Ball($"##metal{i}", colour, id == look.Metal, name)) s.Set(look with { Metal = id });
        }
        Fit.CheckWidth("metal balls", metals.Count * (22 * S + Gap) - Gap, W);
        var handles = Testing
            ? Enumerable.Range(0, 8).Select(i => (i == 0 ? "Brown" : $"Colour {i}", i == 0 ? (Vector3?)null : Theme.SampleBlack)).ToArray()
            : slappy.HandleColours();
        ImGui.SetCursorPosX(left);
        // slappy has no handle colour on the default metal, so it's greyed
        var plain = look.Metal == "classic";
        Dim(Words.HandleColour, W);
        Tip(plain ? Words.HandleColourDefaultTip : Words.HandleColourTip);
        ImGui.SetCursorPosX(left);
        using var greyed = ImRaii.Disabled(plain);
        for (var i = 0; i < handles.Count; i++)
        {
            if (i > 0) ImGui.SameLine(0, Gap);
            var (name, colour) = handles[i];
            var on = Same(colour, look.Handle);
            if (Ball($"##handle{i}", colour, on && !plain, plain ? Words.HandleColourDefaultTip : name)) s.Set(look with { Handle = colour });
        }
        Fit.CheckWidth("handle balls", handles.Count * (22 * S + Gap) - Gap, W);
    }

    /// <summary>at the end of the first row</summary>
    private void Close()
    {
        ImGui.SameLine(left + W - H);
        if (Icon("##close", FontAwesomeIcon.Times, Words.HideLook, size: H)) IsOpen = false;
    }

    internal static bool Same(Vector3? a, Vector3? b) => a is { } x && b is { } y ? Vector3.Distance(x, y) < 0.01f : a == null && b == null;

    protected override void MeasureCatalogue()
    {
        Fit.Check(Words.Metal, W - H - Gap);
        Fit.Check(Words.HandleColour, W);
        foreach (var l in Labels) Fit.Check(l, Col - Gap * 2);
    }
}
