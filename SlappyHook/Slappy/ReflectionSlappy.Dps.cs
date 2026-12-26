using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text.RegularExpressions;
using Dalamud.Interface.Windowing;

namespace SlappyHook.Slappy;

// dps: speed, position, presets, live speed and settings by path
public sealed partial class ReflectionSlappy
{
    public Version? SlappyVersion => System.Version.TryParse(bridge.Version ?? "", out var v) ? v : null;

    public bool InGpose => inGpose();

    public bool AnyDpsNear => Items(Get("Plugin.dpsNow")).Any();

    public void DpsStopAll()
    {
        if (Has("Plugin.DpsStopAll")) Call("Plugin.DpsStopAll");
        else Command("dps stop");
        Set("Plugin.dpsPropOn", false);
    }

    public bool HasAssVariant => Has("Plugin.DpsCommand") && Has("Plugin.DpsAnal");

    public void DpsStart(DpsLetter letter, bool receive, bool ass)
    {
        // switches in place when it runs the other way
        if (!Adult()) return;
        if (letter is DpsLetter.M or DpsLetter.L or DpsLetter.R && HasAssVariant)
            Call("Plugin.DpsCommand", WhichOf(letter), SlappyBottom(letter, receive), ass);
        else if (!ass)
            DpsStart(letter, receive);
    }

    public bool DpsUsing(DpsLetter letter, bool giving)
    {
        // p and a: giving is your penis in them. the rest: giving is your part acting
        var which = WhichOf(letter);
        var slappyGiving = letter is DpsLetter.P or DpsLetter.A ? giving : !giving;
        return slappyGiving ? Call("Plugin.GivingIn", which) is true : Call("Plugin.ReceivingIn", which) is true;
    }

    public bool Licking => Call("Plugin.LickingNow") is true;

    public bool HasGrabTits => Has("Plugin.ToggleGrabTits");
    public bool GrabbingTits => Get("Plugin.GrabbingTits") is true;
    public void ToggleGrabTits()
    {
        if (GrabbingTits || Adult()) Call("Plugin.ToggleGrabTits");
    }
    public IReadOnlyList<string> GrabTitsModes => Get("Plugin.GrabTitsModeNames") as string[] ?? Array.Empty<string>();
    public int GrabTitsMode
    {
        get => GetSetting("GrabTitsMode", true) as int? ?? 0;
        set => Call("Plugin.SetGrabTitsMode", value);
    }
    public float GrabTitsSpeed
    {
        get => GetSetting("GrabTitsSpeed", true) as float? ?? 1f;
        set => SetSetting("GrabTitsSpeed", Math.Clamp(value, 0.25f, 3f), true);
    }

    public bool IsPair(nint actor) => actor != 0 && Remotes().Any(r => Field(r, "RemotePlayer.Owner") as nint? == actor);

    public bool InClimaxGroup(nint actor) => Call("Plugin.CumGroupHas", actor) is true;

    public void ToggleClimaxGroup() => Command("group");

    // a HashSet<string>, not a non-generic ICollection
    public int ClimaxGroupAdded => Items(Get("Plugin.cumGroup")).Count();

    public void ClearClimaxGroup() => Command("group clear");

    public bool CanHearMoan => Has("Plugin.MoanFamilies") && Has("Plugin.MyMoanVoice") && Has("Plugin.MoanTakes") && Has("Plugin.HeadWorld") &&
                               Has("Plugin.HeardWithin") && Has("Plugin.PlaySound");

    public void HearMoan()
    {
        // as slappy's Hear one button, Moans.cs:192-196
        var me = selfAddress();
        if (!CanHearMoan || me == 0 || Get("Plugin.MoanFamilies") is not string[] families || Call("Plugin.MyMoanVoice") is not int voice ||
            voice < 0 || voice >= families.Length) return;
        var family = families[voice];
        if (Call("Plugin.MoanTakes", family) is not int takes || takes <= 0) return;
        var volume = Math.Clamp(GetSetting("MoanVolume") as float? ?? 1f, 0f, 2f);
        var far = Call("Plugin.HeardWithin", GetSetting("MoanFar", main: true) as float? ?? 0f, 13f) as float? ?? 13f;
        Call("Plugin.PlaySound", $"{family}_{Random.Shared.Next(1, takes + 1)}", Call("Plugin.HeadWorld", me) as Vector3?, volume, 0f,
            GetSetting("RoomEcho") is true, true, false, (float?)far);
    }

