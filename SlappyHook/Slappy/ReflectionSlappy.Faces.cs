using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SlappyHook.Slappy;

// facial expressions: slappy's styles and its drool spot picker (Faces.cs, DroolPick.cs, 0.1.1610)
public sealed partial class ReflectionSlappy
{
    private int[]? faceStyleIds;

    public IReadOnlyList<int>? FaceStyleIds()
    {
        if (faceStyleIds != null) return faceStyleIds;
        if (Get("Plugin.ExprStyles") is not Array styles) return null;
        var ids = new int[styles.Length];
        for (var i = 0; i < ids.Length; i++) ids[i] = Prop(styles.GetValue(i), "ExprStyle.Id") as int? ?? 0;
        return faceStyleIds = ids;
    }

    public int AhegaoStyle => Get("Plugin.AhegaoStyle") as int? ?? -1;

    public bool DroolHere => Has("Plugin.droolPick") && Has("Plugin.droolPickShown") && Has("Plugin.renderFrame") && Has("Plugin.FluidPickWho") &&
                             Has("DroolPick.Actor") && Has("DroolPick.Tongue");

    public int DroolPicking => Get("Plugin.droolPick") is { } pick ? Field(pick, "DroolPick.Tongue") is true ? 1 : 0 : -1;

    public void PickDrool(int what)
    {
        if (!DroolHere) return;
        if (what < 0) { Set("Plugin.droolPick", null); return; }
        if (Member("Plugin.droolPick") is not FieldInfo f) return;
        try
        {
            var pick = Activator.CreateInstance(f.FieldType, nonPublic: true);
            SetField(pick, "DroolPick.Actor", Call("Plugin.FluidPickWho") as nint? ?? 0);
            SetField(pick, "DroolPick.Tongue", what == 1);
            Set("Plugin.droolPick", pick);
            DroolShown();
        }
        catch (Exception e)
        {
            Fail("Plugin.droolPick", e);
        }
    }

    /// <summary>slappy drops a pick that wasn't shown for 4 frames (DroolPick.cs:164)</summary>
    public void DroolShown()
    {
        if (DroolHere && Get("Plugin.renderFrame") is int frame) Set("Plugin.droolPickShown", frame);
    }

    public bool DroolLalafell => Call("Plugin.LalaGuard", Call("Plugin.FluidPickWho") as nint? ?? 0) is true;

    // idle faces: picking, mixing two and the saved ones, as slappy's own window does it (IdleFace.cs, 0.1.1697)

    private const float TongueMost = 30;   // Faces.cs:130

    private sealed record FaceMix(int Face, int Mouth, bool Combine, bool Linked, float Strength, float MouthStrength, float CheekStrength,
        bool Tongue, float TongueLift, float TongueSide, bool Drool);

    /// <summary>how the face was before a saved one was put on. picking another face goes back to it</summary>
    private FaceMix? beforeSaved;

    private bool FaceKnown(int id) => id > 0 && IdleFaces().Any(f => f.Id == id);

    private string? FaceName(int id) => id > 0 ? IdleFaces().FirstOrDefault(f => f.Id == id)?.Name : null;

    public bool FaceOn => FaceKnown(Setting("IdleFace") as int? ?? 0) ||
                          (Setting("IdleFaceCombine") is true && FaceKnown(Setting("IdleFaceMouth") as int? ?? 0));

    private static float FaceStrength(float v) => float.IsFinite(v) ? Math.Clamp(v, 0.05f, 5f) : 0.8f;
    private static float PartStrength(float v) => float.IsFinite(v) ? Math.Clamp(v, 0f, 5f) : 0.8f;
    private static float TongueAngle(float v) => float.IsFinite(v) ? Math.Clamp(v, -TongueMost, TongueMost) : 0;

    /// <summary>into slappy's settings without saving, so a whole face is one save</summary>
    private void PutFace(string field, object value)
    {
        if (MainConfig is not { } cfg || ResolvePath(field) is not { } p) return;
        try { p.Field.SetValue(cfg, value); }
        catch (Exception e) { Fail("Settings." + field, e); }
    }

