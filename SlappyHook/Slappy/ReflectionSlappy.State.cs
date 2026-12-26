using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace SlappyHook.Slappy;

public sealed partial class ReflectionSlappy
{
    public IReadOnlyList<NowRow> Now()
    {
        var rows = new List<NowRow>();
        if (inst == null) return rows;
        var me = selfAddress();
        try
        {
            AddHands(rows);
            AddHeldBy(rows, me);
            var kiss = new object?[] { (nint)0 };
            if (Member("Plugin.KissingNow") is System.Reflection.MethodInfo kissingNow && kissingNow.Invoke(inst, kiss) is true && kiss[0] is nint kissed)
                rows.Add(new NowRow { Kind = NowKind.Kiss, Who = PersonOf(kissed), Asking = KissAsking(kissed) });
            if (Get<bool>("Plugin.kissMode")) rows.Add(new NowRow { Kind = NowKind.KissMode });
            if (Get<nint>("Plugin.hugOn") is var hug and not 0) rows.Add(new NowRow { Kind = NowKind.Hug, Who = PersonOf(hug) });
            foreach (var c in Items(Get("Plugin.carries")))
            {
                var target = Field(c, "CarryOne.Target") as nint? ?? 0;
                var name = Field(c, "CarryOne.Name") as string;
                rows.Add(new NowRow
                {
                    Kind = NowKind.Carry, Who = new Person(target, string.IsNullOrEmpty(name) ? NameOf(target) : name), Handle = c,
                    Slot = Field(c, "CarryOne.Slot") as int? ?? -1, Asking = Field(c, "CarryOne.On") is false,
                });
            }
            if (Get<nint>("Plugin.carriedByOwner") is var carrier and not 0)
                rows.Add(new NowRow { Kind = NowKind.CarriedBy, Who = PersonOf(carrier) });
            var lines = Items(Get("Plugin.leashLines")).ToList();
            foreach (var l in lines)
            {
                var actor = Field(l, "LeashLine.Actor") as nint? ?? 0;
                rows.Add(new NowRow
                {
                    Kind = Field(l, "LeashLine.Balloon") is true ? NowKind.Balloon : NowKind.Leash,
                    Who = PersonOf(actor),
                    Side = Field(l, "LeashLine.Side") as int? ?? -1,
                    Slot = Field(l, "LeashLine.Slot") as int? ?? -1,
                    Asking = Call("Plugin.LeashAcceptedBy", actor) is false,
                    Handle = l,
                });
            }
            if (lines.Count == 0 && Get<bool>("Plugin.leashCarry")) rows.Add(new NowRow { Kind = NowKind.LeashInHand });
            AddOnLeash(rows, me);
            if (Get<bool>("Plugin.fightOn")) rows.Add(new NowRow { Kind = NowKind.Fight });
            if (Get<bool>("Plugin.phoneUp")) rows.Add(new NowRow { Kind = NowKind.Phone });
            AddProps(rows);
            AddNameStatus(rows);
            AddAnimation(rows);
            AddTailDrag(rows);
            AddRemoteToy(rows);
            var dangle = ConfigValue("Settings.DangleParts") as int? ?? 0;
            if ((dangle & LooseAll) != 0) rows.Add(new NowRow { Kind = NowKind.Dangle, Part = DangleParts(dangle) });
            if (Get("Plugin.cumGroupActors") is nint[] group)
                foreach (var a in group.Where(a => a != 0 && a != me))
                    rows.Add(new NowRow { Kind = NowKind.Grouped, Who = PersonOf(a) });
            AddDps(rows, me);
        }
        catch (Exception e)
        {
            Fail("Now", e);
        }
        return rows;
    }

    private int LooseAll => Get("Plugin.LooseAll") as int? ?? LooseAllFallback;

    private static readonly (int Bit, string Name)[] LooseNames =
    {
        (1, "arms"), (128, "hands"), (256, "fingers"), (2, "legs"), (512, "feet"), (8, "torso"), (16, "hips"),
        (64, "head"), (32, "penis"), (1024, "tail"),
    };

