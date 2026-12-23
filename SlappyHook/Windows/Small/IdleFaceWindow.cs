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

/// <summary>slappy's idle face: a face style worn outside a DPS (IdleFace.cs, 0.1.1660)</summary>
public sealed class IdleFaceWindow : SmallWindow
{
    protected override Accent Accent => Theme.Current.Fun;

    public IdleFaceWindow(ISlappy slappy) : base(slappy, Words.FaceTitle, "SlappyHookFace", 300) { }

    /// <summary>for the self test: two faces mixed and some saved ones, nothing is written</summary>
    public bool TestMix { get; set; }

    public override bool Testing => TestMix;

    private static readonly SavedFace[] SampleSaved =
    {
        new("Holding Back Laughter + Wink (Right)", "Holding Back Laughter", "Wink (Right)", true, true, true, true),
        new("Sleepy", "Eepy", null, false, false, false, false),
    };

    public void Open()
    {
        EndDebug();
        IsOpen = true;
    }

    protected override IEnumerable<string> Labels => new[] { Words.FaceMix, Words.FaceKeep, Words.FaceStrength, Words.FaceMouthStrength, Words.FaceCheekStrength, Words.FaceTongueLift, Words.FaceTongueSide, Words.FaceLinked, Words.FaceInEmotes, Words.FaceTongueOut, Words.FaceDrool, Words.FaceStop };

    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (Array.Empty<Ui.KeyBlock.KeyLine>(), "/slappy face", Words.NoKeyMacro);

    protected override float WordsNeed() => new[]
    {
        BarNeed(Words.FaceStrength, "%.0f %%", 5, 500), BarNeed(Words.FaceMouthStrength, "%.0f %%", 5, 500), BarNeed(Words.FaceCheekStrength, "%.0f %%", 5, 500),
        BarNeed(Words.FaceTongueLift, "%+.0f°", -30, 30), BarNeed(Words.FaceTongueSide, "%+.0f°", -30, 30),
        (Mixed ? Fit.Width(Words.FaceMouthPick("")) : 0) + Styles.ComboNeed(slappy.IdleFaces().Select(f => f.Name)), Styles.ComboNeed(new[] { Words.SavedFaces }) + Gap + H,
        Fit.Width(Words.FaceMix) + BarPad + H + Gap, Fit.Width(Words.FaceLinked) + BarPad + H + Gap, Fit.Width(Words.FaceKeep) + BarPad + H + Gap, Fit.Width(Words.FaceInEmotes) + BarPad + H + Gap,
        Fit.Width(Words.FaceTongueOut) + BarPad + H + Gap, Fit.Width(Words.FaceDrool) + BarPad + H + Gap,
        PillsNeed(0, Words.DroolSet(false), Words.DroolSet(true), Words.FaceClickIt), PillsNeed(0, Words.FaceStop),
    }.Max();

    private float GetF(string field, float fallback) => slappy.GetSetting(field, true) is { } v ? Convert.ToSingle(v) : fallback;
    private void SetS(string field, object value)
    {
        if (Live) slappy.SetSetting(field, value, main: true);
    }

    private bool Live => !Testing && !Debugging;

    private bool Mixed => Testing || slappy.GetSetting("IdleFaceCombine", true) is true;