    private void PutFace(FaceMix f)
    {
        PutFace("IdleFace", f.Face);
        PutFace("IdleFaceMouth", f.Mouth);
        PutFace("IdleFaceCombine", f.Combine);
        PutFace("IdleFaceLinked", f.Linked);
        PutFace("IdleFaceStrength", FaceStrength(f.Strength));
        PutFace("IdleMouthStrength", PartStrength(f.MouthStrength));
        PutFace("IdleCheekStrength", PartStrength(f.CheekStrength));
        PutFace("IdleFaceTongue", f.Tongue);
        PutFace("IdleFaceTongueLift", TongueAngle(f.TongueLift));
        PutFace("IdleFaceTongueSide", TongueAngle(f.TongueSide));
        PutFace("IdleFaceDrool", f.Drool);
        if (!f.Drool) PickDrool(-1);
    }

    private FaceMix FaceNow()
    {
        int I(string field) => Setting(field) as int? ?? 0;
        float F(string field, float none) => Setting(field) as float? ?? none;
        bool B(string field) => Setting(field) is true;
        return new FaceMix(I("IdleFace"), I("IdleFaceMouth"), B("IdleFaceCombine"), B("IdleFaceLinked"), F("IdleFaceStrength", 0.8f),
            F("IdleMouthStrength", 0.8f), F("IdleCheekStrength", 0.8f), B("IdleFaceTongue"), F("IdleFaceTongueLift", 0), F("IdleFaceTongueSide", 0),
            B("IdleFaceDrool"));
    }

    private FaceMix FaceOf(object? saved)
    {
        int I(string key) => Field(saved, key) as int? ?? 0;
        float F(string key, float none) => Field(saved, key) as float? ?? none;
        bool B(string key) => Field(saved, key) is true;
        return new FaceMix(I("IdleFacePreset.Face"), I("IdleFacePreset.Mouth"), B("IdleFacePreset.Combine"), B("IdleFacePreset.Linked"),
            F("IdleFacePreset.Strength", 0.8f), F("IdleFacePreset.MouthStrength", 0.8f), F("IdleFacePreset.CheekStrength", 0.8f),
            B("IdleFacePreset.Tongue"), F("IdleFacePreset.TongueLift", 0), F("IdleFacePreset.TongueSide", 0), B("IdleFacePreset.Drool"));
    }

    private static bool SameFace(FaceMix saved, FaceMix now)
    {
        bool Near(float a, float b, float by) => MathF.Abs(a - b) < by;
        return saved.Face == now.Face && saved.Combine == now.Combine && (!saved.Combine || saved.Mouth == now.Mouth) &&
               saved.Linked == now.Linked && Near(saved.Strength, now.Strength, 0.005f) &&
               (saved.Linked || (Near(saved.MouthStrength, now.MouthStrength, 0.005f) && Near(saved.CheekStrength, now.CheekStrength, 0.005f))) &&
               saved.Tongue == now.Tongue && Near(saved.TongueLift, now.TongueLift, 0.05f) && Near(saved.TongueSide, now.TongueSide, 0.05f) &&
               saved.Drool == now.Drool;
    }

    /// <summary>a pick changed: the tongue comes out with a tongue-out face and goes back in after it</summary>
    private void PickFace(string field, object value)
    {
        var was = Call("Plugin.TongueStyleOn", MainConfig) is true;
        PutFace(field, value);
        var now = Call("Plugin.TongueStyleOn", MainConfig) is true;
        if (was != now) PutFace("IdleFaceTongue", now);
        if (!FaceOn) PickDrool(-1);
        Call("Plugin.Save");
    }