    private static string DangleParts(int bits) => string.Join(", ", LooseNames.Where(x => (bits & x.Bit) != 0).Select(x => x.Name));

    private void AddHands(List<NowRow> rows)
    {
        if (Get("Plugin.hands") is not Array hands) return;
        var zones = Get("ZoneDef.All") as Array;
        var holds = new List<(int Side, nint Actor)>();
        foreach (var h in Items(hands))
        {
            if (Field(h, "HandHold.Releasing") is true) continue;
            var zone = Field(h, "HandHold.Zone") as int? ?? -1;
            if (zones == null || zone < 0 || zone >= zones.Length) continue;
            var def = zones.GetValue(zone);
            var kind = Prop(def, "ZoneDef.Kind")?.ToString();
            var zoneName = Prop(def, "ZoneDef.Name") as string ?? "body";
            var side = Field(h, "HandHold.Side") as int? ?? 0;
            var actor = Field(h, "HandHold.Actor") as nint? ?? 0;
            if (Field(h, "HandHold.Leash") is true)
                rows.Add(new NowRow { Kind = NowKind.Grab, Who = PersonOf(actor), Side = side, Part = "leash", Handle = new[] { side } });
            else if (kind == "Hand")
                holds.Add((side, actor));
            else
            {
                var part = Field(h, "HandHold.Finger") is true ? "pussy" : zoneName.ToLowerInvariant().Replace("anus", "ass");
                rows.Add(new NowRow { Kind = NowKind.Grab, Who = PersonOf(actor), Side = side, Part = part, Handle = new[] { side } });
            }
        }
        foreach (var g in holds.GroupBy(x => x.Actor))
        {
            var sides = g.Select(x => x.Side).OrderBy(x => x).ToArray();
            rows.Insert(0, new NowRow
            {
                Kind = NowKind.Hold, Who = PersonOf(g.Key), Side = sides[0], BothHands = sides.Length > 1, Handle = sides,
                Asking = Call("Plugin.RemoteFor", g.Key) != null && Call("Plugin.HandsAgreedWith", g.Key) is false,
            });
        }
    }

    private object? Prop(object? o, string key)
    {
        if (o == null || Member(key) is not System.Reflection.PropertyInfo p) return null;
        try { return p.GetValue(o); }
        catch (Exception e) { Fail(key, e); return null; }
    }

    private IEnumerable<object> Remotes()
    {
        if (Get("Plugin.remotes") is not System.Collections.IDictionary d) yield break;
        foreach (var r in Items(d.Values))
            if (Field(r, "RemotePlayer.Owner") is nint owner && owner != 0) yield return r;
    }

    private void AddHeldBy(List<NowRow> rows, nint me)
    {
        if (me == 0 || !Has("Plugin.HoldsMyHandOnly")) return;
        foreach (var r in Remotes())
            if (Call("Plugin.HoldsMyHandOnly", r, me) is true)
                rows.Add(new NowRow { Kind = NowKind.HeldBy, Who = PersonOf((nint)Field(r, "RemotePlayer.Owner")!) });
    }

    private void AddOnLeash(List<NowRow> rows, nint me)
    {
        if (me == 0) return;
        foreach (var r in Remotes())
        {
            foreach (var l in Items(Field(r, "RemotePlayer.LeashLines")))
            {
                if (Field(l, "LeashLine.Actor") as nint? != me) continue;
                rows.Add(new NowRow
                {
                    Kind = Field(l, "LeashLine.Balloon") is true ? NowKind.Floating : NowKind.OnLeash,
                    Who = PersonOf((nint)Field(r, "RemotePlayer.Owner")!),
                    Handle = Field(r, "RemotePlayer.Uid") as string,
                });
                break;
            }
        }
    }

    private static DpsLetter? LetterOf(int which) => which switch
    {
        0 => DpsLetter.P, 1 => DpsLetter.A, 2 => DpsLetter.M, 3 => DpsLetter.L, 4 => DpsLetter.R, 5 => DpsLetter.T, _ => null,
    };

