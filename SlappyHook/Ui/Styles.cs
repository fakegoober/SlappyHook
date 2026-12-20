using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

/// <summary>the carry and hold styles. the row, the window and the right click menu all use these</summary>
public static class Styles
{
    /// <summary>slappy's 18+ style (CarryData.cs:50), hidden with 18+ off</summary>
    public const int UpsideDown = 14;

    public static IReadOnlyList<(int Style, string Name)> Carry(ISlappy s) =>
        s.CarryStyleOrder().Where(i => i != UpsideDown || Windows.MainWindow.AdultOn).Select(i => (i, Words.CarryStyle(i, s.CarryStyleName(i)))).ToList();

    /// <summary>a style these two can't be posed in, the 18+ one with a lalafell (Carry.cs:317)</summary>
    private static bool Off(ISlappy s, int style, CarryPlace p) => style == UpsideDown && !s.CarryStyleOk(style, p.Who.Actor);

    private static void StyleItem(ISlappy s, CarryPlace p, int style, string name, bool dry)
    {
        var off = Off(s, style, p);
        using (ImRaii.Disabled(off))
            if (ImGui.Selectable(name, style == p.Style) && style != p.Style && !off && !dry) s.SetCarryStyle(p, style);
        if (off) Tip(Words.NotWithLalafell);
    }

    public static string CarryName(ISlappy s, int style) => Words.CarryStyle(style, s.CarryStyleName(style));

    // dry writes nothing

    /// <summary>the longest one has to fit</summary>
    public static float ComboNeed(IEnumerable<string> names) => names.DefaultIfEmpty("").Max(Fit.Width) + ImGui.GetFrameHeight() + FramePadX * 2;

    public static void CarryCombo(string id, ISlappy s, CarryPlace p, float width, bool dry = false)
    {
        var list = Carry(s);
        Fit.CheckWidth("carry style dropdown, longest option", ComboNeed(list.Select(x => x.Name)), width);
        ImGui.SetNextItemWidth(width);
        var pill = Theme.Current.PushPill();
        using var combo = Gui.Combo(id, CarryName(s, p.Style));
        Theme.PopPanel(pill);
        if (!combo) return;
        foreach (var (style, name) in list) StyleItem(s, p, style, name, dry);
    }

    public static void CarryMenu(ISlappy s, CarryPlace p, bool dry = false)
    {
        Gui.TxtDim(Words.StyleHeading);
        foreach (var (style, name) in Carry(s)) StyleItem(s, p, style, name, dry);
    }

    public static string HoldName(ISlappy s, bool facing, int index) => Words.HoldStyle(facing, index, s.HoldStyleName(facing, index));

    public static IEnumerable<string> HoldNames(ISlappy s) =>
        Enumerable.Range(0, s.HoldStyleCount(false)).Select(i => HoldName(s, false, i))
            .Concat(Enumerable.Range(0, s.HoldStyleCount(true)).Select(i => HoldName(s, true, i)));

    /// <summary>why face to face is greyed for this hand, null if it isn't</summary>
    public static string? FaceGrey(HandPlace h, HandPlace?[] hands)
    {
        if (!h.Mine) return Words.OnlyTheyCanFace(h.Who.First);
        var other = hands[1 - h.Side];
        if (other != null && other.Who.Actor != h.Who.Actor) return Words.OtherHandBusy;
        return null;
    }

    public static void HoldCombo(string id, ISlappy s, HandPlace h, HandPlace?[] hands, float width, bool dry = false)
    {
        Fit.CheckWidth("hold style dropdown, longest option", ComboNeed(HoldNames(s)), width);
        ImGui.SetNextItemWidth(width);
        var current = h.Style >= 0 ? HoldName(s, h.Facing, h.Style) : "";
        var pill = Theme.Current.PushPill();
        using var combo = Gui.Combo(id, current);
        Theme.PopPanel(pill);
        if (combo) HoldItems(s, h, hands, dry);
    }

    /// <summary>side by side, then face to face</summary>
    public static void HoldItems(ISlappy s, HandPlace h, HandPlace?[] hands, bool dry = false)
    {
        var grey = FaceGrey(h, hands);
        foreach (var facing in new[] { false, true })
        {
            Gui.TxtDim(facing ? Words.FaceToFace : Words.SideBySide);
            for (var i = 0; i < s.HoldStyleCount(facing); i++)
            {
                var off = facing != h.Facing && grey != null;
                using (ImRaii.Disabled(off))
                {
                    var on = h.Facing == facing && h.Style == i;
                    if (ImGui.Selectable($"{HoldName(s, facing, i)}##{(facing ? 'f' : 's')}{i}", on) && !on && !off && !dry) s.SetHoldStyle(h, facing, i);
                }
                if (off) Tip(grey);
            }
        }
    }
}
