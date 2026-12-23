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

/// <summary>slappy's hand signs (CharacterSigns.cs, 0.1.1660). the handles only show while slappy's own Signs window is open</summary>
public sealed partial class SignsWindow : SmallWindow
{
    // slappy's ids: 1 to 9 one hand, 10 to 12 both, 14 to 17 suggestive (13 is retired), then everyday, expressive and poses
    private const int Point = 20;
    private const int FirstTwoHands = 10, FirstSuggestive = 14, LastSuggestive = 17, FirstEveryday = 18, FirstExpressive = 24, FirstPose = 33;

    private readonly HashSet<int> opened = new();

    private readonly Action openSlappySigns;

    protected override Accent Accent => Theme.Current.Fun;

    public SignsWindow(ISlappy slappy, Action openSlappySigns) : base(slappy, Words.SignsTitle, "SlappyHookSigns", 300)
    {
        this.openSlappySigns = openSlappySigns;
    }

    /// <summary>for the self test: pointing, with a spot being picked, nothing is written</summary>
    public bool TestPoint { get; set; }

    public override bool Testing => TestPoint || TestDuo != null;

    private bool Live => !Testing && !Debugging;

    public override void OnClose()
    {
        if (Live && slappy.PointPicking) slappy.SetPointPicking(false);
        base.OnClose();
    }

    public void Open()
    {
        EndDebug();
        IsOpen = true;
    }

    protected override IEnumerable<string> Labels => new[] { Words.SignsKeep, Words.SignsEveryday, Words.SignsExpressive, Words.SignsPoses, Words.SignsAnimate, Words.SignsFace, Words.SignsTongue, Words.PointAim, Words.SignsEdit, Words.SignsReset, Words.SignsLower, Words.SignsStop, Words.SignPages[PairsPage], Words.DuoWho, Words.DuoThrowHead, Words.DuoStatusHead, Words.DuoInvites };

    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (Array.Empty<Ui.KeyBlock.KeyLine>(), "/slappy signs", Words.NoKeyMacro);

    protected override float WordsNeed() => new[]
    {
        PillsNeed(0, Words.SignsReset, Words.SignsLower), PillsNeed(0, Words.SignsEdit), PillsNeed(0, Words.SignsStop),
        ChoiceNeed(Words.PointAims), PillsNeed(0, Words.PointPickAgain), PillsNeed(0, Words.PointPickCancel),
        Fit.Width(Words.SignsFace) + BarPad + H + Gap, Fit.Width(Words.SignsAnimate) + BarPad + H + Gap, Fit.Width(Words.SignsKeep) + BarPad + H + Gap,
        Fit.Width(Words.SignsExpressive) + H * 2 + Gap * 2,
        slappy.SignNames.DefaultIfEmpty("").Max(Fit.Width) * 2 + 24 * S + Gap, PairsNeed(),
    }.Max();

