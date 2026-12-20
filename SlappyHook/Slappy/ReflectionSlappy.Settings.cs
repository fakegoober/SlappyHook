using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SlappyHook.Slappy;

// the settings pages. each call does what slappy's own control does
public sealed partial class ReflectionSlappy
{
    private object? SettingsWin => Get("Plugin.settingsWindow");

    private static object? PropOf(object? o, string name)
    {
        if (o == null) return null;
        try { return o.GetType().GetProperty(name, All)?.GetValue(o) ?? o.GetType().GetField(name, All)?.GetValue(o); }
        catch { return null; }
    }

    public void RunSlappy(string args) => Command(args);

    public void SetChatMuted(bool muted)
    {
        Set("Plugin.ChatQuiet", muted);
        WriteSetting("Settings.ChatMuted", muted);
    }

    public void SetSync(bool on)
    {
        SetSetting("SyncEnabled", on, main: true);
        if (!on) Call("Plugin.StopSync");
    }

    public void SetAutoPair(bool on)
    {
        SetSetting("AutoPair", on, main: true);
        Call("Plugin.SayAutoOff");
    }

    private IReadOnlyList<string> lastFound = new List<string>();

    /// <summary>slappy only looks while auto pair is on, so off gives the last answer</summary>
    public IReadOnlyList<string> SyncPluginsFound()
    {
        if (ConfigValue("Settings.AutoPair") is false) return lastFound;
        return lastFound = Items(Get("Plugin.autoFound")).OfType<string>().Distinct().ToList();
    }

    public string? SyncCode
    {
        get
        {
            var uid = Get("Plugin.syncUid") as string;
            if (string.IsNullOrEmpty(uid)) return null;
            return uid.Length == 10 ? uid[..5] + "-" + uid[5..] : uid;
        }
    }

    public string SyncProblem => Get("Plugin.syncProblem") as string ?? string.Empty;
    public string HookProblem => Get("Plugin.hookProblem") as string ?? string.Empty;
    public string WalkProblem => Get("Plugin.walkProblem") as string ?? string.Empty;

    public string KeyLabel(int combo) => Call("Plugin.ComboLabel", combo) as string ?? (combo == 0 ? "Not set" : combo.ToString());

    /// <summary>
    /// slappy 0.1.1518 and up stops waiting for a key when its own keybind window is closed, and we keep
    /// that closed. so ask again every frame until it's set or cancelled
    /// </summary>
    private int captureWhich;

    public int CapturingKey
    {
        get
        {
            var now = Get<int>("Plugin.CapturingKey");
            if (now == 0 && captureWhich != 0)
            {
                Set("Plugin.CapturingKey", captureWhich);
                now = captureWhich;
            }
            return now;
        }
    }

    public int CaptureSoFar => Field(SettingsWin, "SettingsWindow.capturingSoFar") as int? ?? 0;

    public void StartCapture(int which)
    {
        // letting go of a mouse button you just set isn't a click
        CaptureRefused = Get("Plugin.CaptureMouseGuard") is int guard && guard > 0;
        if (CaptureRefused) return;
        SetField(SettingsWin, "SettingsWindow.capturingSoFar", 0);
        Set("Plugin.CapturingKey", which);
        captureWhich = which;
    }

    public bool CaptureRefused { get; private set; }

    public void CaptureGuardTick()
    {
        if (CapturingKey != 0 || Get("Plugin.CaptureMouseGuard") is not int guard || guard <= 0) return;
        Call("Plugin.CaptureGuardTick");
    }

    public void CancelCapture()
    {
        captureWhich = 0;
        Set("Plugin.CapturingKey", 0);
        SetField(SettingsWin, "SettingsWindow.capturingSoFar", 0);
    }

    public void CaptureTick()
    {
        if (CapturingKey == 0 || SettingsWin is not { } w) return;
        var frame = Dalamud.Bindings.ImGui.ImGui.GetFrameCount();
        if (Field(w, "SettingsWindow.keysDrawnFrame") as int? == frame) return;   // slappy's own popup caught it this frame
        SetField(w, "SettingsWindow.keysDrawnFrame", frame);
        Call("Plugin.CaptureGuardTick");
        CallOn(w, "SettingsWindow.CaptureKey", new[] { MainConfig });
        // a key was set, or esc
        if (Get<int>("Plugin.CapturingKey") == 0) captureWhich = 0;
    }

    private List<Job>? jobs;

