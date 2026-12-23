using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>the second page: slappy's pair emotes (PairEmotes.cs, 0.1.1700)</summary>
public sealed partial class SignsWindow
{
    private const int PairsPage = 1;
    private int page;

    public static readonly DuoPlay?[] DuoSamples =
    {
        null,
        new(1, "Handshake", DuoStep.Waiting, "Wilhelmina-Rosalind Vanderbilt", false),
        new(2, "Rock Paper Scissors", DuoStep.Joined, "Wilhelmina-Rosalind Vanderbilt", false),
        new(2, "Rock Paper Scissors", DuoStep.Playing, "Wilhelmina-Rosalind Vanderbilt", false, Won: 2),
        new(4, "Pinky Promise", DuoStep.Playing, "Clone 1", true),
    };

    private static readonly DuoEmote[] SampleEmotes =
        { new(1, "Handshake"), new(2, "Rock Paper Scissors"), new(3, "Fist Bump"), new(4, "Pinky Promise"), new(5, "Half Heart") };

    /// <summary>for the self test: the pair emotes page with one of the samples, nothing is written</summary>
    public int? TestDuo { get; set; }

    private float PairsNeed() => new[]
    {
        ChoiceNeed(Words.SignPages), ChoiceNeed(Words.DuoThrows), ChoiceNeed(Invites), PillsNeed(0, Words.DuoStop),
        SampleEmotes.Concat(slappy.DuoEmotes()).Max(e => Fit.Width(e.Name)) * 2 + 24 * S + Gap,
        Fit.Width(Words.DuoPick) + ImGui.GetFrameHeight() + FramePadX * 2,
    }.Max();

    private static readonly string[] Invites = { Words.Allow, Words.Ask, Words.Deny };
    private static readonly string[] InviteTips = { Words.AllowTip, Words.AskTip, Words.DenyTip };

    private void Pairs()
    {
        if (!Testing && !slappy.HasDuos)
        {
            Note(Words.DuoMissing);
            return;
        }
        var now = TestDuo is { } n ? DuoSamples[n] : Testing ? null : slappy.Duo();
        var who = TestDuo is { } t ? new DuoPerson(DuoSamples[t]?.With ?? "Wilhelmina-Rosalind Vanderbilt", DuoSamples[t]?.Preview == true, this) : slappy.DuoWith();
        var why = Testing ? null : slappy.DuoWhyNot(who);
        Note(Words.DuoAbout);

        Over(Words.DuoWho);
        ImGui.SetCursorPosX(left);
        ImGui.SetNextItemWidth(W);
        var label = who == null ? Words.DuoPick : who.Actor ? Words.DuoActor(who.Name) : who.Name;
        var shown = Fit.Phrase("", label, "", ComboRoom(W), out var cut);
        using (ImRaii.Disabled(now != null))
        using (var combo = Gui.Combo("##duowho", shown, placeholder: who == null))
        {
            if (combo) People(who);
        }
        if (cut) Tip(label);
        Note(why ?? (who?.Actor == true ? Words.DuoActorOnly : Words.DuoFace));

        Over(Words.DuoThrowHead);
        var pick = Testing ? 0 : slappy.DuoThrow;
        ImGui.SetCursorPosX(left);
        if (Gui.Choice("##duothrow", Words.DuoThrows, ref pick, W, Enumerable.Repeat(Words.DuoThrowTip, 4).ToArray()) && Live) slappy.DuoThrow = pick;
        if (Testing || slappy.Sign() is not null)
        {
            var face = Testing || slappy.Sign()!.Face;
            if (ToggleRow("##duoface", Words.SignsFace, ref face, Words.DuoMatchFaceTip) && Live && slappy.Sign() is { } s) slappy.SetSign(s with { Face = face });
        }

        Over(Words.DuoEmotesHead);
        var emotes = Testing ? SampleEmotes : slappy.DuoEmotes();
        var each = (W - Gap) / 2;
        for (var i = 0; i < emotes.Count; i++)
        {
            var e = emotes[i];
            ImGui.SetCursorPosX(left + (i % 2) * (each + Gap));
            if (i % 2 == 1) ImGui.SameLine(left + each + Gap);
            var on = now?.Kind == e.Id;
            // like the signs: click the one going on to end it
            if (Button("##duo" + e.Id, null, e.Name, new Vector2(each, H), lit: on, enabled: on || (why == null && now == null)) && Live)
            {
                if (on) slappy.StopDuo();
                else if (who != null) slappy.StartDuo(e.Id, who);
            }
            Tip(on ? now!.Step == DuoStep.Waiting ? Words.DuoCancelTip : Words.DuoStopTip : why ?? (Words.DuoEmoteTip(e.Name) is { Length: > 0 } tip ? tip : null));
        }

        Over(Words.DuoStatusHead);
        var note = Testing ? "" : slappy.DuoNote;
        Note(now != null ? Words.DuoStatus(now) : note.Length > 0 ? note : Words.DuoNothing, dim: now == null);
        PillRow(0, ("##duostop", Words.DuoStop, now?.Step == DuoStep.Waiting ? Words.DuoCancelTip : Words.DuoStopTip, now != null, () => { if (Live) slappy.StopDuo(); }, null));

        if (Testing || slappy.HasPairEmotes)
        {
            Over(Words.DuoInvites);
            var policy = Testing ? 1 : slappy.PairEmotes;
            ImGui.SetCursorPosX(left);
            if (Gui.Choice("##duoinvites", Invites, ref policy, W, InviteTips) && Live) slappy.SetSetting("PairEmotes", policy, main: true);
        }
        Parts(new[] { KeysPart() });
    }

    private void People(DuoPerson? picked)
    {
        var people = Testing ? new List<DuoPerson>() : slappy.DuoPeople();
        if (people.Count == 0) TxtDim(Words.DuoNobody);
        for (var i = 0; i < people.Count; i++)
        {
            var p = people[i];
            if (ImGui.Selectable($"{(p.Actor ? Words.DuoActor(p.Name) : p.Name)}##duo{i}", ReferenceEquals(p.Handle, picked?.Handle)) && Live) slappy.PickDuo(p);
        }
    }
}