    private static int WhichOf(DpsLetter l) => l switch
    {
        DpsLetter.P => 0, DpsLetter.A => 1, DpsLetter.M => 2, DpsLetter.L => 3, DpsLetter.R => 4, _ => 5,
    };

    private void AddDps(List<NowRow> rows, nint me)
    {
        if (me == 0) return;
        var oral = Items(Get("Plugin.oralNow")).ToList();
        foreach (var d in Items(Get("Plugin.dpsNow")))
        {
            var from = Field(d, "Tuple.Item1") as nint? ?? 0;
            var on = Field(d, "Tuple.Item2") as nint? ?? 0;
            var which = Field(d, "Tuple.Item3") as int? ?? -1;
            if ((from != me && on != me) || LetterOf(which) is not { } letter) continue;
            var self = from == on;
            // p and a are done by the penis's owner, the rest by the part's owner
            var penetration = letter is DpsLetter.P or DpsLetter.A;
            var giving = penetration ? from == me : on == me;
            var other = from == me ? on : from;
            var licks = false;
            (nint Owner, int Kind)? rate = null;
            if (letter == DpsLetter.M)
            {
                var found = oral.FirstOrDefault(o => Field(o, "Tuple.Item1") as nint? == from && Field(o, "Tuple.Item2") as nint? == on);
                licks = found != null ? Field(found, "Tuple.Item3") is true : Call("Plugin.OralLicked", from, on, which) is true;
                // a mouth moves at its owner's speed
                if (found != null) rate = (on, licks ? 3 : 2);
            }
            else if (letter is DpsLetter.L or DpsLetter.R) rate = (on, which - 3);
            var fingers = letter is DpsLetter.L or DpsLetter.R && Call("Plugin.FingeringNow", from, on, which) is true;
            var ass = Has("Plugin.DpsAnal") && Call("Plugin.DpsAnal", from, on, which) is true;
            var pat = letter is DpsLetter.L or DpsLetter.R && !fingers && !ass && HandPats(from, on, which - 3, me);
            rows.Add(new NowRow
            {
                Kind = NowKind.Dps,
                Who = self ? null : PersonOf(other),
                Side = letter == DpsLetter.R ? 1 : letter == DpsLetter.L ? 0 : -1,
                Dps = new DpsRun(letter, giving, self, licks, fingers, ass, pat),
                Handle = (from, on, which),
                RateHandle = rate,
            });
        }
        if (Get<bool>("Plugin.dpsPropOn"))
        {
            var place = Get("Plugin.dpsPropShown") as int? ?? -1;
            var part = place switch
            {
                0 => "Pussy", 1 => "Ass", 2 => "mouth", 3 => "left hand", 4 => "right hand", 5 => "hands", _ => null,
            };
            if (part != null) rows.Add(new NowRow { Kind = NowKind.TestToy, Part = part });
        }
        // yours shows no name
        if (GrabbingTits && Get("Plugin.grabTitsOf") is nint tits and not 0)
            rows.Add(new NowRow { Kind = NowKind.GrabTits, Who = tits == selfAddress() || tits == (Self?.Actor ?? 0) ? null : PersonOf(tits) });
    }

    /// <summary>the hand on that penis taps it now. yours, or a pair's as they sent it</summary>
    private bool HandPats(nint penisOwner, nint handOwner, int side, nint me)
    {
        if (!Has("HandHold.Pat")) return false;
        var hands = handOwner == me ? Items(Get("Plugin.hands")) : Items(Field(Call("Plugin.RemoteFor", handOwner), "RemotePlayer.Hands"));
        return hands.Any(h => Field(h, "HandHold.Side") as int? == side && Field(h, "HandHold.Actor") as nint? == penisOwner &&
                              Field(h, "HandHold.Releasing") is not true && Field(h, "HandHold.Pat") is true);
    }

