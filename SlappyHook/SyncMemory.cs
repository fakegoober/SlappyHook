using System;
using System.Linq;
using SlappyHook.Slappy;

namespace SlappyHook;

/// <summary>
/// remembers when your pairs were last seen and what they were called. looks once a second, saves at most
/// once a minute unless a name or code changed
/// </summary>
public sealed class SyncMemory
{
    private readonly ISlappy slappy;
    private readonly Configuration config;
    private readonly Func<string?> character;
    private long lastTick, lastSave;
    private bool dirty;

    public SyncMemory(ISlappy slappy, Configuration config, Func<string?> character)
    {
        this.slappy = slappy;
        this.config = config;
        this.character = character;
    }

    /// <summary>null when nobody is logged in</summary>
    public SyncCharacter? Now
    {
        get
        {
            if (character() is not { } key) return null;
            if (!config.Sync.TryGetValue(key, out var c)) config.Sync[key] = c = new SyncCharacter();
            return c;
        }
    }

    public SyncPairMemory? Of(string uid) => Now is { } c && c.Pairs.TryGetValue(uid, out var m) ? m : null;

    /// <summary>we saw this one start, so "not seen yet" can be true</summary>
    public void Added(string uid)
    {
        if (Now is not { } c) return;
        c.Pairs[uid] = new SyncPairMemory();
        config.Save();
    }

    public void Removed(string uid)
    {
        if (Now is { } c && c.Pairs.Remove(uid)) config.Save();
    }

    public void Tick()
    {
        var now = Environment.TickCount64;
        if (now - lastTick < 1000 || !slappy.Available) return;
        lastTick = now;
        if (Now is not { } c) return;
        var save = false;
        if (slappy.SyncCode is { } code && code != c.Code) { c.Code = code; save = true; }
        var pairs = slappy.CodePairs();
        if (!c.Started)
        {
            // we don't know about the ones that were there before us
            foreach (var p in pairs) c.Pairs.TryAdd(p.Uid, new SyncPairMemory { Before = true });
            c.Started = true;
            save = true;
        }
        foreach (var p in pairs)
        {
            // new since last time, so added here or in slappy
            if (!c.Pairs.TryGetValue(p.Uid, out var m)) { c.Pairs[p.Uid] = m = new SyncPairMemory(); save = true; }
            if (p.NearName is { Length: > 0 } name && name != "Someone" && name != m.Name) { m.Name = name; save = true; }
            if (p.Online && !p.Paused)
            {
                if (m.LastSeen == null) save = true;
                m.LastSeen = DateTime.UtcNow;
                dirty = true;
            }
        }
        if (save || (dirty && now - lastSave > 60_000))
        {
            config.Save();
            lastSave = now;
            dirty = false;
        }
    }
}
