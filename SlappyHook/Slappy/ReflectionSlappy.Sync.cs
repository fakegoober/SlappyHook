using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace SlappyHook.Slappy;

// sync pairs. each change does what slappy's sync page does, in the same order. nothing starts unless everything it
// needs is there ({CanEditPairs}), so a slappy update can't leave half a change
public sealed partial class ReflectionSlappy
{
    private static readonly string[] ChoiceFields = { "HandsOk", "LeashOk", "CarryOk", "KissOk", "UndressOk", "DpsOk", "TouchOk" };

    private static readonly string[] PairWriteMembers =
    {
        "Plugin.mainConfig", "Plugin.Save", "Plugin.syncUid", "Plugin.syncPeers", "PeerInfo.Online", "PeerInfo.Ident",
        "Plugin.autoPairUids", "Plugin.ForgetPeer", "Plugin.SendPairs", "Plugin.DropRemote", "Plugin.ValidSyncUid",
        "Plugin.handsUnticked", "Plugin.AutoOnly", "Plugin.AutoPrefMake", "Plugin.AutoPrefFor", "Plugin.autoAskedAt",
        "Settings.SyncPairs", "Settings.AutoPairPrefs", "SyncPair.Uid", "SyncPair.Note", "SyncPair.Paused",
        "AutoPairPref.Ident", "AutoPairPref.Paused",
    };

    private static IEnumerable<string> AllPairWriteMembers =>
        PairWriteMembers.Concat(ChoiceFields.SelectMany(f => new[] { "Settings.Def" + f, "SyncPair." + f, "AutoPairPref." + f }));

    public IReadOnlyList<string> PairMembersMissing()
    {
        var missing = AllPairWriteMembers.Where(k => !Has(k)).ToList();
        if (OwnerType("SyncPair") is not { } t || t.GetConstructor(Type.EmptyTypes) == null) missing.Add("SyncPair()");
        return missing;
    }

    private int pairCheckFrame = -1;
    private bool pairCheck;

    public bool CanEditPairs
    {
        get
        {
            var frame = Dalamud.Bindings.ImGui.ImGui.GetFrameCount();
            if (frame != pairCheckFrame) { pairCheckFrame = frame; pairCheck = Available && PairMembersMissing().Count == 0; }
            return pairCheck;
        }
    }

    private IList? PairList => ConfigValue("Settings.SyncPairs") as IList;
    private IList? PrefList => ConfigValue("Settings.AutoPairPrefs") as IList;
    private IDictionary? Peers => Get("Plugin.syncPeers") as IDictionary;
    private HashSet<string>? AutoUids => Get("Plugin.autoPairUids") as HashSet<string>;

    private object? Peer(string uid) => Peers is { } d && d.Contains(uid) ? d[uid] : null;

    private PairChoices ChoicesOf(object? o, string owner)
    {
        if (o == null) return DefaultChoices;
        bool F(string f) => Field(o, owner + "." + f) is true;
        return new PairChoices(F("HandsOk"), F("LeashOk"), F("CarryOk"), F("KissOk"), F("UndressOk"), F("DpsOk"), F("TouchOk"), PolicyOf(o, owner, "PairEmotes"), PolicyOf(o, owner, "AnimSync"));
    }

    public PairChoices DefaultChoices
    {
        get
        {
            bool D(string f, bool fallback) => ConfigValue("Settings.Def" + f) as bool? ?? fallback;
            return new PairChoices(D("HandsOk", false), D("LeashOk", false), D("CarryOk", false), D("KissOk", false), D("UndressOk", false),
                D("DpsOk", false), D("TouchOk", true));
        }
    }

    private static string Format(string uid) => uid.Length == 10 ? uid[..5] + "-" + uid[5..] : uid;

    public IReadOnlyList<CodePair> CodePairs()
    {
        // slappy's remotes that have a character, by code
        var near = new Dictionary<string, nint>();
        foreach (var r in Remotes())
            if (Field(r, "RemotePlayer.Uid") is string u && Field(r, "RemotePlayer.Owner") is nint owner && owner != 0) near[u] = owner;
        var list = new List<CodePair>();
        foreach (var p in Items(PairList))
        {
            var uid = Field(p, "SyncPair.Uid") as string ?? "";
            var online = Field(Peer(uid), "PeerInfo.Online") is true;
            var at = near.GetValueOrDefault(uid);
            list.Add(new CodePair(uid, Format(uid), Field(p, "SyncPair.Note") as string ?? "", Field(p, "SyncPair.Paused") is true, online,
                at, at != 0 ? NameOf(at) : null, ChoicesOf(p, "SyncPair")));
        }
        return list;
    }

