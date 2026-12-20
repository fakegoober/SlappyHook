using System.Collections;

namespace SlappyHook.Slappy;

// pair sounds are kept per character in Settings.PairAudio. to the windows they're three switches, on = heard
public sealed partial class ReflectionSlappy
{
    private static string? PairAudioField(string path) => path switch
    {
        "PairAudio.All" => "PairAudioSettings.AllMuted",
        "PairAudio.Direct" => "PairAudioSettings.DirectMuted",
        "PairAudio.Auto" => "PairAudioSettings.AutoMuted",
        _ => null,
    };

    // null before the first connect, there's no one to keep them for yet
    private object? AudioPrefs => MainConfig is { } cfg && Field(cfg, "Settings.SyncOwner") is ulong owner && owner != 0 ? Get("Plugin.AudioPrefs") : null;

    private bool PairAudioHere(string field) => Has(field) && Has("Plugin.RefreshPairAudio") && AudioPrefs != null;

    public bool PairMuteHere => Has("PairAudioSettings.Overrides") && Has("PairAudioSettings.AutoNames") && Has("Plugin.RefreshPairAudio") && AudioPrefs != null;

    public bool? PairMuted(string key) =>
        PairMuteHere && Field(AudioPrefs, "PairAudioSettings.Overrides") is IDictionary all && all.Contains(key) ? all[key] as bool? : null;

    /// <summary>the list's setting: auto pairs whose choices you changed aren't muted by it (PairAudio.cs:18)</summary>
    public bool PairListMuted(bool auto, bool configured)
    {
        if (AudioPrefs is not { } prefs) return false;
        return auto ? Field(prefs, "PairAudioSettings.AutoMuted") is true && !configured : Field(prefs, "PairAudioSettings.DirectMuted") is true;
    }

    /// <summary>null: the list's setting again. as slappy's own Set (PairAudio.cs:20)</summary>
    public void SetPairMuted(string key, bool? muted, string? autoName)
    {
        if (!PairMuteHere || AudioPrefs is not { } prefs) return;
        if (Field(prefs, "PairAudioSettings.Overrides") is not IDictionary all || Field(prefs, "PairAudioSettings.AutoNames") is not IDictionary names) return;
        if (muted is { } m)
        {
            all[key] = m;
            if (autoName != null) names[key] = autoName;
        }
        else
        {
            all.Remove(key);
            names.Remove(key);
        }
        Call("Plugin.RefreshPairAudio");
        Call("Plugin.Save");
    }

    /// <summary>slappy's own permissions window for a pair, caught: which pair</summary>
    public (string Key, bool Auto)? PairWindowTarget(object window)
    {
        if (Field(window, "PairPermissionsWindow.target") is not { } t) return null;
        var direct = Field(t, "PairTarget.Direct") is true;
        var key = Field(t, direct ? "PairTarget.Uid" : "PairTarget.Ident") as string;
        return string.IsNullOrEmpty(key) ? null : (key, !direct);
    }

    private void SetPairAudio(string field, bool heard)
    {
        if (AudioPrefs is not { } prefs || !PairAudioHere(field)) return;
        SetField(prefs, field, !heard);
        Call("Plugin.RefreshPairAudio");
        Call("Plugin.Save");
    }
}