    public float? DepthCm(NowRow row)
    {
        if (row.Handle is not ValueTuple<nint, nint, int> h || Call("Plugin.DpsInsideNow", h.Item1, h.Item2, h.Item3) is not float metres) return null;
        return metres * 100f;
    }

    public float DpsSpeed => Get("Plugin.DpsSpeedSet") as float? ?? 1f;

    public void SetDpsSpeed(float speed)
    {
        if (inst == null || Member("Plugin.DpsSpeedSet") is not PropertyInfo p) return;
        try { p.SetValue(inst, Math.Clamp(speed, 0f, 4f)); }   // slappy clamps and saves
        catch (Exception e) { Fail("Plugin.DpsSpeedSet", e); }
    }

    public void RestartAnimations() => Command("sync");

    public bool AdjustReady => Get<bool>("Plugin.AlignNudgeReady");

    public Vector4 Adjust
    {
        get
        {
            var by = Get("Plugin.alignNudge") as Vector3? ?? Vector3.Zero;
            return new Vector4(by, Get("Plugin.alignNudgeTurn") as float? ?? 0f);
        }
    }

    public void SetAdjust(Vector4 value)
    {
        if (!AdjustReady) return;
        Set("Plugin.alignNudge", new Vector3(value.X, value.Y, value.Z));
        var turn = value.W % 360f;
        if (turn > 180f) turn -= 360f;
        if (turn < -180f) turn += 360f;
        Set("Plugin.alignNudgeTurn", turn);
        Call("Plugin.AlignNudgeApply");
    }

    /// <summary>your own hand tapping: slappy goes by the hand's tap speed then (HandDps.cs:352)</summary>
    private string? OwnTapSpeed(NowRow row) =>
        row.Dps is { Pat: true } d && (d.Giving || d.OnYourself) && row.Side >= 0 && HasSetting($"HandStrokes[{row.Side}].PatSpeed")
            ? $"HandStrokes[{row.Side}].PatSpeed" : null;

    public LiveRate? Rate(NowRow row)
    {
        if (InGpose) return null;
        if (OwnTapSpeed(row) is { } tap)
            return new LiveRate(Math.Clamp(GetSetting(tap, true) is float v ? v : 60f, 20f, 200f), 20f, 200f, true, Tapping: true);
        if (row.RateHandle is not { } h || !Has("Plugin.RateSlides")) return null;
        if (Call("Plugin.RateSlides", h.Owner, h.Kind) is not true) return null;
        var (min, max) = h.Kind is 0 or 1 ? (10f, 240f) : h.Kind == 2 ? (10f, 120f) : (10f, 150f);
        if (Get("Plugin.RateRange") is Array ranges && h.Kind < ranges.Length && ranges.GetValue(h.Kind) is { } range)
        {
            min = Field(range, "Tuple.Item1") as float? ?? min;
            max = Field(range, "Tuple.Item2") as float? ?? max;
        }
        var shown = Call("Plugin.RateShown", h.Owner, h.Kind) as float? ?? min;
        var value = float.IsFinite(shown) ? Math.Clamp(shown, min, max) : min;
        return new LiveRate(value, min, max, Call("Plugin.RateMine", h.Owner, h.Kind) is true, Tapping: row.Dps?.Pat == true);
    }

    public void SetRate(NowRow row, float value)
    {
        if (OwnTapSpeed(row) is { } tap) { SetSetting(tap, Math.Clamp(value, 20f, 200f), true); return; }
        if (row.RateHandle is { } h) Call("Plugin.RateChange", h.Owner, h.Kind, value);
    }

    public void ResetRate(NowRow row)
    {
        if (OwnTapSpeed(row) is { } tap) { SetSetting(tap, DefaultSetting(tap) ?? 60f, true); return; }
        if (row.RateHandle is { } h) Call("Plugin.RateReset", h.Owner, h.Kind);
    }

    public bool TestToyShown => Get<bool>("Plugin.dpsPropOn");

    public void ShowTestToy(bool on) => Set("Plugin.dpsPropOn", on);

    private IList? PresetList()
    {
        var cfg = MainConfig;
        if (cfg == null || Member("Settings.DpsPresets") is not FieldInfo f) return null;
        try
        {
            if (f.GetValue(cfg) is IList list) return list;
            // slappy makes this list on first use
            var made = Activator.CreateInstance(f.FieldType) as IList;
            f.SetValue(cfg, made);
            return made;
        }
        catch (Exception e)
        {
            Fail("Settings.DpsPresets", e);
            return null;
        }
    }

