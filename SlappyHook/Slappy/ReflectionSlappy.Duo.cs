using System;
using System.Collections.Generic;
using System.Linq;

namespace SlappyHook.Slappy;

// pair emotes (PairEmotes.cs, 0.1.1700), the way slappy's own signs window does them
public sealed partial class ReflectionSlappy
{
    private const float ThrowAt = 2.35f, ThrowBeat = .6f;   // PairEmotes.cs:285

    public bool HasDuos => Has("Plugin.duoState") && Has("Plugin.DuoNames") && Has("Plugin.NearDuo") && Has("DuoState.Stage") && Has("DuoState.Kind")
        && OwnerType("DuoKind") != null && OwnerType("DuoStage") != null;

    private bool DuoOn => Prop(Get("Plugin.duoState"), "DuoState.Stage")?.ToString() is "Invite" or "Joined" or "Playing";

    private bool DuoShown(int kind) =>
        OwnerType("DuoKind") is { } k && (Call("Plugin.DevOnlyDuo", Enum.ToObject(k, kind)) is not true || Call("Plugin.IsDev") is true);

    public IReadOnlyList<DuoEmote> DuoEmotes()
    {
        var names = Get("Plugin.DuoNames") as string[] ?? Array.Empty<string>();
        return Enumerable.Range(0, names.Length).Where(DuoShown).Select(i => new DuoEmote(i, names[i])).ToList();
    }

    private DuoPerson PairPerson(object remote) => new(NameOf(Field(remote, "RemotePlayer.Owner") as nint? ?? 0), false, remote);

    private DuoPerson ActorPerson(object actor) => new(Field(actor, A + "Label") as string ?? "Actor", true, actor);

    private bool Near(object remote) => Call("Plugin.NearDuo", remote) is true;

    public IReadOnlyList<DuoPerson> DuoPeople() =>
        Items(Get("Plugin.actorsShown")).Select(ActorPerson).Concat(Remotes().Where(Near).Select(PairPerson)).ToList();

    public DuoPerson? DuoWith()
    {
        // the same order as slappy's window
        var shown = Items(Get("Plugin.actorsShown")).ToList();
        if (Get("Plugin.duoActor") is { } picked && shown.Contains(picked)) return ActorPerson(picked);
        var peer = Get("Plugin.duoPeer") as string;
        var target = currentTarget()?.Address ?? 0;
        var pair = Remotes().FirstOrDefault(r => (peer != null ? Field(r, "RemotePlayer.Uid") as string == peer
            : target != 0 && Field(r, "RemotePlayer.Owner") as nint? == target) && Near(r));
        if (pair != null) return PairPerson(pair);
        if (peer != null) return null;
        var actor = (target != 0 ? Call("Plugin.ActorOfMine", target) : null) ?? Call("Plugin.ActorPicked") ?? (shown.Count == 1 ? shown[0] : null);
        return actor != null ? ActorPerson(actor) : null;
    }

    public void PickDuo(DuoPerson who)
    {
        Set("Plugin.duoActor", who.Actor ? who.Handle : null);
        Set("Plugin.duoPeer", who.Actor ? null : Field(who.Handle, "RemotePlayer.Uid") as string);
        Set("Plugin.duoNote", "");
    }

    private bool HandsFull => Items(Get("Plugin.hands")).Any();

    public string? DuoWhyNot(DuoPerson? who)
    {
        if (!Enabled) return Ui.Words.DuoSlappyOff;
        if (Get<bool>("Plugin.phoneUp")) return Ui.Words.DuoPhoneUp;
        if (Get<bool>("Plugin.FightActive")) return Ui.Words.DuoFighting;
        if (Call("Plugin.DuoOffer") is { } from)
        {
            var name = NameOf(Field(from, "RemotePlayer.Owner") as nint? ?? 0);
            return HandsFull ? Ui.Words.DuoOfferHands(name) : Ui.Words.DuoOffer(name);
        }
        if (HandsFull) return Ui.Words.DuoHandsFull;
        if (who == null) return Ui.Words.DuoPickFirst;
        return who.Actor ? Call("Plugin.PreviewProblem", MyDuoAddress, who.Handle) as string : null;
    }

