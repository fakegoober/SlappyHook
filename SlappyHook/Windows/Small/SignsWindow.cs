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

/// <summary>slappy's hand signs (CharacterSigns.cs, 0.1.1660). the handles only show while slappy's own Signs window is open</summary>
public sealed class SignsWindow : SmallWindow
{
    // slappy's ids: 1 to 9 one hand, 10 to 12 both, 14 and up suggestive (13 is retired)
    private const int FirstTwoHands = 10, FirstSuggestive = 14;

    private readonly Action openSlappySigns;

    protected override Accent Accent => Theme.Current.Fun;

    public SignsWindow(ISlappy slappy, Action openSlappySigns) : base(slappy, Words.SignsTitle, "SlappyHookSigns", 300)
    {
        this.openSlappySigns = openSlappySigns;
    }

    public void Open()
    {
        EndDebug();
        IsOpen = true;
    }

    protected override IEnumerable<string> Labels => new[] { Words.SignsAnimate, Words.SignsFace, Words.SignsTongue, Words.SignsEdit, Words.SignsReset, Words.SignsLower, Words.SignsStop };

    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (Array.Empty<Ui.KeyBlock.KeyLine>(), "/slappy signs", Words.NoKeyMacro);

    protected override float WordsNeed() => new[]
    {
        PillsNeed(0, Words.SignsReset, Words.SignsLower), PillsNeed(0, Words.SignsEdit), PillsNeed(0, Words.SignsStop),
        Fit.Width(Words.SignsFace) + BarPad + H + Gap, Fit.Width(Words.SignsAnimate) + BarPad + H + Gap,
        slappy.SignNames.DefaultIfEmpty("").Max(Fit.Width) * 2 + 24 * S + Gap,
    }.Max();

    protected override void Body()
    {
        if (!slappy.HasSigns || slappy.Sign() is not { } s)
        {
            Note(Words.SignsMissing);
            return;
        }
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

        Over(Words.SignsOneHand);
        Grid(Enumerable.Range(1, FirstTwoHands - 1));
        Over(Words.SignsTwoHands);
        Grid(Enumerable.Range(FirstTwoHands, 3));
        if (AdultGuard.Allowed && slappy.SignSuggestiveAllowed)
        {
            Over(Words.SignsSuggestive);
            ToggleRow("##signface", Words.SignsFace, ref face, Words.SignsFaceTip);
            ToggleRow("##signtongue", Words.SignsTongue, ref tongue, null, face);
            Grid(Enumerable.Range(FirstSuggestive, Math.Max(0, names.Length - FirstSuggestive)));
        }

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
                Apply(s.Kind >= FirstSuggestive || IsPaired(s.Kind) ? s with { Kind = 0, Height = 0, Width = 0, Reach = 0, Tilt = 0 } : s with { Kind = 0 });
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
            var moved = kind != s.Kind && (IsPaired(kind) != IsPaired(s.Kind) || (kind >= FirstSuggestive) != (s.Kind >= FirstSuggestive));
            Apply(moved ? new SignPose(kind, sides, animate, 0, 0, 0, 0, face, tongue) : s with { Kind = kind, Sides = sides, Animate = animate, Face = face, Tongue = tongue });
        }

        void Apply(SignPose pose) { if (!Testing && !Debugging) slappy.SetSign(pose); }

        void Grid(IEnumerable<int> ids)
        {
            var list = ids.Where(i => i < names.Length && names[i].Length > 0).ToList();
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

    private static bool IsPaired(int kind) => kind is >= FirstTwoHands and < 13 or 14;
}