    public IReadOnlyList<Job> Jobs()
    {
        if (jobs is { Count: > 0 }) return jobs;
        var list = new List<Job>();
        foreach (var j in Items(Call("Plugin.KeyJobs")))
            list.Add(new Job(Field(j, "Tuple.Item1") as uint? ?? 0, Field(j, "Tuple.Item2") as string ?? "", Field(j, "Tuple.Item3") as string ?? ""));
        return jobs = list;
    }

    private object? ToyLinkNow => Get("Plugin.toyLink");

    public ToyState Toys()
    {
        var link = ToyLinkNow;
        if (link == null) return new ToyState(false, false, "", Array.Empty<Toy>());
        var connected = PropOf(link, "Connected") is true;
        var toys = new List<Toy>();
        if (Field(link, "ToyLink.Devices") is IEnumerable devices)
            foreach (var d in devices.Cast<object?>())
                toys.Add(new Toy(PropOf(d, "Name") as string ?? "", PropOf(d, "Shown") as string ?? "", PropOf(d, "Motors") as int? ?? 0,
                    PropOf(d, "Strokes") is true, PropOf(d, "LevelMotors") is true, PropOf(d, "OtherMotors") is true));
        return new ToyState(true, connected, Field(link, "ToyLink.Status") as string ?? "", toys);
    }

    public void SetToysOn(bool on)
    {
        SetSetting("ToysOn", on, main: true);
        if (!on) Call("Plugin.StopToys");
    }

    public void FindToys()
    {
        if (ToyLinkNow is { } l) CallOn(l, "ToyLink.Scan", Array.Empty<object?>());
    }

    public void BuzzOnce()
    {
        if (ToyLinkNow is not { } l) return;
        // 0.1.1610 put a channel first (ToyLink.cs:90), slappy's own Test button uses its Test
        var args = Member("ToyLink.Pulse") is System.Reflection.MethodInfo m && m.GetParameters() is { Length: > 0 } ps && ps[0].ParameterType.IsEnum
            ? new object?[] { Enum.Parse(ps[0].ParameterType, "Test"), 1f, 0.5, 0.5 }
            : new object?[] { 1f, 0.5, 0.5 };
        CallOn(l, "ToyLink.Pulse", args);
    }

    public void StopAllToys() => Call("Plugin.ToysPanic", "the Stop button");

    public void SetToyOn(string name, bool on)
    {
        if (GetSetting("ToysDevicesOff", main: true) is not HashSet<string> off) return;
        if (on) off.Remove(name); else off.Add(name);
        Call("Plugin.Save");
        if (ToyLinkNow is { } l) CallOn(l, "ToyLink.SetDevicesOff", new object?[] { off });
    }

    public bool ToyRoutesHere => Has("Settings.ToysRoutes") && Has("ToyRoute.Impacts") && Has("ToyRoute.Remote") && Has("ToyRoute.Strokes") && Has("ToyLink.SetRoutes");

    public ToyRoutes? ToyRouteOf(string name)
    {
        if (!ToyRoutesHere || ConfigValue("Settings.ToysRoutes") is not IDictionary all) return null;
        // none kept: all of it (ToyLink.cs:340)
        if (!all.Contains(name) || all[name] is not { } r) return new ToyRoutes(true, true, true, true, true);
        return new ToyRoutes(Field(r, "ToyRoute.Impacts") is true, Field(r, "ToyRoute.Depth") is true, Field(r, "ToyRoute.Slaps") is true,
            Field(r, "ToyRoute.Remote") is true, Field(r, "ToyRoute.Strokes") is true);
    }

    public void SetToyRoute(string name, ToyRoutes route)
    {
        if (!ToyRoutesHere || ConfigValue("Settings.ToysRoutes") is not IDictionary all || OwnerType("ToyRoute") is not { } type) return;
        try
        {
            var r = all.Contains(name) && all[name] is { } kept ? kept : Activator.CreateInstance(type)!;
            SetField(r, "ToyRoute.Impacts", route.Impacts);
            SetField(r, "ToyRoute.Depth", route.Depth);
            SetField(r, "ToyRoute.Slaps", route.Slaps);
            SetField(r, "ToyRoute.Remote", route.Remote);
            SetField(r, "ToyRoute.Strokes", route.Strokes);
            all[name] = r;
            if (ToyLinkNow is { } l) CallOn(l, "ToyLink.SetRoutes", new object?[] { all });
            Call("Plugin.Save");
        }
        catch (Exception e)
        {
            Fail("Settings.ToysRoutes", e);
        }
    }

    public string DefaultToysUrl => Get("Plugin.DefaultToysUrl") as string ?? "ws://127.0.0.1:12345";