    public bool CanEnd(NowRow row, out string? why)
    {
        why = null;
        switch (row.Kind)
        {
            case NowKind.Anim when row.Handle is not true:
                why = Ui.Words.AnimOthersPart;
                return false;
            case NowKind.HeldBy:
                why = $"Only {row.Who?.First ?? "they"} can let go.";
                return false;
            case NowKind.CarriedBy:
                // without these, /slappy carry would pick up your target instead
                if (Has("Plugin.carryDenied") && Has("Plugin.carryOnce") && Has("RemotePlayer.Uid")) return true;
                var t = Target;
                if (t == null || t.Actor == row.Who?.Actor) return true;
                why = "Clear your target first.";
                return false;
            case NowKind.Grouped:
                if (Target?.Actor == row.Who?.Actor) return true;
                why = $"Target {row.Who?.First ?? "them"} first.";
                return false;
            default:
                return true;
        }
    }

    public void End(NowRow row)
    {
        if (!CanEnd(row, out _) || EndProps(row)) return;
        switch (row.Kind)
        {
            case NowKind.Hold:
            case NowKind.Grab:
                foreach (var side in row.Handle as int[] ?? Array.Empty<int>()) Call("Plugin.EndHandFromUi", side);
                break;
            case NowKind.Kiss: Call("Plugin.EndKissFromUi"); break;
            case NowKind.KissMode: Command("kiss"); break;
            case NowKind.Hug: Call("Plugin.HugRelease"); break;
            case NowKind.Carry: if (row.Handle != null) Call("Plugin.CarryStopOne", row.Handle, string.Empty); break;
            case NowKind.CarriedBy:
                if (!GetDown()) Command("carry");
                break;
            case NowKind.Leash:
            case NowKind.Balloon:
                // off and away, also while asking
                if (row.Handle != null) Call("Plugin.TakeLeashOff", row.Handle, false);
                break;
            case NowKind.LeashInHand:
                Call("Plugin.HideMyLeashNow");
                Set("Plugin.leashCarry", false);
                break;
            case NowKind.OnLeash:
            case NowKind.Floating:
                // without these, /slappy unleash frees you from everyone
                if (row.Handle is not string uid || !SlipOff(uid)) Command("unleash");
                break;
            case NowKind.Fight: Command("fight leave"); break;
            case NowKind.Phone: Call("Plugin.PutPhoneAway"); break;
            case NowKind.NameStatus: SetNameStatus(0); break;
            case NowKind.Dangle: WriteSetting("Settings.DangleParts", 0); break;
            case NowKind.Grouped: Command("group"); break;
            case NowKind.Dps:
                if (row.Handle is (nint from, nint on, int which)) Call("Plugin.DpsEnd", from, on, which);
                break;
            case NowKind.TestToy: Set("Plugin.dpsPropOn", false); break;
            case NowKind.RemoteToy: RemoteToyStop(); break;
            case NowKind.RemoteToyOnMe: if (row.Handle is string owner) Call("Plugin.RemoteToyEndFor", owner); break;
            case NowKind.TailDrag: Call("Plugin.TailDragStop", "let go of their tail."); break;
            case NowKind.GrabTits: if (GrabbingTits) ToggleGrabTits(); break;
        }
    }

    /// <summary>ends more than /slappy stop does: phone, dangle and fight too</summary>
    public void StopAll()
    {
        var window = Get("Plugin.settingsWindow");
        if (window != null && Has("SettingsWindow.StopAll"))
            CallOn(window, "SettingsWindow.StopAll", Array.Empty<object?>());
        else
            Command("stop");
        // older slappy leaves the hand sign and the idle face on. newer ones keep them only when set to
        if (ConfigValue("Settings.PreserveSign") is not true) LowerSign();
        StopDuo();   // slappy leaves a pair emote on with Keep sign
        if (ConfigValue("Settings.PreserveEmotion") is not true) StopIdleFace();
        SetNameStatus(0);   // slappy leaves it on
    }

    /// <summary>hands down, the sign's own position put back</summary>
    public void LowerSign()
    {
        if (!HasSigns || Sign() is not { Kind: not 0 } s) return;
        ResetSignEdit(s.Kind);
        SetSign(s with { Kind = 0, Height = 0, Width = 0, Reach = 0, Tilt = 0 });
    }

