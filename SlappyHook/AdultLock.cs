using System.Linq;
using SlappyHook.Slappy;

namespace SlappyHook;

/// <summary>
/// with 18+ off nothing 18+ can be on. slappy's own switch only stops the dps, so while it's off this parks
/// the 18+ keys, denies 18+ requests, turns the toys off and ends what's still going. turning 18+ on again
/// puts it all back.
/// </summary>
internal sealed class AdultLock
{
    private static readonly string[] Kinds = { "Leash", "Dps", "Undress" };
    private const string TitleKey = "title.";
    private readonly ISlappy slappy;
    private readonly Configuration config;
    private int frame;

    public AdultLock(ISlappy slappy, Configuration config)
    {
        this.slappy = slappy;
        this.config = config;
    }

    /// <summary>runs every frame. dpsOn is null until slappy answers</summary>
    public void Tick(bool? dpsOn, bool allowed)
    {
        if (!slappy.Available || dpsOn == null) return;
        // no character yet (title, loading screen) doesn't mean "not allowed". without this, consent got flipped to
        // deny on every login
        if (dpsOn == true && !allowed && AdultGuard.Why == Ui.Words.AdultNoCharacter) return;
        if (dpsOn == true && allowed)
        {
            Restore();
            return;
        }
        Park();
        if (++frame % 30 != 0) return;
        if (slappy.Poses().Count > 0) slappy.ClearPoses();
        // ending a grouped row runs /slappy group, which toggles your target. clear the group instead, it's silent when empty
        slappy.ClearClimaxGroup();
        foreach (var row in slappy.Now().Where(r => r.Kind is NowKind.Leash or NowKind.LeashInHand or NowKind.OnLeash or NowKind.Dps
                     or NowKind.GrabTits or NowKind.TestToy or NowKind.RemoteToy or NowKind.RemoteToyOnMe or NowKind.HeldToy).ToList())
            slappy.End(row);
        if (slappy.NameStatusOn is not 0 and var status && slappy.NameStatuses.Any(s => s.Id == status && s.Adult)) slappy.SetNameStatus(0);
    }

    private void Park()
    {
        if (config.AdultParked) return;
        foreach (var k in Ui.Words.Keys.Where(k => Ui.Words.AdultKey(k.Which)))
            if (slappy.GetSetting(k.Field, true) is int key && key != 0)
            {
                config.ParkedKeys[k.Field] = key;
                slappy.SetSetting(k.Field, 0, main: true);
            }
        foreach (var kind in Kinds)
        {
            foreach (var field in new[] { $"Def{kind}Ok", $"AutoDeny{kind}" })
                if (slappy.GetSetting(field, true) is bool b) config.ParkedSwitches[field] = b;
            if (slappy.HasSetting($"Def{kind}Ok")) slappy.SetSetting($"Def{kind}Ok", false, main: true);
            if (slappy.HasSetting($"AutoDeny{kind}")) slappy.SetSetting($"AutoDeny{kind}", true, main: true);
        }
        if (slappy.GetSetting("ToysOn", true) is bool toys)
        {
            config.ParkedSwitches["ToysOn"] = toys;
            if (toys) slappy.SetToysOn(false);
        }
        // titles go to everyone synced with you
        foreach (var s in slappy.TitleStats.Where(s => s.Adult && s.On))
        {
            config.ParkedSwitches[TitleKey + s.Key] = true;
            slappy.SetTitleStat(s, false);
        }
        config.AdultParked = true;
        config.Save();
    }

    private void Restore()
    {
        if (!config.AdultParked) return;
        foreach (var (field, key) in config.ParkedKeys)
            if (slappy.GetSetting(field, true) is 0) slappy.SetSetting(field, key, main: true);
        foreach (var (field, on) in config.ParkedSwitches)
        {
            if (field == "ToysOn") { if (on) slappy.SetToysOn(true); }
            else if (field.StartsWith(TitleKey))
            {
                if (slappy.TitleStats.FirstOrDefault(s => TitleKey + s.Key == field) is { } title) slappy.SetTitleStat(title, true, show: false);
            }
            else slappy.SetSetting(field, on, main: true);
        }
        config.ParkedKeys.Clear();
        config.ParkedSwitches.Clear();
        config.AdultParked = false;
        config.Save();
    }
}
