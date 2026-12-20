using System;
using System.Collections.Generic;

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
        if (Member("Plugin.droolPick") is not System.Reflection.FieldInfo f) return;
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
}