    /// <summary>no idle face, its settings back to slappy's defaults</summary>
    public void StopIdleFace()
    {
        var face = ConfigValue("Settings.IdleFace") as int? ?? 0;
        var mouth = ConfigValue("Settings.IdleFaceMouth") as int? ?? 0;
        if (face == 0 && mouth == 0) return;
        beforeSaved = null;
        PickDrool(-1);
        SetSetting("IdleFace", 0, main: true);
        if (ConfigValue("Settings.PreserveEmotion") is true) SetSetting("PreserveEmotion", false, main: true);
        if (mouth != 0) SetSetting("IdleFaceMouth", 0, main: true);
        foreach (var field in new[] { "IdleFaceCombine", "IdleFaceStrength", "IdleFaceLinked", "IdleMouthStrength", "IdleCheekStrength", "IdleFaceTongueLift", "IdleFaceTongueSide", "IdleFaceTongue", "IdleFaceDrool" })
            if (DefaultSetting(field) is { } v) SetSetting(field, v, main: true);
    }

    public bool IsLit(SlappyAction action)
    {
        if (inst == null) return false;
        return action switch
        {
            SlappyAction.HoldHands => Call("Plugin.AnyHandHeld") is true,
            SlappyAction.Carry => Items(Get("Plugin.carries")).Any(),
            SlappyAction.Kiss => Get<nint>("Plugin.kissTimedOn") != 0,
            SlappyAction.Hug => Get<nint>("Plugin.hugOn") != 0,
            SlappyAction.Leash => Items(Get("Plugin.leashLines")).Any() || Get<bool>("Plugin.leashCarry"),
            SlappyAction.Fight => Get<bool>("Plugin.fightOn"),
            SlappyAction.Phone => Get<bool>("Plugin.phoneUp"),
            SlappyAction.Dangle => ((ConfigValue("Settings.DangleParts") as int? ?? 0) & LooseAll) != 0,
            SlappyAction.Balloon => Items(Get("Plugin.leashLines")).Any(l => Field(l, "LeashLine.Balloon") is true),
            SlappyAction.Face => FaceOn,
            SlappyAction.Props => AnyProp,
            SlappyAction.Status => NameStatusOn != 0,
            SlappyAction.Signs => Sign() is { Kind: not 0 } || DuoOn,
            _ => false,
        };
    }

    public void Run(SlappyAction action)
    {
        // the leash is 18+
        if (action == SlappyAction.Leash && !Adult()) return;
        switch (action)
        {
            case SlappyAction.HoldHands: Command("hold"); break;
            case SlappyAction.Carry: Command("carry"); break;
            case SlappyAction.Kiss: Command("kiss target"); break;
            case SlappyAction.Hug: Command("hug"); break;
            case SlappyAction.Leash: Command("leash"); break;
            case SlappyAction.Fight: Command("fight"); break;
            case SlappyAction.Phone: Command("phone"); break;
            case SlappyAction.Dangle: Command("dangle"); break;
            case SlappyAction.Face: Command("face"); break;
            case SlappyAction.Signs: Command("signs"); break;
            case SlappyAction.Props: Command("props"); break;
            case SlappyAction.Status: Command("status"); break;
            case SlappyAction.Balloon:
                // with nobody targeted this opens the balloon window, the command doesn't
                if (Has("Plugin.BalloonButton")) Call("Plugin.BalloonButton");
                else Command("balloon");
                break;
        }
    }

    private readonly Dictionary<nint, BodyRead> bodyCache = new();
    private int bodyFrame = -1;

    public BodyRead Body(nint actor)
    {
        if (inst == null || actor == 0) return default;
        var frame = ImGui.GetFrameCount();
        if (frame != bodyFrame) { bodyFrame = frame; bodyCache.Clear(); }
        if (bodyCache.TryGetValue(actor, out var read)) return read;
        // null means not read yet, asking starts it
        var fingered = Call("Plugin.Fingered", actor) as bool?;
        var penis = Call("Plugin.PenisShown", actor) as bool?;
        var licks = Call("Plugin.OralLickOf", actor) is true;
        var shaft = Call("Plugin.DpsChain", actor, null) as bool?;
        var lalafell = Call("Plugin.DrawnLalafell", actor) is true;
        read = new BodyRead(fingered != null, penis, licks, fingered == true, shaft, lalafell);
        bodyCache[actor] = read;
        return read;
    }

