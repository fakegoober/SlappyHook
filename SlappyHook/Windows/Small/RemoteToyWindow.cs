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
/// slappy's toy remote: buzz your target's toys from your phone, asked first like a dps. the toys you wear
/// yourself are in the dps settings, My toys
/// </summary>
public sealed class RemoteToyWindow : SmallWindow
{
    private bool burstHeld;

    public RemoteToyWindow(ISlappy slappy) : base(slappy, Words.RemoteTitle, "SlappyHookRemoteToy", 300) { }

    protected override Accent Accent => Theme.Current.Receive;

    protected override IEnumerable<string> Labels => new[] { Words.RemotePattern, Words.RemoteSpeed, Words.RemoteStrength }.Concat(DpsSections.RemoteToyNames);

    protected override (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (Array.Empty<KeyBlock.KeyLine>(), "/slappy remote", Words.RemoteNoKey);

    public void Open(bool keys)
    {
        EndDebug();
        if (keys) ShowPart(Words.KeysPart);
        IsOpen = true;
    }

    public override void OnClose()
    {
        base.OnClose();
        if (slappy.RemoteToyHere) slappy.RemoteToyBurst(false);
    }

    protected override float WordsNeed() => new[]
    {
        Fit.Width(Words.RemoteConnectCopy) + 32 * S, PillsNeed(H + Gap, Words.HoldToBuzz, Words.RemoteAllOff),
        Fit.Width(Words.RemotePhone) + H + Gap * 2, Fit.Width(Words.RemoteTogether) + H + Gap * 2,
    }.Max();

    protected override void Body()
    {
        // 18+ only, like the dps
        if (!MainWindow.AdultOn && !Debugging)
        {
            IsOpen = false;
            return;
        }
        if (!slappy.RemoteToyHere)
        {
            Note(Words.MissingFeature);
            return;
        }
        if (Fit.Measuring) MeasureTexts();
        var now = slappy.RemoteToy();
        Lane(now);
        Line();
        Knobs(now);
        var phone = slappy.GetSetting("RemoteToyPhone", true) is true;
        var has = slappy.HasSetting("RemoteToyPhone");
        if (ToggleRow("##phone", Words.RemotePhone, ref phone, has ? Words.RemotePhoneTip : Words.MissingSetting, has)) slappy.SetSetting("RemoteToyPhone", phone, main: true);
        Parts(new[] { KeysPart() });
    }

    /// <summary>connect, asking, or the buzz button</summary>
    private void Lane(RemoteToyNow? now)
    {
        if (now == null)
        {
            var target = slappy.RemoteToyTarget();
            string label, tip;
            if (target == null) (label, tip) = (Words.RemoteConnectOwn, Words.TargetFirst);
            else if (target.Self) (label, tip) = (Words.RemoteConnectOwn, Words.RemoteConnectOwnTip);
            else if (target.TestCopy) (label, tip) = (Words.RemoteConnectCopy, Words.RemoteConnectTip);
            else
            {
                label = Fit.Phrase(Words.RemoteConnectBefore, target.Who.First, "", W - 32 * S, out var cut);
                tip = (cut ? target.Who.FullName + "\n" : "") + Words.RemoteConnectTip;
            }
            ImGui.SetCursorPosX(left);
            if (Button("##connect", null, label, new Vector2(W, H), enabled: target != null, accent: Accent, lit: false) && target != null) slappy.RemoteToyStart();
            Tip(tip);
            return;
        }
        var row = new NowRow { Kind = NowKind.RemoteToy, Who = now.Self || now.TestCopy ? null : now.Who, Part = now.TestCopy ? "copy" : null, Asking = !now.Connected };
        var (before, after) = Words.Row(row);
        GroupHeading(before, row.Who?.First ?? "", after, Words.RowTip(row), H + Gap);
        ImGui.SameLine(left + W - H);
        if (Icon("##stop", FontAwesomeIcon.Times, Words.EndTip(row))) slappy.RemoteToyStop();
        if (!now.Connected)
        {
            PillRow(0, ("##stopasking", Words.StopAsking, Words.EndTip(row), true, slappy.RemoteToyStop, null));
        }
        else
        {
            // held: every toy at full. slappy lets go by itself once the button isn't drawn
            var each = (W - Gap) * 2 / 3;
            ImGui.SetCursorPosX(left);
            Button("##burst", null, Words.HoldToBuzz, new Vector2(each, H * 1.5f), lit: burstHeld, accent: Accent);
            var held = burstHeld = ImGui.IsItemActive();
            slappy.RemoteToyBurst(held);
            Tip(Words.HoldToBuzzTip);
            ImGui.SameLine(left + each + Gap);
            if (Button("##alloff", null, Words.RemoteAllOff, new Vector2(W - each - Gap, H * 1.5f)))
            {
                var k = slappy.RemoteToyKnobs();
                slappy.SetRemoteToyKnobs(k with { Master = 0, Levels = new float[k.Levels.Length] });
            }
            Tip(Words.RemoteAllOffTip);
        }
        ImGui.SetCursorPosX(left + BarPad);
        var toys = now.Toys.Count == 0 ? Words.RemoteNoToys : Words.RemoteToyList(now.Toys);
        ImGui.PushTextWrapPos(left + W - BarPad);
        TxtDim(toys);
        ImGui.PopTextWrapPos();
    }

    /// <summary>always there, greyed until connected</summary>
    private void Knobs(RemoteToyNow? now)
    {
        var on = now is { Connected: true };
        var why = on ? null : Words.RemoteConnectFirst;
        var k = slappy.RemoteToyKnobs();
        var changed = false;
        var pattern = Math.Clamp(k.Pattern, 0, Words.RemotePatterns.Length - 1);
        Label(Words.RemotePattern, why);
        using (ImRaii.Disabled(!on))
        {
            ImGui.SetNextItemWidth(ControlWidth);
            using var combo = Gui.Combo("##pattern", Words.RemotePatterns[pattern]);
            if (combo)
                for (var i = 0; i < Words.RemotePatterns.Length; i++)
                    if (ImGui.Selectable(Words.RemotePatterns[i], i == pattern) && i != pattern) { pattern = i; changed = true; }
        }
        Tip(why);
        var speed = k.Speed * 100f;
        Label(Words.RemoteSpeed, why);
        if (SliderAt("##speed", ref speed, 25, 300, "%.0f%%", ControlWidth, why, on, new ResetTo(100, "%.0f%%"))) changed = true;
        var linked = k.Linked;
        if (ToggleRow("##linked", Words.RemoteTogether, ref linked, why ?? Words.RemoteTogetherTip, on)) changed = true;
        var master = k.Master * 100f;
        Label(Words.RemoteStrength, why);
        if (SliderAt("##master", ref master, 0, 100, "%.0f%%", ControlWidth, why ?? (linked ? null : Words.TurnOnFirst(Words.RemoteTogether)), on && linked)) changed = true;
        var levels = (float[])k.Levels.Clone();
        foreach (var t in now?.Toys ?? Array.Empty<RemoteToyWorn>())
        {
            if (t.Kind >= levels.Length) continue;
            var level = levels[t.Kind] * 100f;
            Label(DpsSections.RemoteToyNames[t.Kind], why);
            if (SliderAt("##level" + t.Kind, ref level, 0, 100, "%.0f%%", ControlWidth, why ?? (linked ? Words.RemoteTogetherOff : null), on && !linked))
            {
                levels[t.Kind] = level / 100f;
                changed = true;
            }
        }
        if (changed && on) slappy.SetRemoteToyKnobs(new RemoteKnobs(pattern, speed / 100f, linked, master / 100f, levels));
    }

    private void MeasureTexts()
    {
        foreach (var t in new[] { Words.RemoteConnectOwn, Words.RemoteConnectCopy, Words.RemoteConnectBefore + "Alexandrine" }) Fit.Check(t, W - 32 * S);
        foreach (var t in new[] { Words.RemoteConnectTip, Words.RemoteConnectOwnTip, Words.HoldToBuzzTip, Words.RemoteAllOffTip, Words.RemoteTogetherTip,
                     Words.RemoteConnectFirst, Words.RemoteTogetherOff, Words.RemotePhoneTip, Words.RemoteNoKey })
            Fit.CheckWrapped(t, 320 * S, 2);
        Fit.CheckWrapped(Words.RemoteToyList(Enumerable.Range(0, 4).Select(i => new RemoteToyWorn(i, 1, false))), W - BarPad * 2, 2);
        Fit.Check(Words.RemoteNoToys, W - BarPad * 2);
        foreach (var p in Words.RemotePatterns) Fit.Check(p, ComboRoom(ControlWidth));
        foreach (var kind in new[] { "copy", null })
        {
            var (before, after) = Words.Row(new NowRow { Kind = NowKind.RemoteToy, Part = kind });
            Fit.Check(before + after, W - H - Gap);
        }
        Fit.Phrase("Buzzing ", "Alexandrine", "'s toys", W - H - Gap, out _);
    }
}
