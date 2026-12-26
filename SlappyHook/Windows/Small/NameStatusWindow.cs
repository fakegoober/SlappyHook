using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>a status over your name (slappy 0.1.1933). StatusWindow is something else: ours, about slappy itself</summary>
public sealed class NameStatusWindow : SmallWindow
{
    public NameStatusWindow(ISlappy slappy) : base(slappy, Words.NameStatusTitle, "SlappyHookNameStatus", 300) { }

    protected override Accent Accent => Theme.Current.Fun;

    /// <summary>for the self test: one on, nothing is written</summary>
    public bool TestOn { get; set; }

    public override bool Testing => TestOn;

    protected override IEnumerable<string> Labels => new[] { Words.NameStatusTitle, Words.NameStatusClear, Words.NameStatusAdult };

    protected override (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf => (System.Array.Empty<KeyBlock.KeyLine>(), "/slappy status", Words.NoKeyMacro);

    /// <summary>two next to each other, the 18+ ones are longer and get a line each</summary>
    protected override float WordsNeed() => slappy.NameStatuses.Where(s => AdultGuard.Allowed || !s.Adult).Concat(Samples.NameStatuses)
        .Max(s => s.Adult ? Fit.Width(s.Name) + 12 * S : Fit.Width(s.Name) * 2 + 24 * S + Gap);

    protected override void Body()
    {
        if (!Testing && !slappy.HasNameStatus)
        {
            Note(Words.MissingFeature);
            return;
        }
        var all = Testing ? Samples.NameStatuses : slappy.NameStatuses;
        var on = Testing ? 1 : slappy.NameStatusOn;
        Note(Words.NameStatusAbout);
        Grid(all.Where(s => !s.Adult), 2);
        if (AdultGuard.Allowed && all.Any(s => s.Adult))
        {
            Over(Words.NameStatusAdult);
            Grid(all.Where(s => s.Adult), 1);
        }
        ImGui.Dummy(new Vector2(0, Gap));
        PillRow(0, ("##statusclear", Words.NameStatusClear, Words.NameStatusOffTip, on != 0, () => Put(0), null));
        Parts(new[] { KeysPart() });

        void Put(int id) { if (!Testing && !Debugging) slappy.SetNameStatus(id); }

        void Grid(IEnumerable<NameStatus> some, int across)
        {
            var each = (W - (across - 1) * Gap) / across;
            var n = 0;
            foreach (var s in some)
            {
                if (n % across == 1) ImGui.SameLine(left + each + Gap);
                else ImGui.SetCursorPosX(left);
                n++;
                var lit = on == s.Id;
                if (Button("##status" + s.Id, null, s.Name, new Vector2(each, H), lit: lit && s.Fits, enabled: s.Fits)) Put(lit ? 0 : s.Id);
                Tip(!s.Fits ? Words.NameStatusNotLalafell : lit ? Words.NameStatusOffTip : Words.NameStatusOnTip);
            }
        }
    }
}
