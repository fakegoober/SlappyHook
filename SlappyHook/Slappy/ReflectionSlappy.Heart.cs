using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Dalamud.Game.ClientState.Objects.Types;

namespace SlappyHook.Slappy;

// the climax heart (ClimaxHeart.cs): slappy's is kept from drawing by holding its "ClimaxUi" off and taking its
// heartForced, and what its drawing also did each frame is done here instead
public sealed partial class ReflectionSlappy
{
    /// <summary>what the heart needs. any missing: slappy's own heart</summary>
    private static readonly string[] HeartMembers =
    {
        "Plugin.heartForced", "Plugin.clock", "Plugin.SelfActor", "Plugin.StrokingYourself", "Plugin.FingeringYourself", "Plugin.GrabbingTits",
        "Plugin.GrabbedTitsNow", "Plugin.SoloSeqOn", "Plugin.DpsSpeedGroup", "Plugin.CumGroupCount", "Plugin.ClimaxOn", "Plugin.cumSource",
        "Plugin.SequenceOn", "Plugin.SequenceWatching", "Plugin.GposeFluid", "Plugin.GposeActorFilled", "Plugin.HeartGposeActor",
        "Plugin.ActorControlOn", "Plugin.TestSequence", "SeqPart.Length", "SeqPart.Mode", "Plugin.seqAt", "Plugin.groupClimaxReadyAt",
        "Plugin.heartCameFor", "Plugin.sequenceWasOn", "Plugin.soloBeats", "Plugin.soloBeatNext", "Plugin.soloAt", "Plugin.holeFilled",
        "Plugin.cleanSyncCount", "Plugin.FaceDrive", "Plugin.GrabTitsHeartT", "Plugin.SoloBuild", "Plugin.SoloLength",
        "Plugin.SoloSeqToCome", "Plugin.climaxAt", "Plugin.KeptCount", "Plugin.CleanUpCum", "Plugin.CumOnMe", "Plugin.GposeActorHasPenis",
        "Plugin.MeHasPenis", "Plugin.MeHasPussy", "Plugin.FluidActor", "Plugin.FingeredInWords", "Plugin.SettingsFor", "Plugin.cumShotUntil",
        "Plugin.milkRun", "FluidRun.Flowing", "Plugin.MilkStart", "Plugin.ActorMilkFlowing", "Plugin.ActorMilkStart", "Plugin.CumAimBegin",
        "Plugin.HeartClimax", "Plugin.HeartButton", "Plugin.DpsSpeedSet", "Plugin.SelfLalafell", "Settings.ClimaxUi", "Settings.HeartScale",
        "Settings.HeartOpacity", "Settings.HeartAt", "Settings.HeartHideWithUi", "Settings.LactateOnClimax", "Settings.DpsSpeed", "Settings.Enabled",
    };

    private bool? heartReal;
    private bool heartForcedOurs;

    public bool HeartTaken => heartReal != null;

    private bool HeartHere => Available && HeartMembers.All(Has);

    private object? Main(string field) => Field(MainConfig, "Settings." + field);

    private void SetMain(string field, object value)
    {
        if (MainConfig is { } cfg && Member("Settings." + field) is FieldInfo f)
            try { f.SetValue(cfg, value); } catch (Exception e) { Fail("Settings." + field, e); }
    }

    private double SlappyClock => (Get("Plugin.clock") as Stopwatch)?.Elapsed.TotalSeconds ?? 0;

    private nint SelfNow => Call("Plugin.SelfActor") is IGameObject g ? g.Address : 0;

    public bool? HeartTick(bool take, bool? held)
    {
        if (!Available) return held;
        heartReal ??= held;
        if (take && HeartHere && MainConfig != null)
        {
            var saving = false;
            // anyone turning slappy's on (its window, a preset, a reset) sets ours
            if (Main("ClimaxUi") is true || heartReal == null)
            {
                heartReal = heartReal == null ? Main("ClimaxUi") is true : true;
                SetMain("ClimaxUi", false);
                saving = true;
            }
            // /slappy climax flips slappy's, so it flips ours
            if (Get("Plugin.heartForced") is true)
            {
                heartForcedOurs = !heartForcedOurs;
                Set("Plugin.heartForced", false);
            }
            if (saving) Call("Plugin.Save");
            HeartBookkeeping();
            return heartReal;
        }
        if (heartReal is { } real) ReleaseHeart(real);
        return null;
    }

    /// <summary>slappy's own heart back as it was: "show" set again, also in its gpose snapshot, and a forced heart handed back</summary>
    private void ReleaseHeart(bool real)
    {
        heartReal = null;
        if (real && Main("ClimaxUi") is false) SetMain("ClimaxUi", true);
        if (real && Get("Plugin.gposeMineBefore") is string before)
            Set("Plugin.gposeMineBefore", before.Replace("\"ClimaxUi\":false", "\"ClimaxUi\":true"));
        if (heartForcedOurs && Get("Plugin.heartForced") is false) Set("Plugin.heartForced", true);
        heartForcedOurs = false;
        Call("Plugin.Save");
    }

