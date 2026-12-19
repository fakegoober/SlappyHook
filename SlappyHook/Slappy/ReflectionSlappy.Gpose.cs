using System;
using System.Collections;
using System.Collections.Generic;

namespace SlappyHook.Slappy;

/// <summary>what slappy's Grab & Kiss tab in gpose does</summary>
public sealed partial class ReflectionSlappy
{
    public bool HandLock => Get("Plugin.handLock") is true;

    public bool NotesMoving => Get("Plugin.notesMoving") is true;
    public void SetNotesMoving(bool on) => Set("Plugin.notesMoving", on);

    public void SetHandLock(bool on)
    {
        // off lets the kept grabs go too
        if (on) Set("Plugin.handLock", true);
        else Call("Plugin.UnlockGrabs");
    }

    public bool PoseCrouch => Get("Plugin.gposeCrouch") is true;
    public void SetPoseCrouch(bool on) => Set("Plugin.gposeCrouch", on);

    private Array? OwnHands => Get("Plugin.hands") as Array;

    public bool PoseHandHolds(int side) => OwnHands is { } a && side < a.Length && a.GetValue(side) != null;

    public bool PoseKissing => Get("Plugin.kissMine") != null;

    public void PoseLetGo(int what)
    {
        if (what is 0 or 1 or 3 && OwnHands is { } a)
            for (var s = 0; s < a.Length; s++)
                if ((what == 3 || s == what) && a.GetValue(s) is { } h) SetField(h, "HandHold.Releasing", true);
        if (what is 2 or 3)
        {
            Set("Plugin.kissMine", null);
            Set("Plugin.kissLocked", false);
        }
    }

    public IReadOnlyList<Person> PoseHolders()
    {
        var list = new List<Person>();
        if (Get("Plugin.gposeHands") is not IDictionary all) return list;
        var me = Plugin.Targets.GPoseTarget?.Address ?? 0;
        foreach (DictionaryEntry e in all)
        {
            if (e.Key is not nint who || who == me || Call("Plugin.ObjectAlive", who) is not true) continue;
            if (e.Value is not Array set || !HasAny(set)) continue;
            list.Add(new Person(who, NameOf(who)));
        }
        return list;
    }

    private static bool HasAny(Array set)
    {
        foreach (var h in set) if (h != null) return true;
        return false;
    }

    public void PoseLetGoOf(nint actor)
    {
        if (Get("Plugin.gposeHands") is not IDictionary all || !all.Contains(actor) || all[actor] is not Array set) return;
        foreach (var h in set) if (h != null) SetField(h, "HandHold.Releasing", true);
    }

    public void ExportPose(nint actor)
    {
        if (actor == 0 || Get("Plugin.exportAsked") is not HashSet<nint> asked) return;
        asked.Add(actor);
    }

    public string PoseExportSaid => Get("Plugin.exportSaid") as string ?? "";

    public string? PosesFolder => Get("Plugin.PosesFolder") as string;
}