    protected override void Body()
    {
        var looks = slappy.IdleFaces();
        if (looks.Count == 0)
        {
            Note(Words.FaceMissing);
            return;
        }
        var lala = slappy.SelfLalafell;
        var canMix = Testing || slappy.HasSetting("IdleFaceCombine");
        var mixed = Mixed;
        var eyes = Testing ? looks.MaxBy(l => Fit.Width(l.Name)) : Worn("IdleFace");
        var lips = Testing ? eyes : mixed ? Worn("IdleFaceMouth") : null;
        FaceCombo("##idleface", eyes, mixed ? Words.FaceEyesPick : null, mixed ? Words.FaceEyesTip : Words.FaceStyleTip, slappy.WearFace);
        if (canMix)
        {
            if (ToggleRow("##facemix", Words.FaceMix, ref mixed, Words.FaceMixTip) && Live) slappy.MixFaces(mixed);
            if (mixed) FaceCombo("##idlemouth", lips, Words.FaceMouthPick, Words.FaceMouthTip, slappy.WearFaceMouth);
        }
        var on = Testing || slappy.FaceOn;
        if ((Testing ? SampleSaved : slappy.SavedFaces()) is { } saved) SavedRow(saved, on, Words.SavedFaceName(eyes?.Name, lips?.Name, mixed));

        IdleFaceLook? Worn(string field) => slappy.GetSetting(field, true) is int id ? looks.FirstOrDefault(l => l.Id == id) : null;

        void FaceCombo(string id, IdleFaceLook? worn, Func<string, string>? named, string tip, Action<int> wear)
        {
            var name = worn?.Name ?? Words.FaceNone;
            ImGui.SetCursorPosX(left);
            ImGui.SetNextItemWidth(W);
            using (var combo = Gui.Combo(id, named?.Invoke(name) ?? name))
            {
                if (combo)
                {
                    if (ImGui.Selectable(Words.FaceNone, worn == null) && worn != null && Live) wear(0);
                    foreach (var everyday in new[] { true, false })
                    {
                        if (!everyday) ImGui.Separator();
                        foreach (var look in looks.Where(l => l.Everyday == everyday))
                        {
                            if (ImGui.Selectable(look.Name, look == worn) && look != worn && Live) wear(look.Id);
                            Tip(Words.FaceLips(look.Lips));
                        }
                    }
                }
            }
            Tip(tip);
        }

        var strength = Math.Clamp(GetF("IdleFaceStrength", 0.8f), 0.05f, 5f) * 100;
        if (BarRow("##facestrength", Words.FaceStrength, ref strength, 5, 500, "%.0f %%", Words.FaceStrengthTip, on,
                DefaultOf("IdleFaceStrength", 100, "%.0f %%"))) SetS("IdleFaceStrength", strength / 100);
        var linked = slappy.GetSetting("IdleFaceLinked", true) is true;
        if (slappy.HasSetting("IdleFaceLinked"))
        {
            if (ToggleRow("##facelinked", Words.FaceLinked, ref linked, Words.FaceLinkedTip, on)) SetS("IdleFaceLinked", linked);
            if (!linked)
            {
                var mouth = Math.Clamp(GetF("IdleMouthStrength", 0.8f), 0f, 5f) * 100;
                if (BarRow("##facemouth", Words.FaceMouthStrength, ref mouth, 0, 500, "%.0f %%", Words.FaceStrengthTip, on,
                        DefaultOf("IdleMouthStrength", 100, "%.0f %%"))) SetS("IdleMouthStrength", mouth / 100);
                var cheek = Math.Clamp(GetF("IdleCheekStrength", 0.8f), 0f, 5f) * 100;
                if (BarRow("##facecheek", Words.FaceCheekStrength, ref cheek, 0, 500, "%.0f %%", Words.FaceStrengthTip, on,
                        DefaultOf("IdleCheekStrength", 100, "%.0f %%"))) SetS("IdleCheekStrength", cheek / 100);
            }
        }
        var lift = GetF("IdleFaceTongueLift", 0);
        if (BarRow("##facelift", Words.FaceTongueLift, ref lift, -30, 30, "%+.0f°", Words.FaceTongueLiftTip, on,
                DefaultOf("IdleFaceTongueLift", 1, "%+.0f°"))) SetS("IdleFaceTongueLift", lift);

        if (slappy.HasSetting("IdleFaceTongueSide"))
        {
            var side = GetF("IdleFaceTongueSide", 0);
            if (BarRow("##facesidetongue", Words.FaceTongueSide, ref side, -30, 30, "%+.0f°", Words.FaceTongueSideTip, on,
                    DefaultOf("IdleFaceTongueSide", 1, "%+.0f°"))) SetS("IdleFaceTongueSide", side);
        }
        if (slappy.HasSetting("IdleFaceInEmotes"))
        {
            var inEmotes = slappy.GetSetting("IdleFaceInEmotes", true) is true;
            if (ToggleRow("##faceemotes", Words.FaceInEmotes, ref inEmotes, Words.FaceInEmotesTip, on)) SetS("IdleFaceInEmotes", inEmotes);
        }
        if (slappy.HasSetting("PreserveEmotion"))
        {
            var keep = slappy.GetSetting("PreserveEmotion", true) is true;
            if (ToggleRow("##facekeep", Words.FaceKeep, ref keep, Words.FaceKeepTip, on)) SetS("PreserveEmotion", keep);
        }
        var tongue = slappy.GetSetting("IdleFaceTongue", true) is true;
        if (ToggleRow("##facetongue", Words.FaceTongueOut, ref tongue, Words.FaceTongueOutTip, on)) SetS("IdleFaceTongue", tongue);
        var drool = slappy.GetSetting("IdleFaceDrool", true) is true;
        if (ToggleRow("##facedrool", Words.FaceDrool, ref drool, lala ? Words.FaceDroolLala : Words.FaceDroolTip, on && !lala)) SetS("IdleFaceDrool", drool);

        if (on && drool && !lala && slappy.DroolHere)
        {
            var picking = slappy.DroolPicking;
            if (picking >= 0) slappy.DroolShown();
            ImGui.Dummy(new System.Numerics.Vector2(1, 0));
            PillRow(0,
                ("##idlelip", picking == 0 ? Words.FaceClickIt : Words.DroolSet(false), picking == 0 ? Words.DroolClick(false, null) : Words.DroolSetTip, true,
                    () => slappy.PickDrool(picking == 0 ? -1 : 0), null),
                ("##idletongue", picking == 1 ? Words.FaceClickIt : Words.DroolSet(true), picking == 1 ? Words.DroolClick(true, null) : Words.DroolSetTip, true,
                    () => slappy.PickDrool(picking == 1 ? -1 : 1), null));
        }
        ImGui.Dummy(new System.Numerics.Vector2(1, 0));
        PillRow(0, ("##facestop", Words.FaceStop, Words.FaceStopTip, on, () => { if (Live) slappy.StopIdleFace(); }, null));
        Parts(new[] { KeysPart() });
    }