    /// <summary>another pick after a saved face: both faces off, and the rest as it was before the saved one</summary>
    private void LeaveSavedFace()
    {
        if (beforeSaved is not { } was) return;
        beforeSaved = null;
        PutFace(was with { Face = 0, Mouth = 0, Combine = Setting("IdleFaceCombine") is true });
    }

    public void WearFace(int id)
    {
        LeaveSavedFace();
        if (!Has("Plugin.WearIdleFace")) { PickFace("IdleFace", id); return; }
        Call("Plugin.WearIdleFace", id);
        Call("Plugin.Save");
    }

    public void WearFaceMouth(int id)
    {
        LeaveSavedFace();
        PickFace("IdleFaceMouth", id);
    }

    public void MixFaces(bool on) => PickFace("IdleFaceCombine", on);

    private IList? SavedFaceList()
    {
        if (MainConfig is not { } cfg || Member("Settings.IdleFaceFavorites") is not FieldInfo f || !Has("IdleFacePreset.Name") || !Has("IdleFacePreset.Face")) return null;
        try
        {
            if (f.GetValue(cfg) is not IList list)
            {
                list = (IList)Activator.CreateInstance(f.FieldType)!;
                f.SetValue(cfg, list);
            }
            return list;
        }
        catch (Exception e)
        {
            Fail("Settings.IdleFaceFavorites", e);
            return null;
        }
    }

    public IReadOnlyList<SavedFace>? SavedFaces()
    {
        if (SavedFaceList() is not { } list) return null;
        var now = FaceNow();
        return Items(list).Select(p =>
        {
            var f = FaceOf(p);
            return new SavedFace(Field(p, "IdleFacePreset.Name") as string ?? "", FaceName(f.Face), f.Combine ? FaceName(f.Mouth) : null,
                f.Combine, f.Tongue, f.Drool, SameFace(f, now));
        }).ToList();
    }

    public void WearSavedFace(int index)
    {
        if (SavedFaceList() is not { } list || index < 0 || index >= list.Count) return;
        // from one saved face to the next it stays as before the first
        beforeSaved ??= FaceNow();
        var f = FaceOf(list[index]);
        PutFace(f with { Face = FaceKnown(f.Face) ? f.Face : 0, Mouth = FaceKnown(f.Mouth) ? f.Mouth : 0 });
        Call("Plugin.Save");
    }

    public void SaveFace(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || SavedFaceList() is not { } list || OwnerType("IdleFacePreset") is not { } type) return;
        try
        {
            var saved = Activator.CreateInstance(type)!;
            var now = FaceNow();
            SetField(saved, "IdleFacePreset.Name", name);
            SetField(saved, "IdleFacePreset.Face", now.Face);
            SetField(saved, "IdleFacePreset.Mouth", now.Mouth);
            SetField(saved, "IdleFacePreset.Combine", now.Combine);
            SetField(saved, "IdleFacePreset.Linked", now.Linked);
            SetField(saved, "IdleFacePreset.Strength", now.Strength);
            SetField(saved, "IdleFacePreset.MouthStrength", now.MouthStrength);
            SetField(saved, "IdleFacePreset.CheekStrength", now.CheekStrength);
            SetField(saved, "IdleFacePreset.Tongue", now.Tongue);
            SetField(saved, "IdleFacePreset.TongueLift", now.TongueLift);
            SetField(saved, "IdleFacePreset.TongueSide", now.TongueSide);
            SetField(saved, "IdleFacePreset.Drool", now.Drool);
            var existing = -1;
            for (var i = 0; i < list.Count; i++)
                if (Field(list[i], "IdleFacePreset.Name") as string == name) { existing = i; break; }
            if (existing >= 0) list[existing] = saved;
            else list.Add(saved);
            Call("Plugin.Save");
        }
        catch (Exception e)
        {
            Fail("IdleFacePreset.new", e);
        }
    }

    public void DeleteSavedFace(int index)
    {
        if (SavedFaceList() is not { } list || index < 0 || index >= list.Count) return;
        list.RemoveAt(index);
        Call("Plugin.Save");
    }
}
