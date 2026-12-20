using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace SlappyHook.Slappy;

// the toy remote (RemoteToy.cs) and dragging by the tail (TailDrag.cs), both slappy 0.1.1610
public sealed partial class ReflectionSlappy
{
    public bool RemoteToyHere => Has("Plugin.remoteSession") && Has("Plugin.RemoteStart") && Has("Plugin.RemoteStop") && Has("Plugin.RemoteTargetNow")
                                 && Has("Plugin.MyRemoteGear") && Has("RemoteSession.Target") && Has("Plugin.remoteBurst");

    public RemoteTarget? RemoteToyTarget()
    {
        if (!RemoteToyHere || Call("Plugin.RemoteTargetNow") is not { } t) return null;
        var who = TupleItem(t, 0) as nint? ?? 0;
        if (who == 0) return null;
        return new RemoteTarget(PersonOf(who)!, who == selfAddress(), who == (Get("Plugin.testClone") as nint? ?? 0));
    }

    private static object? TupleItem(object tuple, int i) => tuple.GetType().GetField("Item" + (i + 1))?.GetValue(tuple);

    public RemoteToyNow? RemoteToy()
    {
        if (!RemoteToyHere || Get("Plugin.remoteSession") is not { } s) return null;
        var target = Field(s, "RemoteSession.Target") as nint? ?? 0;
        var to = Field(s, "RemoteSession.To") as string ?? "";
        var connected = Call("Plugin.RemoteConnected", s) is true;
        var mine = to.Length == 0;
        IEnumerable? gear = mine ? Call("Plugin.MyRemoteGear") as IEnumerable
            : Call("Plugin.RemoteFor", target) is { } remote && Field(remote, "RemotePlayer.Uid") is string uid && Call("Plugin.ToySideOf", uid) is { } side
                ? Field(side, "RemoteToySide.Gear") as IEnumerable : null;
        var toys = new List<RemoteToyWorn>();
        var i = 0;
        foreach (var g in gear?.Cast<object?>() ?? Enumerable.Empty<object?>())
        {
            if (g != null && PropOf(g, "On") is true) toys.Add(new RemoteToyWorn(i, PropOf(g, "Spot") as int? ?? 0, PropOf(g, "Own") is true));
            i++;
        }
        var self = target == selfAddress();
        return new RemoteToyNow(PersonOf(target), self, mine && !self, connected, toys);
    }

    public void RemoteToyStart() => Call("Plugin.RemoteStart");

    public void RemoteToyStop() => Call("Plugin.RemoteStop", "stopped.");

    public RemoteKnobs RemoteToyKnobs() => new(Get("Plugin.remotePattern") as int? ?? 0, Get("Plugin.remoteSpeed") as float? ?? 1f,
        Get("Plugin.remoteLinked") is not false, Get("Plugin.remoteMaster") as float? ?? 0.5f, Get("Plugin.remoteLevels") as float[] ?? new float[4]);

    public void SetRemoteToyKnobs(RemoteKnobs k)
    {
        Set("Plugin.remotePattern", Math.Clamp(k.Pattern, 0, 5));
        Set("Plugin.remoteSpeed", Math.Clamp(k.Speed, 0.25f, 3f));
        Set("Plugin.remoteLinked", k.Linked);
        Set("Plugin.remoteMaster", Math.Clamp(k.Master, 0f, 1f));
        // the array is slappy's own and readonly, so its values are copied in
        if (Get("Plugin.remoteLevels") is float[] levels && levels != k.Levels)
            for (var i = 0; i < Math.Min(levels.Length, k.Levels.Length); i++) levels[i] = Math.Clamp(k.Levels[i], 0f, 1f);
    }

    /// <summary>every frame the button is drawn: slappy lets go by itself when it isn't</summary>
    public void RemoteToyBurst(bool held)
    {
        Set("Plugin.remoteBurst", held);
        Set("Plugin.remoteBurstFrame", Dalamud.Bindings.ImGui.ImGui.GetFrameCount());
    }

    public bool RemoteToyPreview
    {
        get => Get("Plugin.remoteToyPreview") is true;
        set => Set("Plugin.remoteToyPreview", value);
    }

    private void AddRemoteToy(List<NowRow> rows)
    {
        if (RemoteToy() is { } r)
            rows.Add(new NowRow { Kind = NowKind.RemoteToy, Who = r.Self || r.TestCopy ? null : r.Who, Part = r.TestCopy ? "copy" : null, Asking = !r.Connected });
        if (!Has("Plugin.remoteToySides") || !Has("Plugin.RemoteToyAccepted") || !Has("Plugin.RemoteToyEndFor") || Get("Plugin.remoteToySides") is not IDictionary sides)
            return;
        var mine = Call("Plugin.MyIdent") as string ?? "";
        var remotes = Get("Plugin.remotes") as IDictionary;
        foreach (DictionaryEntry e in sides)
        {
            if (e.Key is not string uid || Field(e.Value, "RemoteToySide.To") as string != mine || mine.Length == 0) continue;
            if (Call("Plugin.RemoteToyAccepted", uid) is not true || remotes == null || !remotes.Contains(uid)) continue;
            if (Field(remotes[uid], "RemotePlayer.Owner") is not nint owner || owner == 0) continue;
            rows.Add(new NowRow { Kind = NowKind.RemoteToyOnMe, Who = PersonOf(owner), Handle = uid });
        }
    }

    private void AddTailDrag(List<NowRow> rows)
    {
        if (!Has("Plugin.tailDrag") || !Has("Plugin.TailDragStop") || Get("Plugin.tailDrag") is not { } d) return;
        var real = Field(d, "TailDragOne.Real") as nint? ?? 0;
        var name = Field(d, "TailDragOne.Name") as string;
        rows.Add(new NowRow
        {
            Kind = NowKind.TailDrag, Who = new Person(real, string.IsNullOrEmpty(name) ? NameOf(real) : name),
            Asking = Field(d, "TailDragOne.Pair") is true && Field(d, "TailDragOne.WasOn") is not true,
        });
    }

    /// <summary>a kiss on a pair waits for their yes (Kiss.cs:131)</summary>
    private bool KissAsking(nint kissed) =>
        Has("Plugin.kissTimedEnd") && kissed != 0 && kissed == (Get("Plugin.kissTimedOn") as nint? ?? 0) && Get("Plugin.kissTimedEnd") is DateTime end && end == DateTime.MaxValue;
}
