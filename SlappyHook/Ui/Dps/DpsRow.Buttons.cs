using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

public sealed partial class DpsRow
{
    /// <summary>the round icon at the end, different per window</summary>
    public sealed record EndButton(FontAwesomeIcon Icon, string? Tip, bool Lit, Action Click, Action? After = null);

    /// <summary>a body that isn't read yet counts as having one</summary>
    private static bool PartIsPenis(bool receive, BodyRead targetBody, BodyRead selfBody) => (receive ? targetBody : selfBody).Penis != false;

    /// <summary>
    /// receive uses their part, give uses yours. returns the side the rest of the code works with: true is
    /// they act on you. so receiving their ass is your penis in them
    /// </summary>
    public static bool Act(DpsLetter l, bool receive, BodyRead targetBody, BodyRead selfBody) => l switch
    {
        DpsLetter.P => receive == PartIsPenis(receive, targetBody, selfBody),
        DpsLetter.A => !receive,
        _ => receive,
    };

    /// <summary>
    /// a lit button stops what lit it, also when that's someone else than your target. slappy's command
    /// would start one with the target instead
    /// </summary>
    private void Click(DpsLetter l, bool act, bool running, IReadOnlyList<NowRow> rows, Person? target)
    {
        var going = running ? Going(l, act, rows) : new List<NowRow>();
        if (going.Count == 0) { slappy.DpsStart(l, act); return; }
        var theirs = going.Where(r => target != null && r.Who?.Actor == target.Actor).ToList();
        foreach (var row in theirs.Count > 0 ? theirs : going) slappy.End(row);
    }

    /// <summary>
    /// one row while the buttons are at least as wide as want is tall, else even rows of squares. Block is
    /// the height of all of them
    /// </summary>
    public static (int[] Rows, float Each, float TileH, float Block) LetterLayout(float width, float want, float square = 0, bool names = false)
    {
        var gap = 6 * Gui.S;
        float Each(int n) => (width - (n - 1) * gap) / n;
        int[] Even(int n) => Layout.Spread(Enumerable.Range(0, Letters.Length).ToArray(), n).Select(r => r.Length).ToArray();
        float Block(int[] rows, float h) => rows.Length * h + (rows.Length - 1) * gap;
        // as many per row as the longest name allows
        if (names)
            for (var n = Letters.Length; n >= 1; n--)
            {
                var rows = Even(n);
                var each = Each(rows.Max());
                if (each >= NamesNeed - 0.5f || n == 1) return (rows, each, want, Block(rows, want));
            }
        if (Each(Letters.Length) >= want - 0.5f) return (new[] { Letters.Length }, Each(Letters.Length), want, want);
        if (square > 0)
        {
            var fit = Math.Clamp((int)((width + gap) / (square + gap)), 1, Letters.Length);
            var rows = Even(fit);
            return (rows, square, square, Block(rows, square));
        }
        for (var n = Letters.Length - 1; n >= 1; n--)
        {
            var rows = Even(n);
            var each = Each(rows.Max());
            if (each >= want - 0.5f || n == 1) return (rows, each, each, Block(rows, each));
        }
        return (new[] { Letters.Length }, Each(Letters.Length), want, want);
    }