    public IReadOnlyList<string>? Presets()
    {
        if (!Has("Plugin.DpsPresetLoad") || !Has("Plugin.DpsPresetSave") || PresetList() is not { } list) return null;
        return Items(list).Select(p => Field(p, "DpsPreset.Name") as string ?? "").ToList();
    }

    public int PresetPicked => Get("Plugin.dpsPresetPicked") as int? ?? -1;

    public void LoadPreset(int index)
    {
        if (PresetList() is not { } list || index < 0 || index >= list.Count) return;
        Set("Plugin.dpsPresetPicked", index);
        Set("Plugin.dpsPresetName", Field(list[index], "DpsPreset.Name") as string ?? "");
        WithRealClimaxUi(() => Call("Plugin.DpsPresetLoad", list[index]));   // also says so in chat
    }

    public void SavePreset(string name)
    {
        name = name.Trim();
        if (name.Length > 0 && Has("Plugin.DpsPresetSaveAs"))
        {
            WithRealClimaxUi(() => Call("Plugin.DpsPresetSaveAs", name));
            return;
        }
        if (name.Length == 0 || PresetList() is not { } list || WithRealClimaxUi(() => Call("Plugin.DpsPresetSave")) is not string values) return;
        var type = list.GetType().GetGenericArguments().FirstOrDefault();
        if (type == null) return;
        try
        {
            var preset = Activator.CreateInstance(type);
            type.GetField("Name")?.SetValue(preset, name);
            type.GetField("Settings")?.SetValue(preset, values);
            var existing = -1;
            for (var i = 0; i < list.Count; i++)
                if (Field(list[i], "DpsPreset.Name") as string == name) { existing = i; break; }
            if (existing >= 0) list[existing] = preset;
            else list.Add(preset);
            Set("Plugin.dpsPresetPicked", existing >= 0 ? existing : list.Count - 1);
            Set("Plugin.dpsPresetName", name);
            Call("Plugin.Save");
        }
        catch (Exception e)
        {
            Fail("DpsPreset.new", e);
        }
    }

    public void DeletePreset(int index)
    {
        if (PresetList() is not { } list || index < 0 || index >= list.Count) return;
        list.RemoveAt(index);
        var picked = PresetPicked;
        if (picked == index) Set("Plugin.dpsPresetPicked", -1);
        else if (picked > index) Set("Plugin.dpsPresetPicked", picked - 1);
        Call("Plugin.Save");
    }

    private static readonly Regex PathPart = new(@"^(\w+)(?:\[(\d+)\])?(?:\.(\w+))?$", RegexOptions.Compiled);
    private readonly Dictionary<string, (FieldInfo Field, int Index, FieldInfo? Sub)?> settingPaths = new();

    /// <summary>your own, or the ones being edited in gpose</summary>
    private object? SettingsObject(bool main) => main ? MainConfig : Get("Plugin.EditingSettings") ?? MainConfig;

    private (FieldInfo Field, int Index, FieldInfo? Sub)? ResolvePath(string path)
    {
        if (settingPaths.TryGetValue(path, out var r)) return r;
        r = null;
        var type = OwnerType("Settings");
        var m = PathPart.Match(path);
        if (type != null && m.Success && type.GetField(m.Groups[1].Value, BindingFlags.Instance | BindingFlags.Public) is { } f)
        {
            var index = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : -1;
            FieldInfo? sub = null;
            if (m.Groups[3].Success)
            {
                // an array's element, or a settings object of its own (PhoneSelfie.Look)
                var element = f.FieldType.IsArray ? f.FieldType.GetElementType() : index < 0 && f.FieldType.IsClass ? f.FieldType : null;
                sub = element?.GetField(m.Groups[3].Value, BindingFlags.Instance | BindingFlags.Public);
            }
            if (!m.Groups[3].Success || sub != null) r = (f, index, sub);
        }
        settingPaths[path] = r;
        return r;
    }

    public bool HasSetting(string path) => inst != null && (PairAudioField(path) is { } audio ? PairAudioHere(audio) : ResolvePath(path) != null);

    private void EnsureHandStrokes(string path, object cfg)
    {
        // slappy fills its toys on first use (RemoteToy.cs:50)
        if (path.StartsWith("RemoteToys[", StringComparison.Ordinal) && Has("Plugin.MyRemoteGear")) Call("Plugin.MyRemoteGear");
        // can be null or short until slappy fills it
        if (!path.StartsWith("HandStrokes[", StringComparison.Ordinal)) return;
        Call("Plugin.HandStrokeOf", 0, cfg);
    }