    public void ResetStats() => Call("Plugin.ResetStats");

    private int penisMode = -1, penisModeFrame = -1;

    public int PenisMode
    {
        get
        {
            var frame = Dalamud.Bindings.ImGui.ImGui.GetFrameCount();
            if (frame == penisModeFrame) return penisMode;
            penisModeFrame = frame;
            var me = Me;
            if (me == 0) return penisMode = -1;
            Call("Plugin.RequestSkin", me);
            return penisMode = Call("Plugin.PenisModeOf", me) as int? ?? -1;
        }
    }

    public int FluidPicking
    {
        get => Has("Plugin.fluidPicking") ? Get<int>("Plugin.fluidPicking") : 0;
        set { if (Has("Plugin.fluidPicking")) Set("Plugin.fluidPicking", value); }
    }

    public void DrawFluidSpots()
    {
        if (Has("Plugin.DrawFluidSpots")) Call("Plugin.DrawFluidSpots");
    }

    public bool TipPicking => Get<bool>("Plugin.penisTipPicking");
    public void ToggleTipPicking() => Set("Plugin.penisTipPicking", !TipPicking);
    public void PenisSettingsShown() => Set("Plugin.penisSettingsSeenAt", Environment.TickCount64);
    public Vector3 DefaultPenisTip => Get("Settings.DefaultPenisTip") as Vector3? ?? Vector3.Zero;

    public int CumKept => Get<int>("Plugin.KeptCount");
    public void CleanUpCum() => Call("Plugin.CleanUpCum");

    public int TestToyInto => Get("Plugin.dpsPropInto") as int? ?? -1;

    public (Vector3 Move, Vector3 Turn) TestToyPosition(int place) =>
        ((Call("Plugin.DpsPropOffset", place) as Vector3? ?? Vector3.Zero) * 100f, Call("Plugin.DpsPropAngles", place) as Vector3? ?? Vector3.Zero);

    public void SetTestToyPosition(int place, Vector3 move, Vector3 turn)
    {
        Call("Plugin.SetDpsPropOffset", place, move / 100f, turn);
        Call("Plugin.Save");
    }

    public IReadOnlyList<Person> PoseCharacters()
    {
        var list = new List<Person>();
        foreach (var a in Items(Call("Plugin.DpsPoseActors")))
            list.Add(new Person(Field(a, "Tuple.Item1") as nint? ?? 0, Field(a, "Tuple.Item2") as string ?? "Someone"));
        return list;
    }

    public IReadOnlyList<PosePair> Poses()
    {
        var list = new List<PosePair>();
        var i = 0;
        foreach (var p in Items(Get("Plugin.dpsPose")))
        {
            var giver = Field(p, "Tuple.Item1") as nint? ?? 0;
            var receiver = Field(p, "Tuple.Item2") as nint? ?? 0;
            var place = Field(p, "Tuple.Item3") as int? ?? 0;
            list.Add(new PosePair(i++, giver, receiver, place, Call("Plugin.DpsInsideNow", giver, receiver, place) as float?, PoseKindOf(giver, receiver, place)));
        }
        return list;
    }

    public void AddPose(nint giver, nint receiver, int place)
    {
        // slappy's DpsPoseAdd keeps an old kind: a stroke would go on fingering, a mouth on licking
        if (place is 3 or 4 && Has("Plugin.DpsPoseAddHand"))
        {
            Call("Plugin.DpsPoseAddHand", receiver, giver, place - 3, 0);
            return;
        }
        if (place == 2 && Get("Plugin.dpsPoseKinds") is IDictionary kinds)
            try { kinds.Remove((giver, receiver, 2)); } catch (Exception e) { Fail("Plugin.dpsPoseKinds", e); }
        Call("Plugin.DpsPoseAdd", giver, receiver, place);
    }

    public void RemovePose(int index)
    {
        if (Get("Plugin.dpsPose") is IList list && index >= 0 && index < list.Count)
            try { list.RemoveAt(index); } catch (Exception e) { Fail("Plugin.dpsPose", e); }
    }

    public void ClearPoses()
    {
        if (Get("Plugin.dpsPose") is IList list)
            try { list.Clear(); } catch (Exception e) { Fail("Plugin.dpsPose", e); }
    }

    public void PoseTarget(nint actor) => Call("Plugin.DpsPoseTarget", actor);

    public nint PoseEditing => SceneMode ? Get("Plugin.gposeEditing") as nint? ?? 0 : 0;

    public void SetPoseEditing(nint actor) => Call("Plugin.GposeEditActor", actor);