    /// <summary>a preset or a reset reads and writes the real one, not ours held off</summary>
    private T WithRealClimaxUi<T>(Func<T> act)
    {
        if (heartReal is not { } real) return act();
        SetMain("ClimaxUi", real);
        try { return act(); }
        finally
        {
            heartReal = Main("ClimaxUi") is true;
            SetMain("ClimaxUi", false);
        }
    }

    public bool ClimaxUiShown => heartReal ?? GetSetting("ClimaxUi") is true;

    public void SetClimaxUi(bool on)
    {
        if (heartReal != null) heartReal = on;
        else SetSetting("ClimaxUi", on);
    }

    /// <summary>
    /// what DrawClimaxHeart did each frame besides drawing (ClimaxHeart.cs:98-106, 324-329): the wait after a group climax,
    /// and the beats of a solo climax. done every frame, so also when no heart shows
    /// </summary>
    private void HeartBookkeeping()
    {
        if (MainConfig == null || Main("Enabled") is not true || SelfLalafell || SelfNow is var me && me == 0) return;
        try
        {
            var now = SlappyClock;
            var sequenceOn = Get("Plugin.SequenceOn") is true;
            var watching = Get("Plugin.SequenceWatching") is true;
            var seqAt = Get("Plugin.seqAt") as double? ?? -1;
            var build = Build();
            var cameFor = Get("Plugin.heartCameFor") as double? ?? -1;
            if (sequenceOn && !watching && now - seqAt >= build && cameFor != seqAt)
            {
                Set("Plugin.heartCameFor", seqAt);
                cameFor = seqAt;
                Set("Plugin.groupClimaxReadyAt", seqAt + build + 15);
            }
            if (Get("Plugin.sequenceWasOn") is true && !sequenceOn && cameFor < 0) Set("Plugin.groupClimaxReadyAt", now + 15);
            if (!sequenceOn) Set("Plugin.heartCameFor", -1.0);
            Set("Plugin.sequenceWasOn", sequenceOn);
            if (Get("Plugin.soloBeats") is double[] beats && Get("Plugin.soloAt") is double soloAt)
            {
                // only older slappys moan on the beats, newer ones time it themselves
                var moans = Has("Plugin.moanNow") ? Get("Plugin.moanNow") as Queue<nint> : null;
                var next = Get("Plugin.soloBeatNext") as int? ?? beats.Length;
                while (next < beats.Length && now >= soloAt + beats[next])
                {
                    Call("Plugin.FaceDrive", me, 1f, 1);
                    moans?.Enqueue(me);
                    next++;
                }
                Set("Plugin.soloBeatNext", next);
            }
        }
        catch (Exception e)
        {
            Fail("heart bookkeeping", e);
        }
    }

    /// <summary>how long the group climax builds before you come</summary>
    private double Build()
    {
        double build = 0;
        foreach (var part in Items(Get("Plugin.TestSequence")))
        {
            if (Field(part, "SeqPart.Mode") as int? == 2) break;
            build += Field(part, "SeqPart.Length") as double? ?? 0;
        }
        return build;
    }

    private static float Smooth01(double v) => (float)Math.Clamp(v, 0, 1);