    /// <summary>
    /// where a running dps can move to. current is what the dropdown shows, empty if there's nowhere else
    /// to go
    /// </summary>
    public List<MenuItem> Swaps(NowRow row, out string current)
    {
        var items = new List<MenuItem>();
        current = "";
        if (row.Dps is not { OnYourself: false } run || row.Who == null) return items;
        var receive = !run.Giving;
        var l = run.Letter;
        (DpsLetter Letter, bool Ass)[] spots = l switch
        {
            DpsLetter.P or DpsLetter.A => new[] { (DpsLetter.P, false), (DpsLetter.A, false) },
            DpsLetter.M or DpsLetter.L or DpsLetter.R when slappy.HasAssVariant => new[] { (l, false), (l, true) },
            _ => Array.Empty<(DpsLetter, bool)>(),
        };
        if (spots.Length == 0) return items;
        var target = slappy.PlayerTarget;
        var targetBody = target != null ? slappy.Body(target.Actor) : default;
        var selfBody = slappy.Self is { } self ? slappy.Body(self.Actor) : default;
        var acted = receive ? selfBody : targetBody;
        string Word((DpsLetter L, bool Ass) s) => s.L is DpsLetter.P or DpsLetter.A ? Words.LetterName(s.L)
            : s.Ass ? Words.LetterName(DpsLetter.A) : acted.Penis == true ? Words.Penis : acted.Penis == false ? Words.LetterName(DpsLetter.P) : Words.Front;
        var now = (l, run.Ass);
        current = Word(now);
        var targeted = target != null && target.Actor == row.Who.Actor;
        foreach (var s in spots.Where(s => s != now))
        {
            var (b, a) = s.Ass ? Words.DpsAssPhrase(s.Letter, receive) : Words.DpsPhrase(s.Letter, receive, acted);
            var why = !targeted ? Words.SwapNeedsTarget(row.Who.First)
                : Refusal(s.Letter, receive, s.Ass, row.Who.First, targetBody, selfBody, slappy.SelfLalafell);
            var spot = s;
            items.Add(new MenuItem(Words.NamePhrase(b, row.Who.First, a, MenuRoom, out _), why, () =>
            {
                // a mouth or hand moves in place, a penis has to come out first
                if (spot.Letter == l) slappy.DpsStart(spot.Letter, receive, spot.Ass);
                else
                {
                    slappy.End(row);
                    slappy.DpsStart(spot.Letter, receive, false);
                }
            }));
        }
        return items;
    }

    public static float OriginalLabelW => MathF.Max(Fit.Width(Words.Give), Fit.Width(Words.Receive)) + 12 * Gui.S;

    /// <summary>both rows together</summary>
    public static float OriginalBlock(float width, float want, bool names)
    {
        var l = LetterLayout(width - OriginalLabelW - H - Gap, want, 0, names);
        return l.Block * 2 + 6 * Gui.S;
    }

