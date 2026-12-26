using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

// how a prop is held, its colours, and what pairs may do with yours (slappy 0.1.1933)
public sealed partial class PropsWindow
{
    private static readonly PropPose[] SmokePoses = Words.PropPoses.Select(p => new PropPose(p.Pose, p.Name, p.Tip)).ToArray();

    private void HeldHow(HeldProp p, IReadOnlyList<PropPose> poses)
    {
        if (poses.Count == 0) return;
        Over(Words.PropHeldHow);
        cell = 0;
        foreach (var pose in poses)
            if (Cell("##proppose" + pose.Pose, pose.Name, p.ByStraw ? Words.PropStraw : pose.Tip, lit: p.Pose == pose.Pose, enabled: !p.ByStraw)) slappy.SetPropPose(p, pose.Pose);
    }

    /// <summary>light it, pour it, give it, hold it to their lips. slappy says who's near enough and what fits</summary>
    private void ForThem(HeldProp p)
    {
        var all = Live ? slappy.PropForOthers(p) : Samples.PropForThem;
        for (var i = 0; i < all.Count; i++)
        {
            var one = all[i];
            // their name is in it, so it may be cut
            var text = Fit.Phrase("", one.Name, "", (W - Gap) / 2 - 12 * S, out var cut);
            var clicked = Cell("##propfor" + i, text, cut ? one.Name + "\n" + one.Tip : one.Tip);
            if (Live && (one.Hold ? ImGui.IsItemActivated() : clicked)) one.Do();
        }
    }

    /// <summary>a row for the sets that go together, and one for each part</summary>
    private void Paint(HeldProp p, PropPaint paint)
    {
        Over(Words.PropColours);
        var sets = paint.Sets.Prepend((Name: Words.PropAsItComes, Dyes: paint.Usual)).ToList();
        ImGui.SetCursorPosX(left);
        var ready = sets.Select(s => (s.Name, (Vector3?)PropPaint.At(s.Dyes, 0), Same(s.Dyes, paint.Now), (Action)(() => Put(s.Dyes)))).ToArray();
        colours.Row(new ColourSlab.Menu(Words.PropColours, ready, null, null), Words.PropColours, ready.FirstOrDefault(c => c.Item3).Name ?? Words.OwnColour,
            PropPaint.At(paint.Now, 0), W, Words.PropColoursTip, null);
        for (var i = 0; i < paint.Parts.Count; i++)
        {
            var part = i;
            var now = PropPaint.At(paint.Now, part);
            // the same colour is in several sets, the first one names it
            var known = new HashSet<Vector3>();
            var list = sets.Select(s => (s.Name, Colour: PropPaint.At(s.Dyes, part))).Where(c => known.Add(c.Colour))
                .Select(c => (c.Name, (Vector3?)c.Colour, LeashLookPanel.Same(c.Colour, now), (Action)(() => One(c.Colour)))).ToArray();
            ImGui.SetCursorPosX(left);
            colours.Row(new ColourSlab.Menu(paint.Parts[part], list, now, One), paint.Parts[part], list.FirstOrDefault(c => c.Item3).Name ?? Words.OwnColour, now, W,
                Words.PropPartTip(paint.Parts[part]), null);

            void One(Vector3 c) => Put(PropPaint.With(paint.Now, part, c));
        }

        void Put(string dyes) { if (Live && !Same(dyes, paint.Now)) slappy.PaintProp(p, dyes); }
        static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private void CaffeineLooks()
    {
        var why = !slappy.HasSetting("RpCaffeineLooks") ? Words.MissingSetting : Number("RpScreenCaffeine", 0) <= 0 ? Words.PropCaffeineWhy : null;
        PillRow(0, ("##propcaffeine", Words.PropCaffeineLooks, why ?? Words.PropCaffeineLooksTip, why == null, () => ImGui.OpenPopup("##propcaffeinemenu"), null));
        using var popup = ImRaii.Popup("##propcaffeinemenu");
        if (!popup) return;
        var looks = (int)Number("RpCaffeineLooks", 0);
        foreach (var (bit, name, tip) in slappy.CaffeineLooks)
        {
            var on = (looks & bit) != 0;
            if (Check(name + "##look" + bit, ref on) && Live) slappy.SetSetting("RpCaffeineLooks", looks ^ bit, main: true);
            Tip(tip);
        }
    }

    private void WithPairs()
    {
        Tick("RpShare", Words.PropShare, null, null);
        Tick("RpLetIn", Words.PropLetIn, Words.PropLetInTip, null);
        Tick("RpCatch", Words.PropCatch, Words.PropCatchTip, null);
        Over(Words.PropFed);
        var there = slappy.HasSetting("RpFed");
        var pick = Math.Clamp((int)Number("RpFed", 0), 0, Words.PropFedWays.Length - 1);
        ImGui.SetCursorPosX(left);
        using (ImRaii.Disabled(!there))
            if (Gui.Choice("##propfed", Words.PropFedWays, ref pick, W, there ? Words.PropFedTips : Enumerable.Repeat(Words.MissingSetting, 3).ToArray()) && Live)
                slappy.SetSetting("RpFed", pick, main: true);
    }
}