    public object? GetSetting(string path, bool main = false)
    {
        if (PairAudioField(path) is { } audio) return Field(AudioPrefs, audio) is bool muted ? !muted : null;
        if (TipShown(path, main) is { } tip) return tip;
        var cfg = SettingsObject(main);
        if (cfg == null || ResolvePath(path) is not { } p) return null;
        try
        {
            EnsureHandStrokes(path, cfg);
            var value = p.Field.GetValue(cfg);
            if (p.Index >= 0)
            {
                if (value is not Array a || p.Index >= a.Length) return null;
                value = a.GetValue(p.Index);
            }
            return p.Sub != null ? value == null ? null : p.Sub.GetValue(value) : value;
        }
        catch (Exception e)
        {
            Fail("Settings." + path, e);
            return null;
        }
    }

    private object? defaults;

    /// <summary>a fresh copy of slappy's settings, so its defaults aren't hardcoded here</summary>
    private object? Defaults
    {
        get
        {
            if (defaults != null) return defaults;
            if (MainConfig is not { } cfg) return null;
            try { defaults = Activator.CreateInstance(cfg.GetType(), true); }
            catch (Exception e) { Fail("Settings (fresh instance)", e); }
            return defaults;
        }
    }

    public object? DefaultSetting(string path)
    {
        if (Defaults is not { } cfg || ResolvePath(path) is not { } p) return null;
        try
        {
            var value = p.Field.GetValue(cfg);
            if (p.Index >= 0)
            {
                // none there yet: as it comes, like slappy's ResetRead (DpsReset.cs:27-39)
                var element = p.Field.FieldType.GetElementType();
                if (value is Array a && p.Index < a.Length && a.GetValue(p.Index) is { } there) value = there;
                else if (element is { IsClass: true } && element != typeof(string) && element.GetConstructor(Type.EmptyTypes) != null) value = Activator.CreateInstance(element);
                else return null;
            }
            return p.Sub != null ? value == null ? null : p.Sub.GetValue(value) : value;
        }
        catch (Exception e)
        {
            Fail("Settings." + path + " (default)", e);
            return null;
        }
    }

    public void SetSetting(string path, object value, bool main = false)
    {
        if (PairAudioField(path) is { } audio) { SetPairAudio(audio, value is true); return; }
        var cfg = SettingsObject(main);
        if (cfg == null || ResolvePath(path) is not { } p) return;
        try
        {
            EnsureHandStrokes(path, cfg);
            PinTip(path, value, main);
            var type = p.Sub?.FieldType ?? (p.Index >= 0 ? p.Field.FieldType.GetElementType()! : p.Field.FieldType);
            type = Nullable.GetUnderlyingType(type) ?? type;
            var converted = type.IsEnum ? Enum.ToObject(type, value) : Convert.ChangeType(value, type);
            if (p.Index < 0 && p.Sub != null)
            {
                if (p.Field.GetValue(cfg) is { } own) p.Sub.SetValue(own, converted);
            }
            else if (p.Index < 0)
                p.Field.SetValue(cfg, converted);
            else if (p.Field.GetValue(cfg) is Array a && p.Index < a.Length)
            {
                if (p.Sub != null) { if (a.GetValue(p.Index) is { } element) p.Sub.SetValue(element, converted); }
                else a.SetValue(converted, p.Index);
            }
            Call("Plugin.Save");
            AfterEditingWrite(main);
        }
        catch (Exception e)
        {
            Fail("Settings." + path, e);
        }
    }

    public string[]? Names(string member) => member switch
    {
        "TitleGradients" => TitleGradients,
        "TitleMotions" => TitleMotions,
        _ => Get("Plugin." + member) as string[],
    };

    public (string[] Names, bool Male)? MoanVoices()
    {
        if (Names("MoanNames") is not { } all || Get("Plugin.MoanFemaleCount") is not int female || female > all.Length) return null;
        var male = Call("Plugin.MyVoiceMale") is true;
        return (male ? all[female..] : all[..female], male);
    }

    public IReadOnlyList<UnknownSetting> UnknownSettings(IReadOnlySet<string> known)
    {
        var type = OwnerType("Settings");
        if (type == null) return Array.Empty<UnknownSetting>();
        return type.GetFields(BindingFlags.Instance | BindingFlags.Public)
            .Where(f => !known.Contains(f.Name))
            .Where(f => f.FieldType == typeof(bool) || f.FieldType == typeof(float) || f.FieldType == typeof(int) || f.FieldType.IsEnum)
            .Select(f => new UnknownSetting(f.Name, f.FieldType))
            .ToList();
    }

    private Window? ConfigureHolesWindow => Get("Plugin.dpsConfigWindow") as Window;
}