    public IReadOnlyList<AutoPairRow> AutoPairs()
    {
        var list = new List<AutoPairRow>();
        if (ConfigValue("Settings.AutoPair") is not true) return list;
        // the code of whoever is paired through a plugin right now
        var uidOf = new Dictionary<string, string>();
        foreach (var uid in AutoUids?.ToArray() ?? Array.Empty<string>())
            if (Field(Peer(uid), "PeerInfo.Ident") is string ident && ident.Length > 0) uidOf[ident] = uid;
        // 0.1.1660: no AutoRows any more, slappy fills its Visible and Configured lists (PairRow records) for its window
        Call("Plugin.CollectPairRows", "");
        var configured = Items(Get("Plugin.configuredPairs")).Select(r => RowProp(r, "Ident") as string).Where(s => s != null).ToHashSet();
        var seen = new HashSet<string>();
        foreach (var row in Items(Get("Plugin.visiblePairs")).Concat(Items(Get("Plugin.configuredPairs"))))
        {
            if (RowProp(row, "Direct") != null || RowProp(row, "Ident") is not string ident || !seen.Add(ident)) continue;
            var name = RowProp(row, "Name") as string ?? "";
            var at = RowProp(row, "Address") is nint a ? a : 0;
            var status = RowProp(row, "Status") is { } s ? Convert.ToInt32(s) : 1;   // PairState: Online, Offline, Paused
            var pref = Call("Plugin.AutoPrefFor", ident);
            list.Add(new AutoPairRow(ident, name, at, status == 2, status == 0, configured.Contains(ident), ChoicesOf(pref, "AutoPairPref"), uidOf.GetValueOrDefault(ident)));
        }
        return list;
    }

    private object? PairOf(string uid) => Items(PairList).FirstOrDefault(p => Field(p, "SyncPair.Uid") as string == uid);