    private nint MyDuoAddress => (Call("Plugin.SelfActor") as Dalamud.Game.ClientState.Objects.Types.IGameObject)?.Address ?? 0;

    public int DuoThrow
    {
        get => Get<int>("Plugin.rpsChoice");
        set => Set("Plugin.rpsChoice", value);
    }

    public string DuoNote => Get("Plugin.duoNote") as string ?? "";

    public DuoPlay? Duo()
    {
        if (!DuoOn || Get("Plugin.duoState") is not { } mine || Prop(mine, "DuoState.Kind") is not Enum kind) return null;
        var stage = Prop(mine, "DuoState.Stage")?.ToString();
        var id = Convert.ToInt32(kind);
        var preview = Prop(mine, "DuoState.Preview");
        string with;
        object? theirs;
        if (preview != null)
        {
            with = Field(Prop(preview, "ActorPreview.Actor"), A + "Label") as string ?? "Actor";
            theirs = Prop(preview, "ActorPreview.Reply");
        }
        else
        {
            var peer = Prop(mine, "DuoState.Peer") as string;
            var remote = Remotes().FirstOrDefault(r => Field(r, "RemotePlayer.Uid") as string == peer);
            with = remote != null ? NameOf(Field(remote, "RemotePlayer.Owner") as nint? ?? 0) : "Someone";
            theirs = Field(remote, "RemotePlayer.Duo");
            if (theirs != null && Call("Plugin.SameDuo", mine, theirs, Get("Plugin.syncUid")) is not true) theirs = null;
        }
        // the inviter's side keeps the time
        var start = stage == "Playing" ? mine : theirs;
        var started = start != null && Prop(start, "DuoState.Stage")?.ToString() == "Playing";
        var name = (Get("Plugin.DuoNames") as string[])?.ElementAtOrDefault(id) ?? kind.ToString();
        var play = new DuoPlay(id, name, stage == "Invite" ? DuoStep.Waiting : started ? DuoStep.Playing : DuoStep.Joined, with, preview != null);
        if (!started || theirs == null || Call("Plugin.DuoElapsed", start, mine) is not long ms) return play;
        switch (kind.ToString())
        {
            case "Rps":
                var t = ms * .001f;
                return t < ThrowAt ? play with { Count = Math.Clamp((int)MathF.Ceiling((ThrowAt - t) / ThrowBeat), 1, 3) }
                    : play with { Won = Call("Plugin.Outcome", Prop(mine, "DuoState.Play"), Prop(theirs, "DuoState.Play")) as int? };
            case "Thumb" when Get("Plugin.ThumbPinAt") is float pin && ms >= pin * 1000:
                return play with { Won = Call("Plugin.WonThumbWar", mine) is true ? 1 : 2, Pinned = true };
            default:
                return play;
        }
    }

    public void StartDuo(int kind, DuoPerson who)
    {
        if (!HasDuos || DuoOn || Get("Plugin.duoState") != null || !DuoShown(kind) || DuoWhyNot(who) != null) return;
        var emote = Enum.ToObject(OwnerType("DuoKind")!, kind);
        Set("Plugin.duoNote", "");
        if (who.Actor)
        {
            Call("Plugin.StartPreview", who.Handle, emote);
            return;
        }
        if (Field(who.Handle, "RemotePlayer.Uid") is not string uid || !Near(who.Handle)) return;
        try
        {
            // slappy has no method for the invitation, its window makes this record on the spot (PairEmotes.cs:364)
            var made = OwnerType("DuoState")!.GetConstructors(All).First(c => c.GetParameters().Length == 7).Invoke(new[]
            {
                uid, Random.Shared.Next(1, int.MaxValue), emote, Enum.Parse(OwnerType("DuoStage")!, "Invite"), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Call("Plugin.PickPlay") as int? ?? Random.Shared.Next(3), Sign()?.Face ?? true,
            });
            Set("Plugin.duoState", made);
        }
        catch (Exception e)
        {
            Fail("Plugin.duoState", e);
        }
    }

    public void StopDuo()
    {
        if (DuoOn) Set("Plugin.duoState", null);
    }
}