    public HeartView? HeartNow()
    {
        if (heartReal is not { } real || MainConfig == null || Main("Enabled") is not true || SelfLalafell || SelfNow is var me && me == 0) return null;
        var now = SlappyClock;
        var inDps = Call("Plugin.DpsSpeedGroup") is ICollection group && group.Count > 0;
        var sequenceOn = Get("Plugin.SequenceOn") is true;
        var watching = Get("Plugin.SequenceWatching") is true;
        var climaxOn = Get("Plugin.ClimaxOn") is true;
        var soloSeq = Get("Plugin.SoloSeqOn") is true;
        // Climax.cs:406-415
        var going = Call("Plugin.StrokingYourself") is true || Call("Plugin.FingeringYourself") is true || Get("Plugin.GrabbingTits") is true
            || Call("Plugin.GrabbedTitsNow", me) is true || soloSeq || inDps || Get("Plugin.CumGroupCount") as int? > 0
            || (climaxOn && Get("Plugin.cumSource") as int? == 0) || (sequenceOn && !watching);
        var actor = Call("Plugin.HeartGposeActor") as nint? ?? 0;
        var gposeFluid = Get("Plugin.GposeFluid") is true || Call("Plugin.GposeActorFilled", actor) is true;
        var controlling = Get("Plugin.ActorControlOn") is true;
        // slappy still draws its own for these, so ours stays away
        if (gposeFluid || (controlling && !InGpose)) return null;
        if (!going && !heartForcedOurs) return null;
        if (!real && !heartForcedOurs) return null;
        if (Main("HeartHideWithUi") is true && Plugin.GameGui.GameUiHidden) return null;

        var idle = !going && !controlling;
        var build = Build();
        var sinceStart = now - (Get("Plugin.seqAt") as double? ?? -1);
        var building = sequenceOn && !watching && sinceStart < build;
        var readyAt = Get("Plugin.groupClimaxReadyAt") as double? ?? 0;
        var cooling = inDps && now < readyAt;
        var titsT = Get("Plugin.GrabTitsHeartT") as double? ?? -1;
        var soloBuild = Get("Plugin.SoloBuild") as double? ?? 9;
        var soloLength = Get("Plugin.SoloLength") as double? ?? 20;
        var beating = climaxOn || sequenceOn || soloSeq || titsT >= 0;
        var climaxAt = Get("Plugin.climaxAt") as double? ?? -100;
        var beat = beating ? 1f + 0.09f * MathF.Max(0f, MathF.Sin((float)(now - climaxAt) * 12f)) : 1f;
        var soloToCome = Get("Plugin.SoloSeqToCome") as float? ?? -1f;
        if (soloToCome < 0f && titsT >= 0 && titsT < soloBuild) soloToCome = 1f - (float)(titsT / soloBuild);
        float? titsRing = titsT >= soloBuild && !cooling ? Smooth01(1.0 - (titsT - soloBuild) / Math.Max(soloLength - soloBuild, 0.1)) : null;
        float? buildRing = building || soloToCome >= 0f ? soloToCome >= 0f ? soloToCome : Smooth01(1.0 - sinceStart / Math.Max(build, 0.1)) : null;
        float? waitRing = cooling ? Smooth01((readyAt - now) / 15.0) : null;

        // the little buttons (ClimaxHeart.cs:182-189, 240)
        var gpose = InGpose;
        var dirty = gpose ? Get("Plugin.GposeFluid") is true : Get("Plugin.KeptCount") as int? > 0 && Call("Plugin.CumOnMe", me) is true;
        var holes = Get("Plugin.holeFilled") as bool[];
        var filled = gpose ? Call("Plugin.GposeActorFilled", actor) is true : holes is { Length: >= 2 } && (holes[0] || holes[1]);
        var penis = actor != 0 ? Call("Plugin.GposeActorHasPenis", actor) is true : Get("Plugin.MeHasPenis") is true;
        var mine = actor == 0 || actor == me;
        var pussy = !penis && (mine ? Get("Plugin.MeHasPussy") is true : Call("Plugin.FluidActor", actor) is true && Call("Plugin.FingeredInWords", actor) is true);
        var milk = mine ? Main("LactateOnClimax") is true && !SelfLalafell
            : Call("Plugin.FluidActor", actor) is true && Field(Call("Plugin.SettingsFor", actor), "Settings.LactateOnClimax") is true;
        var anyFluid = Get("Plugin.KeptCount") as int? > 0 || now < (Get("Plugin.cumShotUntil") as double? ?? 0);
        return new HeartView(inDps, idle, cooling || idle || titsT >= soloBuild, controlling, beat, buildRing, waitRing, titsRing,
            Main("DpsSpeed") as float? ?? 1f, penis ? 1 : pussy ? 2 : 0, dirty, filled, anyFluid, milk, climaxOn,
            Math.Clamp(Main("HeartScale") as float? ?? 1.2f, 0.5f, 2f), Math.Clamp(Main("HeartOpacity") as float? ?? 0.8f, 0.1f, 1f),
            Main("HeartAt") as Vector2? ?? new Vector2(-1));
    }

    public void HeartClick(bool inDps) => Call("Plugin.HeartClimax", inDps, SlappyClock);

    public void HeartButton(int button, bool inDps)
    {
        if (SelfNow is var me && me != 0) Call("Plugin.HeartButton", button, me, inDps, SlappyClock);
    }

    public void HeartCleanAll()
    {
        Call("Plugin.CleanUpCum");
        // your pairs clean you off their screens too
        if (Get("Plugin.cleanSyncCount") is int n) Set("Plugin.cleanSyncCount", n + 1);
    }

    public void HeartMilk()
    {
        var actor = Call("Plugin.HeartGposeActor") as nint? ?? 0;
        var me = SelfNow;
        if (actor == 0 || actor == me)
        {
            if (CallOn(Get("Plugin.milkRun"), "FluidRun.Flowing", new object?[] { SlappyClock }) is not true) Call("Plugin.MilkStart");
        }
        else if (Call("Plugin.ActorMilkFlowing", actor) is not true) Call("Plugin.ActorMilkStart", actor);
    }

    public void HeartAim()
    {
        if (Get("Plugin.ClimaxOn") is not true) Call("Plugin.CumAimBegin");
    }

    public void HeartWheel(float wheel)
    {
        SetDpsSpeed(MathF.Round((DpsSpeed + wheel * 0.05f) * 20f) / 20f);
    }

    public void HeartMoved(Vector2 at, bool save)
    {
        SetMain("HeartAt", at);
        if (save) Call("Plugin.Save");
    }
}
