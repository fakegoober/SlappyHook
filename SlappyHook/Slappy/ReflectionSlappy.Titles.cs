using System;
using System.Collections;
using System.Collections.Generic;

namespace SlappyHook.Slappy;

// your stats as your title, by the honorific plugin (HonorificTitle.cs, 0.1.1933)
public sealed partial class ReflectionSlappy
{
    private IDictionary? TitleTexts => Has("Settings.HonorificStats") ? GetSetting("HonorificStats", true) as IDictionary : null;

    public IReadOnlyList<TitleStat> TitleStats
    {
        get
        {
            var list = new List<TitleStat>();
            if (!Has("Plugin.TitleStats") || TitleTexts is not { } mine) return list;
            var i = 0;
            foreach (var s in Items(Get("Plugin.TitleStats")))
            {
                var key = Prop(s, "TitleStat.Key") as string ?? "";
                var usual = Prop(s, "TitleStat.Message") as string ?? "";
                var had = mine[key];
                list.Add(new TitleStat(i++, key, Prop(s, "TitleStat.Name") as string ?? key, Prop(s, "TitleStat.Adult") is true, Field(had, "HonorificStat.On") is true,
                    Field(had, "HonorificStat.Text") as string ?? usual, usual, GetSetting("Stat" + key, true) as int? ?? 0));
            }
            return list;
        }
    }

    private object? TitleTextOf(string key)
    {
        if (TitleTexts is not { } mine) return null;
        if (mine[key] is { } had) return had;
        try { return mine[key] = Activator.CreateInstance(OwnerType("HonorificStat")!); }
        catch (Exception e) { Fail("HonorificStat()", e); return null; }
    }

    private void ShowTitle(int which, long at) => CallOn(Get("Plugin.titleTurns"), "TitleTurns.Show", new object?[] { which, at });

    public void SetTitleStat(TitleStat stat, bool on, bool show = true)
    {
        if (TitleTextOf(stat.Key) is not { } mine) return;
        SetField(mine, "HonorificStat.On", on);
        if (on && show) ShowTitle(stat.Index, Environment.TickCount64);
        Call("Plugin.Save");
    }

    public void TypeTitle(TitleStat stat, string? text)
    {
        if (TitleTextOf(stat.Key) is not { } mine) return;
        SetField(mine, "HonorificStat.Text", text == stat.Usual ? null : text);
        // slappy waits a second, so it doesn't send every letter
        var now = Environment.TickCount64;
        Set("Plugin.titleTypedAt", now);
        ShowTitle(stat.Index, now + 1000);
    }

    public void SaveTitles() => Call("Plugin.Save");

    public (string Text, string Problem) TitleOf(string typed, int count)
    {
        var made = Has("StatTitle.Made") ? Call("StatTitle.Made", typed, count) : null;
        return (Field(made, "Tuple.Item1") as string ?? "", Field(made, "Tuple.Item2") as string ?? "");
    }

    public string[] TitleGradients => Get("StatTitle.GradientNames") as string[] ?? Array.Empty<string>();
    public string[] TitleMotions => Get("StatTitle.Motions") as string[] ?? Array.Empty<string>();
}