    public AddResult AddPair(string text, out string uid)
    {
        // letters and digits only, then 10 of A-Z without I and O, 2-9
        uid = new string(text.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (uid.Length == 0) return AddResult.Empty;
        if (!CanEditPairs) return AddResult.NotReady;
        if (Call("Plugin.ValidSyncUid", uid) is not true) return AddResult.NotACode;
        if (uid == Get("Plugin.syncUid") as string) return AddResult.OwnCode;
        var code = uid;
        if (Items(PairList).Any(p => Field(p, "SyncPair.Uid") as string == code)) return AddResult.Already;
        if (PairList is not { } list) return AddResult.NotReady;
        if (list.Count >= 200) return AddResult.Full;
        try
        {
            var pair = Activator.CreateInstance(OwnerType("SyncPair")!)!;
            SetField(pair, "SyncPair.Uid", uid);
            var d = DefaultChoices;
            SetChoices(pair, "SyncPair", d);
            if (AutoUids is { } auto && auto.Remove(uid)) Call("Plugin.ForgetPeer", uid);
            list.Add(pair);
            // what you picked for them as an auto pair (0.1.1933)
            if (Has("Plugin.TakeAutoChoices")) Call("Plugin.TakeAutoChoices", pair);
            Call("Plugin.SendPairs");
            Call("Plugin.Save");
            return AddResult.Added;
        }
        catch (Exception e)
        {
            Fail("SyncPair()", e);
            return AddResult.NotReady;
        }
    }

    private void SetChoices(object o, string owner, PairChoices c)
    {
        var values = new[] { c.Hands, c.Leash, c.Carry, c.Kiss, c.Undress, c.Dps, c.Touch };
        for (var i = 0; i < ChoiceFields.Length; i++) SetField(o, owner + "." + ChoiceFields[i], values[i]);
        SetPolicy(o, owner, "PairEmotes", c.Emotes);
        SetPolicy(o, owner, "AnimSync", c.Anim);
    }

    public void SetPairPaused(string uid, bool paused)
    {
        if (!CanEditPairs || PairOf(uid) is not { } pair) return;
        SetField(pair, "SyncPair.Paused", paused);
        ForgetOnce(uid);
        if (paused)
        {
            AutoUids?.Remove(uid);
            Call("Plugin.DropRemote", uid);
            SetField(Peer(uid), "PeerInfo.Online", false);
        }
        else Call("Plugin.ForgetPeer", uid);   // resuming needs them to look offline first
        Call("Plugin.SendPairs");
        Call("Plugin.Save");
    }

    public void RemovePair(string uid)
    {
        if (!CanEditPairs || PairOf(uid) is not { } pair || PairList is not { } list) return;
        // what you said no to stays, for when they're an auto pair next (0.1.1933)
        if (Has("Plugin.LeaveRefusals")) Call("Plugin.LeaveRefusals", pair);
        list.Remove(pair);
        ForgetOnce(uid);
        AutoUids?.Remove(uid);
        Call("Plugin.ForgetPeer", uid);
        // still an auto pair: back right away
        if (ConfigValue("Settings.AutoPair") is true && Has("Plugin.autoPairSaid") && Get("Plugin.autoPairSaid") is HashSet<string> said && said.Contains(uid))
        {
            AutoUids?.Add(uid);
            Set("Plugin.hereAt", default(DateTime));
            Set("Plugin.hereSentAt", default(DateTime));
        }
        Call("Plugin.SendPairs");
        Call("Plugin.Save");
    }

    public void SetPairNote(string uid, string note)
    {
        if (!CanEditPairs || PairOf(uid) is not { } pair) return;
        SetField(pair, "SyncPair.Note", note.Length > 40 ? note[..40] : note);
        Call("Plugin.Save");
    }

    public void SetPairChoices(string uid, PairChoices choices)
    {
        if (!CanEditPairs || PairOf(uid) is not { } pair) return;
        // unticking hands tells them for a while
        if (Field(pair, "SyncPair.HandsOk") is true && !choices.Hands && Get("Plugin.handsUnticked") is IDictionary unticked)
            unticked[uid] = DateTime.UtcNow;
        SetChoices(pair, "SyncPair", choices);
        NoLeashOrCarry(pair, "SyncPair", choices);
        Call("Plugin.Save");
    }

    /// <summary>a yes that only counted for now</summary>
    private void ForgetOnce(string uid)
    {
        if (Has("Plugin.onceKept") && Get("Plugin.onceKept") is IDictionary kept) kept.Remove(uid);
    }

    /// <summary>their yes to the 18+ ways goes with both</summary>
    private void NoLeashOrCarry(object o, string owner, PairChoices c)
    {
        if (!c.Leash && !c.Carry && Has(owner + ".LewdOk")) SetField(o, owner + ".LewdOk", false);
    }

    public void SetAutoPaused(string ident, string name, bool paused)
    {
        if (!CanEditPairs || Call("Plugin.AutoPrefMake", ident, name) is not { } pref) return;
        SetField(pref, "AutoPairPref.Paused", paused);
        if (paused)
            foreach (var uid in AutoUids?.ToArray() ?? Array.Empty<string>())
                if (Call("Plugin.AutoOnly", uid) is true && Field(Peer(uid), "PeerInfo.Ident") as string == ident) Call("Plugin.ForgetPeer", uid);
        Set("Plugin.autoAskedAt", default(DateTime));   // tells the server right away
        Call("Plugin.Save");
    }

    public void SetAutoChoices(string ident, string name, PairChoices choices)
    {
        if (!CanEditPairs || Call("Plugin.AutoPrefMake", ident, name) is not { } pref) return;
        // the ones you changed are yours, the rest follow your defaults (0.1.1933, ConsentRules.cs)
        var own = Has("AutoPairPref.Own") ? Math.Max(Field(pref, "AutoPairPref.Own") as int? ?? 0, 0) : 0;
        var before = ChoiceFields.Select(f => Field(pref, "AutoPairPref." + f) is true).ToArray();
        SetChoices(pref, "AutoPairPref", choices);
        for (var i = 0; i < ChoiceFields.Length; i++)
            if (Field(pref, "AutoPairPref." + ChoiceFields[i]) is true != before[i]) own |= 1 << i;
        if (Has("AutoPairPref.Own")) SetField(pref, "AutoPairPref.Own", own);
        NoLeashOrCarry(pref, "AutoPairPref", choices);
        Call("Plugin.Save");
    }

    public void AutoUseDefaults(string ident)
    {
        if (!CanEditPairs || PrefList is not { } prefs) return;
        foreach (var p in Items(prefs))
            if (Field(p, "AutoPairPref.Ident") as string == ident) prefs.Remove(p);
        Set("Plugin.autoAskedAt", default(DateTime));
        Call("Plugin.Save");
    }
}