    public void PoseUseMine(nint actor)
    {
        if (actor == 0 || Get("Plugin.gposeSettings") is not IDictionary dict) return;
        try
        {
            if (Call("Plugin.CopyOfMySettings") is { } copy) dict[actor] = copy;
            Call("Plugin.RebuildStyle", actor);
        }
        catch (Exception e) { Fail("Plugin.gposeSettings", e); }
    }

    public void FollowPoseTarget() => Call("Plugin.FollowGposeTarget");

    /// <summary>slappy rebuilds that character's look after a change, so do the same</summary>
    private void AfterEditingWrite(bool main)
    {
        if (main || !SceneMode) return;
        if (Get("Plugin.gposeEditing") is nint a && a != 0) Call("Plugin.RebuildStyle", a);
    }

    public IReadOnlyList<PoseLeash> PoseLeashes()
    {
        var list = new List<PoseLeash>();
        var i = 0;
        foreach (var p in Items(Get("Plugin.poseLeashes")))
        {
            var line = Field(p, "Tuple.Item2");
            // balloons are in the balloon window. the index stays slappy's
            if (Field(line, "LeashLine.Balloon") is true) { i++; continue; }
            list.Add(new PoseLeash(i++, Field(p, "Tuple.Item1") as nint? ?? 0, Field(line, "LeashLine.Actor") as nint? ?? 0,
                Field(line, "LeashLine.Side") as int? ?? 0, Field(line, "LeashLine.Length") as float? ?? 1f,
                LookOf(Field(line, "LeashLine.Skin") as string ?? "classic"), Field(line, "LeashLine.SpotRest") != null));
        }
        return list;
    }

    private object? PoseLine(PoseLeash leash) =>
        Get("Plugin.poseLeashes") is IList list && leash.Index < list.Count ? Field(list[leash.Index], "Tuple.Item2") : null;

    public void AddPoseLeash(nint holder, nint leashed, int side, LeashLook look)
    {
        Call("Plugin.PoseLeashAdd", holder, leashed, side, SkinOf(look) ?? "classic");
        // slappy keeps the line between the same two, so a balloon there stays one. a leash was asked for (as GposeLeashAdd, GposeActions.cs:118)
        foreach (var p in Items(Get("Plugin.poseLeashes")))
            if (Field(p, "Tuple.Item1") as nint? == holder && Field(p, "Tuple.Item2") is { } line && Field(line, "LeashLine.Actor") as nint? == leashed &&
                Field(line, "LeashLine.Balloon") is true)
                SetField(line, "LeashLine.Balloon", false);
    }

    /// <summary>slappy's way: added again between the same two, it keeps its length (LeashGPose.cs:22)</summary>
    public void SetPoseLeashLook(PoseLeash leash, LeashLook look) => AddPoseLeash(leash.Holder, leash.Leashed, leash.Side, look);

    public void RemovePoseLeash(PoseLeash leash)
    {
        if (Get("Plugin.poseLeashes") is not IList list || leash.Index >= list.Count) return;
        try { list.RemoveAt(leash.Index); } catch (Exception e) { Fail("Plugin.poseLeashes", e); }
        Call("Plugin.PoseLeashesChanged");
    }

    public void SetPoseLeashSide(PoseLeash leash, int side)
    {
        SetField(PoseLine(leash), "LeashLine.Side", side);
        Call("Plugin.PoseLeashesChanged");
    }

    public void ClipBackPoseLeash(PoseLeash leash)
    {
        var line = PoseLine(leash);
        SetField(line, "LeashLine.SpotRest", null);
        SetField(line, "LeashLine.SpotOut", 0f);
    }

    public void SetPoseLeashLength(PoseLeash leash, float length) =>
        SetField(PoseLine(leash), "LeashLine.Length", Math.Clamp(length, 0.1f, 1f));

    public SettingsAsk TakeSettingsAsk()
    {
        var w = Get("Plugin.optionsWindow");
        if (w == null) return SettingsAsk.None;
        var ask = Field(w, "OptionsWindow.selectDps") is true ? SettingsAsk.Dps
            : Field(w, "OptionsWindow.selectKeys") is true ? SettingsAsk.Keys
            : Field(w, "OptionsWindow.selectGeneral") is true ? SettingsAsk.General : SettingsAsk.None;
        foreach (var f in new[] { "OptionsWindow.selectDps", "OptionsWindow.selectKeys", "OptionsWindow.selectGeneral" }) SetField(w, f, false);
        return ask;
    }
}