    private string saveName = "";
    private string? deleting;
    private bool askDelete;

    /// <summary>like the preset row in the dps window</summary>
    private void SavedRow(IReadOnlyList<SavedFace> saved, bool on, string suggested)
    {
        var width = W - H - Gap;
        var worn = saved.FirstOrDefault(f => f.Worn);
        ImGui.SetCursorPosX(left);
        ImGui.SetNextItemWidth(width);
        using (var combo = Gui.Combo("##savedfaces", worn == null ? Words.SavedFaces : Fit.Phrase("", worn.Name, "", ComboRoom(width), out _), placeholder: worn == null))
        {
            if (combo)
            {
                if (saved.Count == 0) TxtDim(Words.SavedFacesEmpty);
                for (var i = 0; i < saved.Count; i++)
                {
                    using var id = ImRaii.PushId(i);
                    // the delete button sits inside its right end
                    var full = ImGui.GetContentRegionAvail().X;
                    var x = ImGui.GetCursorPosX();
                    var mark = ImGui.GetTextLineHeight();
                    var name = Fit.Phrase("", saved[i].Name, "", full - mark - FramePadX * 2, out var cut);
                    if (ImGui.Selectable(name + "##face", saved[i].Worn, ImGuiSelectableFlags.AllowItemOverlap, new Vector2(full, 0)) && Live) slappy.WearSavedFace(i);
                    Tip((cut ? saved[i].Name + "\n" : "") + Words.SavedFaceAbout(saved[i]));
                    ImGui.SameLine(x + full - mark);
                    if (Icon("##delete", FontAwesomeIcon.Times, Words.DeleteSavedFaceTip(saved[i].Name), size: mark))
                    {
                        deleting = saved[i].Name;
                        askDelete = true;
                        ImGui.CloseCurrentPopup();
                    }
                }
            }
        }
        Tip(worn == null ? null : worn.Name + "\n" + Words.SavedFaceAbout(worn));
        ImGui.SameLine(0, Gap);
        if (Icon("##saveface", FontAwesomeIcon.Save, on ? Words.SaveFace : Words.SaveFaceFirst, on))
        {
            saveName = suggested;
            ImGui.OpenPopup("##savefacepopup");
        }
        SavePopup(saved);
        DeletePopup(saved);
        if (Testing) MeasurePopups();
    }

    private void SavePopup(IReadOnlyList<SavedFace> saved)
    {
        using var popup = ImRaii.Popup("##savefacepopup");
        if (!popup) return;
        Txt(Words.SaveFace);
        if (ImGui.IsWindowAppearing()) ImGui.SetKeyboardFocusHere();
        var enter = Input("##facename", Words.PresetName, ref saveName, 48, 260 * S, ImGuiInputTextFlags.EnterReturnsTrue);
        var name = saveName.Trim();
        var taken = saved.Any(f => f.Name == name);
        if (taken)
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 260 * S);
            TxtDim(Words.SavedFaceTaken);
            ImGui.PopTextWrapPos();
        }
        var word = taken ? Words.ReplaceIt : Words.Save;
        if (Button("##savefacedo", null, word, new Vector2(ButtonWidth(null, word), H), enabled: name.Length > 0) || (enter && name.Length > 0))
        {
            if (Live) slappy.SaveFace(name);
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##savefacecancel", null, Words.Cancel, new Vector2(ButtonWidth(null, Words.Cancel), H))) ImGui.CloseCurrentPopup();
    }

    private void DeletePopup(IReadOnlyList<SavedFace> saved)
    {
        if (askDelete) { askDelete = false; ImGui.OpenPopup("##deleteface"); }
        using var popup = ImRaii.Popup("##deleteface");
        if (!popup) return;
        // by name, slappy's own window can change the list meanwhile
        var at = saved.ToList().FindIndex(f => f.Name == deleting);
        if (at < 0) { ImGui.CloseCurrentPopup(); return; }
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 300 * S);
        Txt(Words.DeleteSavedFaceAsk(saved[at].Name));
        ImGui.PopTextWrapPos();
        if (Button("##deleteyes", FontAwesomeIcon.Trash, Words.Delete, new Vector2(ButtonWidth(FontAwesomeIcon.Trash, Words.Delete), H), danger: true))
        {
            if (Live) slappy.DeleteSavedFace(at);
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine(0, Gap);
        if (Button("##deleteno", null, Words.Cancel, new Vector2(ButtonWidth(null, Words.Cancel), H))) ImGui.CloseCurrentPopup();
    }

    /// <summary>the texts that only show in a popup or a tooltip</summary>
    private static void MeasurePopups()
    {
        Fit.Check(Words.SavedFacesEmpty, 240 * S);
        Fit.CheckWrapped(Words.SavedFaceTaken, 260 * S, 2);
        Fit.CheckWrapped(Words.DeleteSavedFaceAsk(SampleSaved[1].Name), 300 * S, 2);
        foreach (var t in new[] { Words.FaceMixTip, Words.FaceEyesTip, Words.FaceMouthTip, Words.SaveFaceFirst }) Fit.CheckWrapped(t, 320 * S, 2);
    }
}
