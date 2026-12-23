using System;
using System.Reflection;

namespace SlappyHook.Slappy;

// the pair emotes permission. unlike the others it's one of three, and null for a pair without its own
public sealed partial class ReflectionSlappy
{
    public bool HasPairEmotes => Has("Settings.PairEmotes") && Has("SyncPair.PairEmotes") && Has("AutoPairPref.PairEmotes");

    public int PairEmotes => ConfigValue("Settings.PairEmotes") is Enum e ? Convert.ToInt32(e) : 1;

    private int? EmotesOf(object o, string owner) => Field(o, owner + ".PairEmotes") is Enum e ? Convert.ToInt32(e) : null;

    private void SetEmotes(object o, string owner, int? policy)
    {
        var key = owner + ".PairEmotes";
        if (Member(key) is not FieldInfo f) return;
        SetField(o, key, policy is { } p ? Enum.ToObject(Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType, p) : null);
    }
}
