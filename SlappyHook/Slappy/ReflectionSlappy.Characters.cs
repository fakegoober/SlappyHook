using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;

namespace SlappyHook.Slappy;

// idle faces (IdleFace.cs, IdleExpressions.cs) and hand signs (CharacterSigns.cs), 0.1.1660
public sealed partial class ReflectionSlappy
{
    private IReadOnlyList<IdleFaceLook>? idleFaces;

    public IReadOnlyList<IdleFaceLook> IdleFaces()
    {
        if (idleFaces != null) return idleFaces;
        var lazy = Get("Plugin.IdleLooks");
        if (lazy?.GetType().GetProperty("Value")?.GetValue(lazy) is not IDictionary all) return Array.Empty<IdleFaceLook>();
        var list = new List<IdleFaceLook>();
        foreach (DictionaryEntry e in all)
        {
            if (e.Key is not int id || e.Value is not { } look) continue;
            var name = Prop(Prop(look, "IdleLook.Style"), "ExprStyle.Name") as string ?? "";
            var icon = Prop(look, "IdleLook.Icon") is FontAwesomeIcon i ? i : FontAwesomeIcon.Smile;
            var lips = Prop(look, "IdleLook.Lips") is { } l ? Convert.ToInt32(l) : 0;
            // the same split as slappy's own window (IdleFace.cs:109)
            list.Add(new IdleFaceLook(id, name, icon, lips, id >= 100 || id == 4));
        }
        return idleFaces = list;
    }

    public bool HasSigns => Has("Plugin.characterSign") && Has("Plugin.GestureNames") && Has("SignChoice.Kind") && Has("Plugin.signEditOn");

    public string[] SignNames => Get("Plugin.GestureNames") as string[] ?? Array.Empty<string>();

    private Type? GestureType => OwnerType("Gesture");

    public bool SignShown(int kind) =>
        !Has("Plugin.SignShown") || GestureType is not { } g || Call("Plugin.SignShown", Enum.ToObject(g, kind)) is not false;

    public SignPose? Sign()
    {
        if (Get("Plugin.characterSign") is not { } s) return null;
        int I(string name) => Prop(s, "SignChoice." + name) is { } v ? Convert.ToInt32(v) : 0;
        float F(string name) => Prop(s, "SignChoice." + name) as float? ?? 0;
        bool B(string name) => Prop(s, "SignChoice." + name) is true;
        return new SignPose(I("Kind"), I("Sides"), B("Animate"), F("Height"), F("Width"), F("Reach"), F("Tilt"), B("Face"), B("Tongue"));
    }

    public void SetSign(SignPose p)
    {
        if (GestureType is not { } gesture || OwnerType("SignChoice") is not { } type) return;
        try
        {
            // a record: made again, as slappy's own window does
            var made = type.GetConstructors(All).First(c => c.GetParameters().Length == 9)
                .Invoke(new object[] { Enum.ToObject(gesture, p.Kind), p.Sides, p.Animate, p.Height, p.Width, p.Reach, p.Tilt, p.Face, p.Tongue });
            Set("Plugin.characterSign", made);
        }
        catch (Exception e)
        {
            Fail("Plugin.characterSign", e);
        }
    }

    public bool SignSuggestiveAllowed =>
        Has("Plugin.SignAllowed") && GestureType is { } g && selfAddress() is var me && me != 0 && Call("Plugin.SignAllowed", me, Enum.ToObject(g, 14)) is true;

    public bool HasSignEdit(int kind) => GestureType is { } g && Call("Plugin.HasSignEdit", Enum.ToObject(g, kind)) is true;

    public void ResetSignEdit(int kind)
    {
        if (GestureType is { } g) Call("Plugin.ResetSignEdit", Enum.ToObject(g, kind));
    }

    public bool HasPointAim => Has("Plugin.pointMode") && Has("Plugin.pointSpot") && Has("Plugin.pickPoint") && Has("Plugin.PointAim");

    public int PointMode => Get<int>("Plugin.pointMode");

    public void SetPointMode(int mode)
    {
        Set("Plugin.pointMode", mode);
        SetPointPicking(false);
    }

    public bool PointPicking => Get<bool>("Plugin.pickPoint");

    public void SetPointPicking(bool on) => Set("Plugin.pickPoint", on);

    public void PointAt(Vector3 spot)
    {
        Set("Plugin.pointSpot", spot);
        SetPointMode(2);
    }

    public bool PointAimed => Call("Plugin.PointAim") != null;
}