    protected override void Body()
    {
        if (!slappy.HasSigns || slappy.Sign() is not { } s)
        {
            Note(Words.SignsMissing);
            return;
        }
        var at = TestDuo != null ? PairsPage : TestPoint ? 0 : page;
        ImGui.SetCursorPosX(left);
        if (Gui.Choice("##signpage", Words.SignPages, ref at, W, Words.SignPageTips) && !Testing) page = at;
        if (at == PairsPage)
        {
            if (Live && slappy.PointPicking) slappy.SetPointPicking(false);
            Pairs();
            return;
        }
        if (TestPoint) s = s with { Kind = Point };
        var names = slappy.SignNames;
        var kind = s.Kind;
        var sides = s.Sides;
        var animate = s.Animate;
        var face = s.Face;
        var tongue = s.Tongue;
        var paired = IsPaired(kind);   // slappy's PairedSign: heart, diamond, prayer, in and out
        Note(slappy.IsLit(SlappyAction.Phone) ? Words.SignsPhoneUp : Words.SignsAbout);

        // hands. a two-handed sign always uses both
        var pick = paired ? 2 : Math.Clamp(sides, 1, 3) - 1;
        ImGui.SetCursorPosX(left);
        using (ImRaii.Disabled(paired))
            if (Gui.Choice("##signhands", Words.SignHands, ref pick, W)) sides = pick + 1;
        ToggleRow("##signanimate", Words.SignsAnimate, ref animate, Words.SignsAnimateTip);
        if (slappy.HasSetting("PreserveSign"))
        {
            var keep = slappy.GetSetting("PreserveSign", true) is true;
            if (ToggleRow("##signkeep", Words.SignsKeep, ref keep, Words.SignsKeepTip)) slappy.SetSetting("PreserveSign", keep, main: true);
        }

        Over(Words.SignsOneHand);
        Grid(Enumerable.Range(1, FirstTwoHands - 1));
        Over(Words.SignsTwoHands);
        Grid(Enumerable.Range(FirstTwoHands, 3));
        if (AdultGuard.Allowed && slappy.SignSuggestiveAllowed)
        {
            Over(Words.SignsSuggestive);
            ToggleRow("##signface", Words.SignsFace, ref face, Words.SignsFaceTip);
            ToggleRow("##signtongue", Words.SignsTongue, ref tongue, null, face);
            Grid(Enumerable.Range(FirstSuggestive, LastSuggestive - FirstSuggestive + 1));
        }
        Fold(Words.SignsEveryday, FirstEveryday, FirstExpressive - FirstEveryday);
        Fold(Words.SignsExpressive, FirstExpressive, FirstPose - FirstExpressive);
        Fold(Words.SignsPoses, FirstPose, Math.Max(0, names.Length - FirstPose));

        if (kind == Point) Aim();
        else if (Live && slappy.PointPicking) slappy.SetPointPicking(false);

        Over(Words.SignsPosition);
        var edited = kind != 0 && slappy.HasSignEdit(kind);
        Note(kind == 0 ? Words.SignsAsItComes : edited ? Words.SignsEdited : Words.SignsAsItComes);
        PillRow(0,
            ("##signedit", Words.SignsEdit, kind == 0 ? null : Words.SignsEditTip, kind != 0, openSlappySigns, null));
        var handled = false;
        PillRow(0,
            ("##signreset", Words.SignsReset, Words.SignsResetTip, kind != 0, () =>
            {
                handled = true;
                slappy.ResetSignEdit(s.Kind);
                Apply(s with { Height = 0, Width = 0, Reach = 0, Tilt = 0 });
            }, null),
            ("##signlower", Words.SignsLower, Words.SignsLowerTip, kind != 0, () =>
            {
                handled = true;
                Apply(IsSuggestive(s.Kind) || IsPaired(s.Kind) ? s with { Kind = 0, Height = 0, Width = 0, Reach = 0, Tilt = 0 } : s with { Kind = 0 });
            }, null));
        PillRow(0,
            ("##signstop", Words.SignsStop, Words.SignsStopTip, kind != 0, () =>
            {
                handled = true;
                if (!Testing && !Debugging) slappy.LowerSign();
            }, null));
        Parts(new[] { KeysPart() });

        if (!handled && (kind != s.Kind || sides != s.Sides || animate != s.Animate || face != s.Face || tongue != s.Tongue))
        {
            // another kind of sign starts from its own place, as slappy's window does
            var moved = kind != s.Kind && (IsPaired(kind) != IsPaired(s.Kind) || IsSuggestive(kind) != IsSuggestive(s.Kind));
            Apply(moved ? new SignPose(kind, sides, animate, 0, 0, 0, 0, face, tongue) : s with { Kind = kind, Sides = sides, Animate = animate, Face = face, Tongue = tongue });
        }

        void Apply(SignPose pose) { if (!Testing && !Debugging) slappy.SetSign(pose); }

        // a group folded away, open while the sign you have on is in it
        void Fold(string title, int first, int count)
        {
            var ids = Enumerable.Range(first, count).Where(i => i < names.Length && names[i].Length > 0 && slappy.SignShown(i)).ToList();
            if (ids.Count == 0) return;
            var has = ids.Contains(kind);
            var open = opened.Contains(first) || has;
            ImGui.SetCursorPosX(left);
            if (Button("##signfold" + first, open ? FontAwesomeIcon.CaretDown : FontAwesomeIcon.CaretRight, title, new Vector2(W, H), lit: has))
                if (!has && !opened.Remove(first)) opened.Add(first);
            if (open) Grid(ids);
        }

        void Grid(IEnumerable<int> ids)
        {
            var list = ids.Where(i => i < names.Length && names[i].Length > 0 && slappy.SignShown(i)).ToList();
            var each = (W - Gap) / 2;
            for (var n = 0; n < list.Count; n++)
            {
                var i = list[n];
                ImGui.SetCursorPosX(left + (n % 2) * (each + Gap));
                if (n % 2 == 1) ImGui.SameLine(left + each + Gap);
                if (Button("##sign" + i, null, names[i], new Vector2(each, H), lit: kind == i)) kind = kind == i ? 0 : i;
                Tip(Words.SignTip(i) is { Length: > 0 } tip ? tip : null);
            }
        }
    }

    /// <summary>where the Point sign points. as in slappy it isn't saved, and a spot counts once you click it</summary>
    private void Aim()
    {
        Over(Words.PointAim);
        var has = slappy.HasPointAim;
        var picking = !Live || slappy.PointPicking;
        var aim = picking ? 2 : slappy.PointMode;
        ImGui.SetCursorPosX(left);
        using (ImRaii.Disabled(!has))
            if (Gui.Choice("##pointaim", Words.PointAims, ref aim, W, has ? Words.PointAimTips : Enumerable.Repeat(Words.MissingFeature, 3).ToArray()) && Live)
            {
                if (aim == 2) slappy.SetPointPicking(true);
                else slappy.SetPointMode(aim);
            }
        if (!has) return;
        if (aim == 2)
            PillRow(0, ("##pointpick", picking ? Words.PointPickCancel : Words.PointPickAgain, null, true, () => { if (Live) slappy.SetPointPicking(!picking); }, null));
        if (picking) Note(Words.PointPickHow);
        else if (aim == 2) Note(Words.PointAtSpot);
        else if (aim == 1 && !slappy.PointAimed) Note(Words.PointNoTarget);
        if (!picking || !Live) return;
        // slappy only looks for the click while its own window is open
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Right)) slappy.SetPointPicking(false);
        else if (!ImGui.GetIO().WantCaptureMouse && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && Plugin.GameGui.ScreenToWorld(ImGui.GetMousePos(), out var at, 100))
            slappy.PointAt(at);
    }

    // slappy's PairedSign: heart, diamond, prayer, in and out, crossed arms, cat paws, bunny ears, finger frame, shrug
    private static bool IsPaired(int kind) => kind is >= FirstTwoHands and < 13 or 14 or 33 or 34 or 35 or 37 or 38;

    private static bool IsSuggestive(int kind) => kind is >= FirstSuggestive and <= LastSuggestive;
}