    /// <summary>our give/receive as slappy's bot (true) or top</summary>
    public static bool SlappyBottom(DpsLetter letter, bool receive) =>
        letter is DpsLetter.P or DpsLetter.A ? receive : !receive;

    public bool DpsLit(DpsLetter letter, bool receive)
    {
        var which = WhichOf(letter);
        return SlappyBottom(letter, receive) ? Call("Plugin.ReceivingIn", which) is true : Call("Plugin.GivingIn", which) is true;
    }

    private static string CommandWord(DpsLetter l) => l switch
    {
        DpsLetter.P => "pussy", DpsLetter.A => "butthole", DpsLetter.M => "mouth", DpsLetter.L => "lhand",
        DpsLetter.R => "rhand", _ => "tits",
    };

    public void DpsStart(DpsLetter letter, bool receive)
    {
        if (Adult()) Command($"{(SlappyBottom(letter, receive) ? "bot" : "top")} {CommandWord(letter)}");
    }

    /// <summary>asked again at every start</summary>
    private bool Adult() => AdultGuard.Check(Plugin.Objects, this);

    public bool HeartShown => heartReal != null ? heartForcedOurs : Get<bool>("Plugin.heartForced");

    public void ToggleHeart()
    {
        if (heartReal != null) heartForcedOurs = !heartForcedOurs;
        else Command("climax");
    }

    public void Open(SlappyWindow window)
    {
        if (window == SlappyWindow.Settings) { Command("settings"); return; }
        if (window == SlappyWindow.ConfigureHoles) { if (ConfigureHolesWindow is { } holes) holes.IsOpen = true; return; }
        var key = window switch
        {
            SlappyWindow.Dps => "Plugin.dpsWindow",
            SlappyWindow.Carry => "Plugin.carryWindow",
            SlappyWindow.HoldHands => "Plugin.holdHandsWindow",
            SlappyWindow.Leash => "Plugin.leashWindow",
            SlappyWindow.Balloons => "Plugin.balloonWindow",
            SlappyWindow.Dangle => "Plugin.dangleWindow",
            SlappyWindow.Signs => "Plugin.signsWindow",
            SlappyWindow.Props => "Plugin.rpWindow",
            _ => "Plugin.settingsWindow",
        };
        if (Get(key) is Window w) w.IsOpen = true;
    }

    private static readonly Regex OnlinePattern = new(@"^\d[\d,.]* online$", RegexOptions.Compiled);
    private static readonly Regex Seconds = new(@"(\d+)\s*s", RegexOptions.Compiled);

    public SyncInfo Sync()
    {
        var near = Remotes().Count();
        if (!Enabled) return new SyncInfo(SyncState.SlappyOff, null, near, 0, string.Empty);
        if (ConfigValue("Settings.SyncEnabled") is false) return new SyncInfo(SyncState.Off, null, near, 0, string.Empty);
        var raw = Get("Plugin.SyncStatus") as string ?? string.Empty;
        var retry = 0;
        SyncState state;
        if (raw == "Connected") state = SyncState.Connected;
        else if (raw.StartsWith("Connecting", StringComparison.Ordinal) || raw.StartsWith("Waiting", StringComparison.Ordinal)) state = SyncState.Connecting;
        else if (raw.StartsWith("Signing", StringComparison.Ordinal)) state = SyncState.SigningIn;
        else if (raw == "Off") state = SyncState.Off;
        else
        {
            state = SyncState.CantConnect;
            if (Seconds.Match(raw) is { Success: true } m) retry = int.Parse(m.Groups[1].Value);
        }
        string? online = null;
        if (state == SyncState.Connected)
        {
            Call("Plugin.KeepOnlineCount");
            var text = Get("Plugin.onlineText") as string ?? string.Empty;
            if (OnlinePattern.IsMatch(text)) online = text;
        }
        return new SyncInfo(state, online, near, retry, raw);
    }
}
