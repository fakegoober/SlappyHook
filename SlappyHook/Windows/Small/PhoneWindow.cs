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

/// <summary>slappy's phone: its camera, stick, light and framing. slappy's own phone bar stays on screen too</summary>
public sealed class PhoneWindow : SmallWindow
{
    private const int Selfie = 0, Me = 2;
    private const float PresetAngle = 55;   // PhoneFraming.cs: low and high

    protected override Accent Accent => Theme.Current.Fun;

    public PhoneWindow(ISlappy slappy) : base(slappy, Words.PhoneTitle, "SlappyHookActionPhone", 300) { }

    /// <summary>for the self test: the phone out and both groups open, nothing is written</summary>
    public bool TestOut { get; set; }

    public override bool Testing => TestOut;

    private bool Live => !Testing && !Debugging;

    private readonly HashSet<string> opened = new();
    private readonly ColourSlab colours = new("phone");

    /// <summary>something of ours is there</summary>
    public Func<Vector2, Vector2, bool>? Covered { get; set; }

    protected override IEnumerable<string> Labels => new[] { Words.CommandWord };

    protected override (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (new KeyBlock.KeyLine[] { new(18, Words.SelfieAim) }, "/slappy phone", null);

    private static readonly string[] Ticks =
    {
        Words.PhoneStick, Words.PhoneShotText, Words.PhonePeople, Words.PhoneGrid, Words.PhoneRightHand, Words.PhoneLight, Words.PhoneKeepDistance, Words.PhoneLook, Words.PhoneEyes,
    };

    protected override float WordsNeed() => new[]
    {
        ChoiceNeed(Words.PhoneCams), Ticks.Max(Fit.Width) + BarPad + H + Gap, Fit.Width(Words.PhoneLightAndCase) + H * 2 + Gap * 2,
        BarNeed(Words.PhoneStickLength, "%.0f cm", 20, 120), BarNeed(Words.PhoneZoom, "%.1fx", 0.5f, 10), BarNeed(Words.PhoneShake, "%.0f %%", 0, 200), BarNeed(Words.PhoneLightBrightness, "%.0f %%", 0, 150),
        BarNeed(Words.PhoneLightReach, "%.1f m", 0.3f, 5), BarNeed(Words.PhoneLightOut, "%.0f cm", 0, 50), BarNeed(Words.PhoneArm, "%.0f %%", 0, 100),
        BarNeed(Words.PhoneAngleSide, "%+.0f°", -89, 89), BarNeed(Words.PhoneAngleUp, "%+.0f°", -89, 89), BarNeed(Words.PhoneNeck, "%.0f %%", 0, 100),
        BarNeed(Words.PhoneShiftSide, "%+.0f cm", -28, 28), BarNeed(Words.PhoneShiftUp, "%+.0f cm", -45, 30),
        ColourSlab.RowNeed(Words.PhoneLightColour, Words.LongestColour), ColourSlab.RowNeed(Words.PhoneCaseColour, Words.LongestColour),
        PillsNeed(0, Words.PhoneLow, Words.PhoneLevel, Words.PhoneHigh), PillsNeed(0, Words.PhoneReset),
    }.Max();

    protected override void Body()
    {
        if (Fit.Measuring) MeasureTips();
        var up = !Live || slappy.IsLit(SlappyAction.Phone);
        var stop = !up && slappy.InGpose ? Words.PhoneNotInGpose : null;
        PillRow(0, ("##phonedo", up ? Words.PhonePutAway : Words.PhoneTakeOut,
            stop ?? (up ? Words.PhonePutAwayTip : Words.ActionTip(SlappyAction.Phone, null, false)), stop == null,
            () => { if (Live) slappy.Run(SlappyAction.Phone); }, null));

        var cam = Live ? slappy.PhoneCam : Selfie;
        var pick = up ? cam : -1;   // none lit while it's away
        var camWhy = cam < 0 ? Words.MissingFeature : up ? null : Words.PhoneFirst;
        ImGui.SetCursorPosX(left);
        using (ImRaii.Disabled(camWhy != null))
            if (Gui.Choice("##phonecam", Words.PhoneCams, ref pick, W, camWhy == null ? Words.PhoneCamTips : new[] { camWhy, camWhy, camWhy }) && Live) slappy.SetPhoneCam(pick);
        // slappy greys these in Me, where the camera is yours
        var notInMe = up && cam == Me ? Words.PhoneNotInMe : null;

        var stick = IsOn("PhoneStick");
        var hasStick = slappy.HasSetting("PhoneStick");
        if (ToggleRow("##phonestick", Words.PhoneStick, ref stick, hasStick ? Words.PhoneStickTip : Words.MissingSetting, hasStick) && Live) slappy.SetPhoneStick(stick);
        var (least, most) = slappy.PhoneStickRange;
        var length = Math.Clamp(Number("PhoneStickLength", 0.55f), least, most) * 100;
        if (BarRow("##phonesticklength", Words.PhoneStickLength, ref length, least * 100, most * 100, "%.0f cm",
                !hasStick ? Words.MissingSetting : stick ? Words.PhoneStickLengthTip : Words.TurnOnFirst(Words.PhoneStick), hasStick && stick,
                DefaultOf("PhoneStickLength", 100, "%.0f cm")) && Live) slappy.SetPhoneStickLength(length / 100);
        if (EditDone && Live) slappy.SavePhoneStick();
        ShapeRow(notInMe);
        Tick("PhoneGrid", Words.PhoneGrid, Words.PhoneGridTip, notInMe);
        Tick("PhoneRightHand", Words.PhoneRightHand, Words.PhoneRightHandTip);

        var seen = up ? notInMe : Words.PhoneFirst;   // why the view can't be changed now
        var zoomNow = slappy.PhoneZoom;
        var (zoomLeast, zoomMost) = slappy.PhoneZoomRange;
        var zoom = Live && seen == null ? zoomNow ?? 1 : 1;
        var zoomWhy = zoomNow == null ? Words.MissingFeature : seen;
        if (BarRow("##phonezoom", Words.PhoneZoom, ref zoom, zoomLeast, zoomMost, "%.1fx", zoomWhy, zoomWhy == null, new ResetTo(1, "%.1fx"), log: true) && Live)
            slappy.SetPhoneZoom(zoom);

        SettingBar("PhoneShake", Words.PhoneShake, 0, 200, 100, "%.0f %%", Words.PhoneShakeTip, null);

        var text = Live ? slappy.PhoneText : false;
        var textOn = text is true;
        var textWhy = text == null ? Words.MissingFeature : up ? null : Words.PhoneFirst;
        if (ToggleRow("##phonetextrow", Words.PhoneShotText, ref textOn, textWhy ?? Words.PhoneShotTextTip, textWhy == null) && Live) slappy.SetPhoneText(textOn);
        var crowd = Live ? slappy.PhoneCrowd : false;
        var crowdOn = up && crowd is true;
        var crowdWhy = crowd == null ? Words.MissingFeature : up ? null : Words.PhoneFirst;
        if (ToggleRow("##phonecrowdrow", Words.PhonePeople, ref crowdOn, crowdWhy ?? Words.PhonePeopleTip, crowdWhy == null) && Live) slappy.SetPhoneCrowd(crowdOn);
        var shotWhy = !slappy.CanTakePhonePhoto ? Words.MissingFeature : up ? null : Words.PhoneFirst;
        PillRow(0, ("##phonecapture", Words.PhoneCapture, shotWhy ?? Words.PhoneCaptureTip, shotWhy == null, () => { if (Live) slappy.TakePhonePhoto(); }, null));

        if (Fold(Words.PhoneLightAndCase)) LightAndCase();
        if (Fold(Words.PhoneFraming)) Framing(seen, cam);
        Parts(new[] { KeysPart() });
    }

    private void ShapeRow(string? why)
    {
        why = slappy.HasSetting("PhoneShape") ? why : Words.MissingSetting;
        var now = slappy.GetSetting("PhoneShape", true) as string ?? Words.PhoneShapes[1];
        Over(Words.PhoneShape);
        ImGui.SetCursorPosX(left);
        ImGui.SetNextItemWidth(W);
        using (ImRaii.Disabled(why != null))
        using (var combo = Gui.Combo("##phoneshape", now))
            if (combo)
                foreach (var shape in Words.PhoneShapes)
                    if (ImGui.Selectable(shape, shape == now) && Live) slappy.SetSetting("PhoneShape", shape, main: true);
        Tip(why ?? Words.PhoneShapeTip);
    }

    private void LightAndCase()
    {
        var broken = Live && slappy.PhoneLightFailed ? Words.PhoneLightBroken : null;
        Tick("PhoneLight", Words.PhoneLight, Words.PhoneLightTip, broken);
        var off = broken ?? (!Live || IsOn("PhoneLight") ? null : Words.TurnOnFirst(Words.PhoneLight));
        SettingBar("PhoneLightBrightness", Words.PhoneLightBrightness, 0, 150, 100, "%.0f %%", null, off);
        SettingBar("PhoneLightRange", Words.PhoneLightReach, 0.3f, 5, 1, "%.1f m", Words.PhoneLightReachTip, off);
        SettingBar("PhoneLightOut", Words.PhoneLightOut, 0, 50, 100, "%.0f cm", Words.PhoneLightOutTip, off);
        ColourRow("PhoneLightColour", Words.PhoneLightColour, Words.PhoneLightColourTip, off);
        ColourRow("PhoneCaseColor", Words.PhoneCaseColour, Words.PhoneCaseColourTip, null);
    }

    /// <summary>slappy's frame popup. its view angle is the zoom again, so that one isn't here</summary>
    private void Framing(string? seen, int cam)
    {
        var selfie = cam == Selfie;
        var angle = Live ? seen == null ? slappy.PhoneAngle() : null : new PhoneAngle(0, 0, 89, 42, 82, 84);
        var why = seen ?? (angle == null ? Words.MissingFeature : null);
        var a = angle ?? new PhoneAngle(0, 0, 89, 42, 82, 84);
        PillRow(0,
            ("##phonelow", selfie || seen != null ? Words.PhoneLow : Words.PhoneLookDown, why ?? (selfie ? Words.PhoneLowTip : null), why == null, () => Turn(0, -MathF.Min(a.Down, PresetAngle)), null),
            ("##phonelevel", Words.PhoneLevel, why ?? (selfie ? Words.PhoneLevelTip : null), why == null, () => Turn(0, 0), null),
            ("##phonehigh", selfie || seen != null ? Words.PhoneHigh : Words.PhoneLookUp, why ?? (selfie ? Words.PhoneHighTip : null), why == null, () => Turn(0, MathF.Min(a.Up, PresetAngle)), null));

        // slappy counts up to your left, ours reads left to right (decision 213)
        var sideWhy = why ?? (selfie ? null : Words.PhoneSelfieOnly);
        var side = sideWhy == null ? Whole(-a.Yaw) : 0;
        var (from, to) = selfie ? (-a.Left, a.Right) : (-89f, 89f);
        if (BarRow("##phoneside", Words.PhoneAngleSide, ref side, from, to, "%+.0f°", sideWhy ?? Words.PhoneAngleSideTip, sideWhy == null, new ResetTo(0, "%+.0f°")))
            Turn(-side, a.Pitch);
        var pitch = why == null ? Whole(a.Pitch) : 0;
        if (BarRow("##phonepitch", Words.PhoneAngleUp, ref pitch, -a.Down, a.Up, "%+.0f°", why ?? Words.PhoneAngleUpTip, why == null, new ResetTo(0, "%+.0f°")))
            Turn(a.Yaw, pitch);

        var armNow = slappy.PhoneArm;
        var armWhy = seen ?? (!selfie ? Words.PhoneSelfieOnly : armNow == null ? Words.MissingFeature : Live && IsOn("PhoneStick") ? Words.PhoneArmOnStick : null);
        var arm = (armNow ?? 1) * 100;
        if (BarRow("##phonearm", Words.PhoneArm, ref arm, 0, 100, "%.0f %%", armWhy ?? Words.PhoneArmTip, armWhy == null) && Live) slappy.SetPhoneArm(arm / 100);

        var shiftNow = slappy.PhoneShift;
        var shiftWhy = shiftNow == null ? Words.MissingFeature : seen;
        var shift = (shiftNow ?? Vector2.Zero) * 100;
        if (BarRow("##phoneshiftx", Words.PhoneShiftSide, ref shift.X, -28, 28, "%+.0f cm", shiftWhy ?? Words.PhoneShiftTip, shiftWhy == null, new ResetTo(0, "%+.0f cm")) && Live)
            slappy.SetPhoneShift(shift / 100);
        if (BarRow("##phoneshifty", Words.PhoneShiftUp, ref shift.Y, -45, 30, "%+.0f cm", shiftWhy ?? Words.PhoneShiftTip, shiftWhy == null, new ResetTo(0, "%+.0f cm")) && Live)
            slappy.SetPhoneShift(shift / 100);

        var keepNow = slappy.PhoneKeepsDistance;
        var keepWhy = keepNow == null ? Words.MissingFeature : seen ?? (selfie ? null : Words.PhoneSelfieOnly);
        var keep = keepNow is true;
        if (ToggleRow("##phonekeep", Words.PhoneKeepDistance, ref keep, keepWhy ?? Words.PhoneKeepDistanceTip, keepWhy == null) && Live) slappy.SetPhoneKeepsDistance(keep);

        // how your head and eyes go along is a setting, so it works with the phone away too
        Tick("PhoneSelfie.Look", Words.PhoneLook, Words.PhoneLookTip);
        var away = !Live || IsOn("PhoneSelfie.Look") ? null : Words.TurnOnFirst(Words.PhoneLook);
        Tick("PhoneSelfie.Eyes", Words.PhoneEyes, Words.PhoneEyesTip, away);
        SettingBar("PhoneSelfie.NeckShare", Words.PhoneNeck, 0, 100, 100, "%.0f %%", Words.PhoneNeckTip, away);

        var resetWhy = !slappy.CanResetPhoneFraming ? Words.MissingFeature : seen == Words.PhoneFirst ? seen : null;
        PillRow(0, ("##phonereset", Words.PhoneReset, resetWhy ?? Words.PhoneResetTip, resetWhy == null, () => { if (Live) slappy.ResetPhoneFraming(); }, null));

        // so it never says -0
        static float Whole(float v) => MathF.Abs(v) < 0.5f ? 0 : v;
        void Turn(float yaw, float up) { if (Live) slappy.SetPhoneAngle(yaw, up); }
    }

    private bool IsOn(string field) => slappy.GetSetting(field, true) is true;

    private float Number(string field, float fallback) => slappy.GetSetting(field, true) is { } v ? Convert.ToSingle(v) : fallback;

    private void Tick(string field, string label, string tip, string? why = null)
    {
        why = slappy.HasSetting(field) ? why : Words.MissingSetting;
        var on = IsOn(field);
        if (!ToggleRow("##" + field, label, ref on, why ?? tip, why == null) || !Live) return;
        if (field == "PhoneRightHand") slappy.SetPhoneRightHand(on);
        else slappy.SetSetting(field, on, main: true);
    }

    private void SettingBar(string field, string label, float min, float max, float scale, string format, string? tip, string? why)
    {
        why = slappy.HasSetting(field) ? why : Words.MissingSetting;
        var v = Math.Clamp(Number(field, min / scale) * scale, min, max);
        if (BarRow("##" + field, label, ref v, min, max, format, why ?? tip, why == null, DefaultOf(field, scale, format)) && Live)
            slappy.SetSetting(field, v / scale, main: true);
    }

    /// <summary>slappy's own colour, or any other</summary>
    private void ColourRow(string field, string label, string tip, string? why)
    {
        why = slappy.HasSetting(field) ? why : Words.MissingSetting;
        var usual = slappy.DefaultSetting(field) as Vector3?;
        var now = slappy.GetSetting(field, true) as Vector3? ?? usual;
        var plain = LeashLookPanel.Same(now, usual);
        ImGui.SetCursorPosX(left);
        colours.Row(new ColourSlab.Menu(label, new (string, Vector3?, bool, Action)[] { (Words.Default, usual, plain, () => { if (usual is { } u) Put(u); }) }, now, Put),
            label, plain ? Words.Default : Words.OwnColour, now, W, tip, why, held: Testing && field == "PhoneCaseColor");

        void Put(Vector3 c) { if (Live && !LeashLookPanel.Same(c, now)) slappy.SetSetting(field, c, main: true); }
    }

    /// <summary>a group folded away, as the signs have it</summary>
    private bool Fold(string title)
    {
        var open = opened.Contains(title) || Testing;
        ImGui.SetCursorPosX(left);
        if (Button("##fold" + title, open ? FontAwesomeIcon.CaretDown : FontAwesomeIcon.CaretRight, title, new Vector2(W, H)) && !opened.Remove(title)) opened.Add(title);
        return open;
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (DrawnFrame == ImGui.GetFrameCount()) colours.Draw(LastPos, LastSize, Self, Focused, Covered);
    }

    private static void MeasureTips()
    {
        foreach (var t in Words.PhoneCamTips.Concat(new[]
                 {
                     Words.PhoneNotInGpose, Words.PhoneStickTip, Words.PhoneStickLengthTip, Words.PhoneShapeTip, Words.PhoneShakeTip, Words.PhoneShotTextTip, Words.PhonePeopleTip, Words.PhoneCaptureTip, Words.PhoneGridTip, Words.PhoneLightTip, Words.PhoneLightBroken,
                     Words.PhoneLightReachTip, Words.PhoneLightOutTip, Words.PhoneCaseColourTip, Words.PhoneAngleUpTip, Words.PhoneArmTip, Words.PhoneArmOnStick,
                     Words.PhoneKeepDistanceTip, Words.PhoneResetTip,
                 })) Fit.CheckWrapped(t, 320 * S, 3);
    }
}
