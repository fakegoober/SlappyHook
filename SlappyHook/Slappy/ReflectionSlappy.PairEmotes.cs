using System;
using System.Reflection;

namespace SlappyHook.Slappy;

// the pair emotes and animation permissions. unlike the others they're one of three, and null for a pair without its own
public sealed partial class ReflectionSlappy
{
    public bool HasPairEmotes => Has("Settings.PairEmotes") && Has("SyncPair.PairEmotes") && Has("AutoPairPref.PairEmotes");

    public int PairEmotes => ConfigValue("Settings.PairEmotes") is Enum e ? Convert.ToInt32(e) : 1;

    public bool HasAnimSync => Has("Settings.AnimSync") && Has("SyncPair.AnimSync") && Has("AutoPairPref.AnimSync");

    public int AnimSync => ConfigValue("Settings.AnimSync") is Enum e ? Convert.ToInt32(e) : 1;

    public bool? HasPlappy(string key) => Call("Plugin.AnimReadyFor", key) as bool?;

    private int? PolicyOf(object o, string owner, string field) => Field(o, owner + "." + field) is Enum e ? Convert.ToInt32(e) : null;

    private void SetPolicy(object o, string owner, string field, int? policy)
    {
        var key = owner + "." + field;
        if (Member(key) is not FieldInfo f) return;
        SetField(o, key, policy is { } p ? Enum.ToObject(Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType, p) : null);
    }
}