    public void Draw(float left, float width, bool off, IReadOnlyList<NowRow> rows, float letterH, EndButton end, float square = 0, bool original = false)
    {
        var target = slappy.PlayerTarget;
        var receive = config.DpsReceive;
        var targetBody = target != null ? slappy.Body(target.Actor) : default;
        var selfBody = slappy.Self is { } self ? slappy.Body(self.Actor) : default;
        // the action tutorial points at the main window's row only
        marking = end.Icon == FontAwesomeIcon.SlidersH;
        var top = ImGui.GetCursorPos();
        var gap = 6 * S;
        float below;
        if (original)
        {
            var labelW = OriginalLabelW;
            var room = width - labelW - H - Gap;
            var layout = LetterLayout(room, letterH, 0, !config.DpsIcons);
            for (var side = 0; side < 2; side++)
            {
                var y = top.Y + side * (layout.Block + gap);
                ImGui.SetCursorPos(new Vector2(left, y + (layout.Block - H) / 2));
                RowText(side == 0 ? Words.Give : Words.Receive);
                Tip(Words.WhoseTip(side == 1, target?.First));
                using (ImRaii.PushId(side))
                    LetterButtons(left + labelW, room, off, rows, layout, y, side == 1, target, targetBody, selfBody);
                if (side == 0)
                {
                    ImGui.SetCursorPos(new Vector2(left + width - H, y + (MathF.Min(layout.TileH, layout.Block) - H) / 2));
                    if (Icon("##end", end.Icon, end.Tip, !off, lit: end.Lit, accent: T.Dps) && !DebugMode.Held) end.Click();
                    if (end.Icon == FontAwesomeIcon.SlidersH) Tutorial.Mark("dpsopen", ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
                    end.After?.Invoke();
                }
            }
            below = top.Y + layout.Block * 2 + gap * 2;
        }
        else
        {
            var layout = LetterLayout(width, letterH, square, !config.DpsIcons);
            LetterButtons(left, width, off, rows, layout, top.Y, receive, target, targetBody, selfBody);
            below = top.Y + layout.Block + gap;
        }
        LetterMenu(rows, target, targetBody, selfBody);
        ImGui.SetCursorPos(new Vector2(left, below));
        ToolRow(left, width, off, rows, end, original, receive, target);
    }

    private void LetterButtons(float left, float width, bool off, IReadOnlyList<NowRow> rows, (int[] Rows, float Each, float TileH, float Block) layout, float topY,
        bool receive, Person? target, BodyRead targetBody, BodyRead selfBody)
    {
        var gap = 6 * S;
        var each = layout.Each;
        Fit.CheckWidth("DPS letter", LetterNeed, each);
        var (spotsMin, spotsMax) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        for (var i = 0; i < Letters.Length; i++)
        {
            var l = Letters[i];
            // shorter rows are centred
            var (row, inRow) = (0, i);
            while (inRow >= layout.Rows[row]) inRow -= layout.Rows[row++];
            var inset = (width - layout.Rows[row] * each - (layout.Rows[row] - 1) * gap) / 2;
            ImGui.SetCursorPos(new Vector2(left + inset + inRow * (each + gap), topY + row * (layout.TileH + gap)));
            var act = Act(l, receive, targetBody, selfBody);
            var penis = l == DpsLetter.P && PartIsPenis(receive, targetBody, selfBody);
            var running = slappy.DpsLit(l, act) || l == DpsLetter.T && slappy.GrabbingTits;
            var why = running ? null : WhyNot(l, act, target, targetBody, selfBody);
            if (Letter(l, new Vector2(each, layout.TileH), running, !off && NoTarget.Ready(why), receive ? T.Receive : T.Give, penis ? "eggplant" : l == DpsLetter.P ? "cat" : Picture(l, receive, selfBody)) && why == null && !DryRun)
                Click(l, act, running, rows, target);
            // also on greyed buttons, the menu says why. it's opened outside the row's id so both rows share one menu
            if (!off && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            {
                // the menu works on the row you opened it from
                if (config.DpsReceive != receive) { config.DpsReceive = receive; config.Save(); }
                menuLetter = l;
                openMenu = true;
            }
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                Tip((penis ? Words.Penis : Words.LetterName(l)) + "\n" + (why ?? LetterLine(l, act, running, target, targetBody, selfBody, rows, why, 9999)));
            spotsMin = Vector2.Min(spotsMin, ImGui.GetItemRectMin());
            spotsMax = Vector2.Max(spotsMax, ImGui.GetItemRectMax());
        }
        if (marking && Letters.Length > 0) Tutorial.Mark("dpsspots", spotsMin, spotsMax);
    }

    /// <summary>drawn in the main window, so the action tutorial can point at it</summary>
    private bool marking;

    /// <summary>the toy remote's icon, only in the main window. true: open at its keys</summary>
    public Action<bool>? Remote { get; set; }

    /// <summary>toys to hold, only in the main window</summary>
    public Action? Toybox { get; set; }

    /// <summary>the plappy plugin's window, only in the main window while plappy runs</summary>
    public Action? Plappy { get; set; }

    private void ToolRow(float left, float width, bool off, IReadOnlyList<NowRow> rows, EndButton end, bool original, bool receive, Person? target)
    {
        var remote = Remote != null && marking && slappy.RemoteToyHere;
        var toys = Toybox != null && marking && slappy.ToyboxHere;
        var plappy = Plappy != null && marking && PluginLinks.Opens(PluginLinks.Plappy);
        if (!original)
        {
            var pill = width - (5 + (remote ? 1 : 0) + (toys ? 1 : 0) + (plappy ? 1 : 0)) * (H + Gap);
            Fit.CheckWidth("Give | Receive", 2 * (MathF.Max(Fit.Width(Words.Give), Fit.Width(Words.Receive)) + Pad), pill);
            if (Pill(receive, !off, pill / 2))
            {
                config.DpsReceive = !receive;
                config.Save();
            }
            Tip(Words.WhoseTip(receive, target?.First));
            if (marking) Tutorial.Mark("dpsside", ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            ImGui.SameLine(0, Gap);
        }
        if (Heart(H, !off, slappy.HeartShown, slappyHeart: true) && !DryRun) slappy.ToggleHeart();
        Tip(slappy.HeartShown ? Words.HideHeart : Words.ShowHeart);
        ImGui.SameLine(0, Gap);
        ClimaxTogether(off, slappy.Target, H);
        ImGui.SameLine(0, Gap);
        var auto = slappy.GetSetting("AutoAlign", true) is true;
        if (Icon("##autoalign", auto ? Glyph.MagnetOn : Glyph.MagnetOff, Words.AutoAlign + (auto ? ": on\n" : ": off\n") + Words.AutoAlignTip, !off) && !DryRun && !DebugMode.Held)
            slappy.SetSetting("AutoAlign", !auto, true);
        ImGui.SameLine(0, Gap);
        var near = slappy.AnyDpsNear;
        if (Icon("##restart", FontAwesomeIcon.Sync, near ? Words.SyncAnimations + "\n" + Words.RestartAnimationsTip : Words.RestartNeedsDps, !off && near) && !DryRun)
            slappy.RestartAnimations();
        if (remote)
        {
            // the remote asks first and turns dps on, so it sits with the dps (RemoteToy.cs:160)
            ImGui.SameLine(0, Gap);
            var who = slappy.RemoteToyTarget() is { Self: false } t ? t.Who.First : null;
            if (Icon("##remote", FontAwesomeIcon.Gamepad, Words.RemoteIconTip(who) + "\n" + Words.RightClickKeys, !off, accent: T.Dps) && !DryRun) Remote!(false);
            if (!off && ImGui.IsItemClicked(ImGuiMouseButton.Right)) Remote!(true);
        }
        if (toys)
        {
            ImGui.SameLine(0, Gap);
            if (Icon("##toybox", FontAwesomeIcon.Shapes, Words.ToyboxIconTip + "\n" + Words.ToyboxExperimental, !off, accent: T.Dps) && !DryRun) Toybox!();
        }
        if (plappy)
        {
            ImGui.SameLine(0, Gap);
            var busy = slappy.AnimBusy;
            if (Icon("##plappy", FontAwesomeIcon.Film, Words.PlappyOpen + (busy ? "\n" + Words.PlappyAsked : ""), !off, lit: busy, accent: T.Dps) && !DryRun) Plappy!();
        }
        if (!original)
        {
            ImGui.SameLine(0, Gap);
            if (Icon("##end", end.Icon, end.Tip, !off, lit: end.Lit, accent: T.Dps) && !DebugMode.Held) end.Click();
                    if (end.Icon == FontAwesomeIcon.SlidersH) Tutorial.Mark("dpsopen", ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            end.After?.Invoke();
        }

        ImGui.SetCursorPosX(left);
        SpeedBar(width, off, rows.Any(r => r.Kind == NowKind.Dps));
    }

    private void SpeedBar(float width, bool off, bool inDps)
    {
        // in gpose slappy's speed is every posed dps's (DpsSpeed.cs:28), and those aren't rows of yours
        var posed = slappy.InGpose;
        if (posed) inDps = slappy.AnyDpsNear;
        var percent = MathF.Round(slappy.DpsSpeed * 100f);
        using (ImRaii.Disabled(off || !inDps || DryRun))
        {
            if (Bar("##speed", Words.Speed, ref percent, 0, 400, "%.0f %%", width)) slappy.SetDpsSpeed(percent / 100f);
            if (marking) Tutorial.Mark("dpsspeed", ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) slappy.SetDpsSpeed(1f);
            if (inDps && ImGui.IsItemHovered() && ImGui.GetIO().MouseWheel != 0)
                slappy.SetDpsSpeed(MathF.Round((slappy.DpsSpeed + ImGui.GetIO().MouseWheel * 0.05f) * 20f) / 20f);
        }
        Tip(posed ? (inDps ? Words.SpeedGposeTip + "\n" + Words.SpeedTip : Words.SpeedNeedsPose) : inDps ? Words.SpeedTip : Words.SpeedNeedsDps);
    }
}
