using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// what slides out of the side of the dps settings: adjust position and the actors. adjust position comes
/// out by itself after slappy lined you up, and goes back when the dps is over
/// </summary>
public sealed class DpsSide
{
    private static Theme T => Theme.Current;
    private static float S => Gui.S;

    private const float TabUnits = 18, TabHeight = 40, TabStep = 46;
    private static float Inner => MathF.Max(232 * S, new[]
    {
        BarNeed(Words.AdjustUpDown, Cm, -300, 300), BarNeed(Words.AdjustBackForward, Cm, -300, 300), BarNeed(Words.AdjustLeftRight, Cm, -300, 300),
        Fit.Width(Words.AdjustPosition) + Gap * 2 + H,
        2 * MathF.Max(OpenerNeed(Words.ActorOffset), OpenerNeed(Words.DpsScene)) + Gap,
        2 * MathF.Max(ButtonWidth(null, Words.UntargetYou), ButtonWidth(null, Words.FreeAnim)) + Gap,
        Fit.Width(Words.Actors) + Gap * 2 + Fit.Width(Words.ControllingActor),
    }.Max());
    private const string Cm = "%.2f cm";

    /// <summary>the same for both, with room for a scrollbar</summary>
    private static float Full => MathF.Round(Inner + (CardPad + ImGui.GetStyle().WindowPadding.X) * 2 + ImGui.GetStyle().ScrollbarSize);

    /// <summary>with the tabs</summary>
    public static float Reach => TabUnits * S + Full;

    private readonly ISlappy slappy;
    /// <summary>how far it's out</summary>
    private sealed class Slab
    {
        public bool Open;
        public Glide Out, Height;
        public float Content, Shown;

        public bool Visible => Shown >= 1;

        public void Close()
        {
            Open = false;
            Out.Step(0, true);
            Shown = 0;
        }
    }

    private readonly Slab adjust = new(), actors = new();
    private bool onRight, wasOut;
    private Attached attached;
    private FileDialogManager? files;
    private string? part;
    private nint giver, receiver;
    private int place;
    private long lastInDps;
    private bool noWrites;

    public DpsSide(ISlappy slappy) => this.slappy = slappy;

    /// <summary>both out with made up actors, nothing is written</summary>
    public bool Testing { get; set; }

    public void Watch()
    {
        // slappy only says so after lining up, so a dps that began counts too
        var linedUp = slappy.TakeLinedUp();
        if (slappy.TakeDpsStarted() || linedUp) adjust.Open = true;
        if (slappy.LiningUpOrInDps) lastInDps = Environment.TickCount64;
        // there can be a few frames between one dps and the next
        else if (lastInDps != 0 && Environment.TickCount64 - lastInDps > 400)
        {
            adjust.Open = false;
            lastInDps = 0;
        }
    }

    /// <summary>how far the tabs are from the window</summary>
    public (float Adjust, float Actors) Edges { get; private set; }

    /// <summary>what's out, so a small window can go below it</summary>
    public (Vector2 At, Vector2 Size)? Out(Vector2 at, Vector2 size)
    {
        if (slabsBottom <= at.Y) return null;
        var w = Widest + TabUnits * S;
        return (new Vector2(onRight ? at.X + size.X : at.X - w, at.Y), new Vector2(w, slabsBottom - at.Y));
    }

    private float slabsBottom;
    private float Widest => MathF.Max(Edges.Adjust, Edges.Actors);

    /// <summary>how far down its tabs reach</summary>
    public float TabsEnd { get; private set; }

    private float lowest;

    /// <summary>both start closed next time</summary>
    public void Close()
    {
        adjust.Close();
        actors.Close();
        Edges = default;
        lowest = 0;
    }

    /// <summary>the corners are square where something is out</summary>
    public void Join(Vector2 at, Vector2 size)
    {
        var bottom = lowest >= at.Y + size.Y - ImGui.GetStyle().WindowRounding;
        if (adjust.Visible || (bottom && actors.Visible)) Theme.SquareCorners(ImGui.GetWindowDrawList(), at, size, onRight, adjust.Visible, bottom);
    }

    /// <summary>
    /// right is the side away from the main window, null for wherever there's room. returns true when a
    /// title strip was grabbed to move the window
    /// </summary>
    public bool Draw(Vector2 at, Vector2 size, bool? right, bool off, bool debugging, ImGuiWindowPtr window, bool focused)
    {
        files?.Draw();
        // the tour shows made up ones
        demo = Ui.Tutorial.Showing("dpsactors");
        noWrites = Testing || debugging || demo;
        var view = ImGui.GetMainViewport();
        bool Room(bool r) => r ? at.X + size.X + Reach <= view.Pos.X + view.Size.X : at.X - Reach >= view.Pos.X;
        onRight = right ?? false;
        if (!Room(onRight) && Room(!onRight)) onRight = !onRight;

        // not in gpose, a posing tool does that
        var canAdjust = !slappy.InGpose || Testing;
        var canActors = slappy.HasActors || Testing;
        adjust.Open &= canAdjust;
        actors.Open &= canActors;
        var (wantAdjust, wantActors) = (adjust.Open || Testing, actors.Open || Testing || demo);

        var full = Full;
        adjust.Shown = MathF.Round(full * adjust.Out.Step(wantAdjust ? 100 : 0) / 100);
        actors.Out.Step(wantActors ? 100 : 0);
        actors.Shown = MathF.Round(full * actors.Out.At / 100);

        var pushed = T.PushWindow("DPS slab");
        var strip = ImGui.GetFrameHeight();
        var pad = ImGui.GetStyle().WindowPadding;
        var bar = at.Y + strip;
        if (adjust.Content <= 0) adjust.Content = 4 * H + 3 * ImGui.GetStyle().ItemSpacing.Y + CardPadY * 2;
        var inCard = T.Cards;
        if (actors.Content <= 0) actors.Content = (inCard ? 2 * H + ImGui.GetStyle().ItemSpacing.Y : H) + CardPadY * 2;
        var adjustTall = MathF.Round(strip + pad.Y * 2 + adjust.Content);
        // right under the other tab
        var under = canAdjust ? bar + TabStep * S : bar;
        var actorsTop = MathF.Round(under + (MathF.Max(under, at.Y + adjustTall) - under) * adjust.Out.At / 100);
        var actorsHead = inCard ? pad.Y + (MathF.Max(0, CardGap - pad.Y) - pad.Y) * adjust.Out.At / 100 : strip + pad.Y;
        var want = MathF.Round(actorsHead) + pad.Y + actors.Content;
        var most = MathF.Max(at.Y + size.Y - actorsTop, 200 * S);   // scrolls past the window's end
        var actorsTall = MathF.Round(MathF.Min(actors.Height.Step(want, !actors.Visible), most));

        var grabbed = false;
        var slabFocused = false;
        lowest = 0;
        if (actors.Visible)
        {
            lowest = actorsTop + actorsTall;
            grabbed |= Panel("##dpsactors", actors, at, size, actorsTop, actorsTall, want <= most, 1 - adjust.Out.At / 100, 1, focused, ref slabFocused, inCard ? null : ActorsTitle,
                w =>
                {
                    BeginCard(T.Receive, w);
                    if (inCard) ActorsTitle(w);
                    ActorsBody(w);
                }, MathF.Round(actorsHead));
        }
        if (adjust.Visible)
        {
            // ends where the actors start
            var tall = actors.Visible ? MathF.Min(adjustTall, actorsTop - at.Y) : adjustTall;
            lowest = MathF.Max(lowest, at.Y + tall);
            grabbed |= Panel("##dpsadjust", adjust, at, size, at.Y, tall, true, 1, 1 - (actors.Visible ? actors.Out.At / 100 : 0), focused, ref slabFocused,
                w => AdjustTitle(w, off), w => { BeginCard(T.DpsWindow, w); AdjustBody(w, off); });
        }

        Edges = (adjust.Shown, actors.Shown);
        float X(float shown) => onRight ? at.X + size.X + shown : at.X - shown;
        if (canAdjust)
            slabFocused |= Tab("##dpsadjusttab", adjust, X(Edges.Adjust), bar + 4 * S, null);
        // at the window while it's closed
        if (canActors) slabFocused |= Tab("##dpsactorstab", actors, X(Edges.Actors), actorsTop + 4 * S, FontAwesomeIcon.User);
        TabsEnd = canActors && !actors.Visible ? actorsTop - at.Y + (TabHeight + 10) * S : 0;
        // a docked window goes under the lowest tab
        slabsBottom = MathF.Max(lowest, MathF.Max(canActors ? actorsTop + (4 + TabHeight) * S : 0, canAdjust ? bar + (4 + TabHeight) * S : 0));
        Theme.PopWindowStyle(pushed);
        var isOut = adjust.Visible || actors.Visible;
        attached.Stack(window, focused, slabFocused, isOut && !wasOut, "##dpsadjust", "##dpsactors", "##dpsadjusttab", "##dpsactorstab");
        wasOut = isOut;
        return grabbed;
    }

    private const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBackground |
                                           ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse;

    private static void PushBare()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
    }

    private bool Tab(string id, Slab slab, float edge, float y, FontAwesomeIcon? icon)
    {
        var tab = new Vector2(TabUnits, TabHeight) * S;
        ImGui.SetNextWindowPos(new Vector2(onRight ? edge : edge - tab.X, y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(tab, ImGuiCond.Always);
        PushBare();
        var shown = ImGui.Begin(id, Flags);
        ImGui.PopStyleVar(3);
        var focused = ImGui.IsWindowFocused();
        if (shown)
        {
            var p = ImGui.GetWindowPos();
            ImGui.SetCursorScreenPos(p);
            if (ImGui.InvisibleButton("##tab", tab)) slab.Open = !slab.Open;
            if (icon != null) Ui.Tutorial.Mark("dpsactors", p, p + tab);
            var open = slab.Open;
            var hovered = ImGui.IsItemHovered();
            var draw = ImGui.GetWindowDrawList();
            var pink = icon != null && T.ColouredHeadings;
            var fill = pink ? T.Receive.Lit : T.Cards ? Theme.Opaque(T.CardBg) : T.ButtonBg;
            if (hovered) fill = pink ? Theme.Hover(fill) : T.Cards ? T.Washed(fill, 0.08f) : T.ButtonHover;
            draw.AddRectFilled(p, p + tab, Theme.U32(fill), 8 * S, onRight ? ImDrawFlags.RoundCornersRight : ImDrawFlags.RoundCornersLeft);
            // the arrow points to where it will go
            var glyph = icon is { } i && !open ? i : onRight == open ? FontAwesomeIcon.ChevronLeft : FontAwesomeIcon.ChevronRight;
            CentredIcon(draw, p + tab / 2, glyph, pink ? T.OnFill : T.TileText);
            Tip(icon != null ? open ? Words.PutActorsAway : Words.ActorsTab
                : open ? Words.PutAdjustAway : Words.AdjustPosition + "\n" + Words.AdjustPositionTip);
        }
        ImGui.End();
        return focused;
    }

    /// <summary>slides out from behind the window. fits means no scrollbar, roundTop 0 when something is right above</summary>
    private bool Panel(string id, Slab slab, Vector2 at, Vector2 size, float y, float tall, bool fits, float roundTop, float roundBottom, bool windowFocused,
        ref bool slabFocused, Action<float>? title, Action<float> body, float head = 0)
    {
        var full = Full;
        var shown = slab.Shown;
        var pad = ImGui.GetStyle().WindowPadding;
        var strip = title != null ? ImGui.GetFrameHeight() : 0;
        if (head <= 0) head = strip + pad.Y;
        if (tall < 1) return false;
        ImGui.SetNextWindowPos(new Vector2(onRight ? at.X + size.X : at.X - shown, y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(shown, tall), ImGuiCond.Always);
        PushBare();
        var open = ImGui.Begin(id, Flags);
        ImGui.PopStyleVar(3);
        slabFocused |= ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        var grabbed = false;
        // halfway out nothing has its room yet
        var measuring = Fit.Measuring;
        Fit.Measuring = measuring && shown >= full && !slab.Height.Moving && !adjust.Out.Moving;
        if (open)
        {
            var x = onRight ? shown - full : 0;
            var p = ImGui.GetWindowPos();
            T.Slab(ImGui.GetWindowDrawList(), p + new Vector2(x, 0), new Vector2(full, tall), strip, onRight, windowFocused, roundTop, roundBottom);
            // the whole slab lights up, so the tutorial box keeps clear of it
            if (ReferenceEquals(slab, actors)) Ui.Tutorial.Mark("dpsactorsslab", p + new Vector2(x, 0), p + new Vector2(x + full, tall));

            left = x + pad.X + CardPad;
            ImGui.SetCursorPos(new Vector2(left, 0));
            title?.Invoke(full - (pad.X + CardPad) * 2);
            grabbed = ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows) && !ImGui.IsAnyItemHovered() &&
                      ImGui.GetMousePos().Y < p.Y + (title != null ? strip : head + CardPadY + H);

            // its full height, so it's uncovered and not squeezed
            var room = fits ? slab.Content : MathF.Max(1, tall - head - pad.Y);
            ImGui.SetCursorPos(new Vector2(x + pad.X, head));
            using var child = ImRaii.Child("##body", new Vector2(full - pad.X * 2, room), false,
                ImGuiWindowFlags.NoBackground | (fits ? ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse : 0));
            if (child)
            {
                var w = ImGui.GetContentRegionAvail().X - CardPad * 2;
                PadIn();
                left = ImGui.GetCursorPosX();
                body(w);
                EndCard(rule: false, last: true);
                slab.Content = ImGui.GetCursorPosY() - (T.Cards ? 0 : ImGui.GetStyle().ItemSpacing.Y);
                PadOut();
            }
        }
        ImGui.End();
        Fit.Measuring = measuring;
        return grabbed;
    }

    private float left;

    private static readonly (int Axis, string Label)[] Axes =
    {
        (1, Words.AdjustUpDown), (2, Words.AdjustBackForward), (0, Words.AdjustLeftRight), (3, Words.AdjustTurn),   // to X Y Z W
    };

    private (bool Ready, Vector4 Value) Adjusted(bool off)
    {
        var ready = slappy.AdjustReady && !off || Testing;
        return (ready, ready && !Testing ? slappy.Adjust : Vector4.Zero);
    }

    private void AdjustTitle(float w, bool off)
    {
        var (ready, value) = Adjusted(off);
        RowText(Words.AdjustPosition);
        Tip(ready ? Words.AdjustPositionTip : Words.AdjustNotReady);
        ImGui.SameLine(left + w - H);
        if (Icon("##reset", FontAwesomeIcon.UndoAlt, ready ? Words.AdjustReset : Words.AdjustNotReady, ready && value != Vector4.Zero) && !noWrites) slappy.SetAdjust(Vector4.Zero);
    }

    private void AdjustBody(float w, bool off)
    {
        var (ready, value) = Adjusted(off);
        if (Movers(ref value, w, ready, ready ? Words.AdjustDragTip : Words.AdjustNotReady) && !noWrites) slappy.SetAdjust(value);
    }

    private bool Movers(ref Vector4 value, float w, bool ready, string tip)
    {
        var changed = false;
        foreach (var (axis, label) in Axes)
        {
            ImGui.SetCursorPosX(left);
            var v = value[axis];
            using (ImRaii.Disabled(!ready))
            {
                var moved = axis == 3 ? DragBar("##turn", label, ref v, 0.1f, -180, 180, "%.1f°", w) : DragBar($"##move{axis}", label, ref v, 0.05f, -100, 100, Cm, w);
                if (ready && ImGui.IsItemClicked(ImGuiMouseButton.Right))
                {
                    v = 0;
                    moved = true;
                }
                if (moved)
                {
                    value[axis] = v;
                    changed = true;
                }
            }
            Tip(tip);
        }
        return changed;
    }

    private static readonly Actor[] SampleActors =
    {
        new(1, "Clone of you", false, true, true, true, true, true, true), new(2, "Alexandrine Delacroix", true, true, false, false, false, false, false),
    };

    private bool demo;

    private ActorState State() => Testing || demo
        ? new ActorState(SampleActors, new ActorDetail(SampleActors[0], false, Vector3.Zero, 0, 0, ""), "Reading the file...", false, true)
        : slappy.Actors();

    private void ActorsTitle(float w)
    {
        Heading(Words.Actors, T.Receive);
        Tip(Words.ActorsTip);
        if (!State().Controlling) return;
        ImGui.SameLine(left + w - Fit.Width(Words.ControllingActor));
        RowText(Words.ControllingActor, colour: T.Bad);
        Tip(Words.ControllingActorTip);
    }

    private void ActorsBody(float w)
    {
        var state = State();
        var posing = slappy.InGpose;
        ImGui.SetCursorPosX(left);
        if (Button("##spawn", FontAwesomeIcon.Plus, Words.SpawnActor, new Vector2(w, H), enabled: !state.Full)) ImGui.OpenPopup("##actorpick");
        Tip(state.Full ? Words.ActorsFull : Words.SpawnActorTip);
        SpawnPopup();

        foreach (var a in state.All)
        {
            using var id = ImRaii.PushId((int)a.Address);
            ImGui.SetCursorPosX(left);
            var picked = state.Picked?.One.Address == a.Address;
            var room = w - H - Gap;
            var after = a.Reading ? " (" + Words.ReadingFile + ")" : "";
            var name = Fit.Phrase("", a.Name, after, room - Pad * 2, out var cut);
            if (Button("##pick", null, name, new Vector2(room, H), lit: picked, accent: T.Receive) && !noWrites) slappy.PickActor(picked ? 0 : a.Address);
            Tip((cut ? a.Name + "\n" : "") + (picked ? Words.UnpickActorTip : posing ? Words.PickActorPoseTip : Words.PickActorTip) +
                (a.CanTarget ? "" : "\n" + Words.CantTargetActor));
            ImGui.SameLine(0, Gap);
            if (Icon("##remove", FontAwesomeIcon.Times, Words.RemoveActor) && !noWrites) slappy.RemoveActor(a.Address);
        }
        if (state.Said.Length > 0) Note(state.Said, w);
        if (state.Picked is not { } p)
        {
            if (state.All.Count > 0)
            {
                Fit.CheckWrapped(Words.PickAnActor, w, 2);
                Note(Words.PickAnActor, w);
            }
            return;
        }

        ImGui.SetCursorPosX(left);
        var half = (w - Gap) / 2;
        var one = p.One;
        if (Button("##anim", null, one.Posed ? Words.FreeAnim : Words.SetAnim, new Vector2(half, H)) && !noWrites) slappy.SetActorAnim(one.Address, !one.Posed);
        Tip(one.Posed ? Words.FreeAnimTip : Words.SetAnimTip);
        ImGui.SameLine(0, Gap);
        if (Button("##look", null, one.TargetsYou ? Words.UntargetYou : Words.TargetYou, new Vector2(half, H)) && !noWrites)
            slappy.SetActorTargetsYou(one.Address, !one.TargetsYou);
        Tip(one.TargetsYou ? Words.UntargetYouTip : Words.TargetYouTip);
        if (one.CopyOfYou)
        {
            ImGui.SetCursorPosX(left);
            if (Button("##update", null, Words.UpdateLook, new Vector2(w, H), enabled: one.LookReady) && !noWrites) slappy.RenewActorLook(one.Address);
            Tip(Words.UpdateLookTip);
        }
        if (!posing)
        {
            ImGui.SetCursorPosX(left);
            var controls = one.Controls;
            Fit.Check(Words.ActorControls, w - BoxWidth);
            if (Check(Words.ActorControls, ref controls) && !noWrites) slappy.SetActorControls(one.Address, controls);
            Tip(Words.ActorControlsTip);
        }

        // in gpose the dps settings have their own section for this
        ImGui.SetCursorPosX(left);
        if (Opener("##offset", Words.ActorOffset, new Vector2(posing ? w : half, H), part == Words.ActorOffset)) part = part == Words.ActorOffset ? null : Words.ActorOffset;
        Tip(Words.ActorOffsetTip);
        if (!posing)
        {
            ImGui.SameLine(0, Gap);
            if (Opener("##scene", Words.DpsScene, new Vector2(half, H), part == Words.DpsScene)) part = part == Words.DpsScene ? null : Words.DpsScene;
            Tip(Words.DpsSceneTip);
        }
        if (part == Words.ActorOffset || Testing) OffsetPart(p, w);
        if ((part == Words.DpsScene || Testing) && !posing) ScenePart(w);
    }

    private void SpawnPopup()
    {
        using var popup = ImRaii.Popup("##actorpick");
        if (!popup) return;
        if (ImGui.Selectable(Words.CloneOfYou) && !noWrites) slappy.SpawnActor(null);
        if (!ImGui.Selectable(Words.FromMcdf) || noWrites) return;
        files ??= new FileDialogManager();
        files.OpenFileDialog(Words.PickMcdf, "MCDF{.mcdf}", (ok, path) =>
        {
            if (ok && !string.IsNullOrEmpty(path)) slappy.SpawnActor(path);
        });
    }

    private void OffsetPart(ActorDetail p, float w)
    {
        using var id = ImRaii.PushId("offset");
        var free = !p.Led;
        var value = p.Shift;
        var tip = free ? Words.AdjustDragTip : Words.ActorLed;
        if (Movers(ref value, w, free, tip) && !noWrites) slappy.SetActorOffset(p.One.Address, new Vector3(value.X, value.Y, value.Z), value.W);
        ImGui.SetCursorPosX(left);
        var crouch = p.Crouch;
        using (ImRaii.Disabled(!free))
        {
            var moved = Bar("##crouch", Words.Crouch, ref crouch, 0, 100, "%.0f %%", w);
            if (free && ImGui.IsItemClicked(ImGuiMouseButton.Right))
            {
                crouch = 0;
                moved = true;
            }
            if (moved && !noWrites) slappy.SetActorCrouch(p.One.Address, crouch);
        }
        Tip(tip);
    }

    private void ScenePart(float w)
    {
        using var id = ImRaii.PushId("scene");
        var cast = new List<Person>();
        if (Testing) cast.AddRange(SampleActors.Select(a => new Person(a.Address, a.Name)));
        else
        {
            if (slappy.Self is { } self) cast.Add(new Person(self.Actor, Words.You));
            cast.AddRange(slappy.PoseCharacters());
        }
        string NameOf(nint who) => cast.FirstOrDefault(c => c.Actor == who)?.FullName ?? "...";
        if (cast.All(c => c.Actor != giver)) giver = cast.FirstOrDefault()?.Actor ?? 0;
        if (cast.All(c => c.Actor != receiver)) receiver = cast.FirstOrDefault(c => c.Actor != giver)?.Actor ?? 0;
        var column = new[] { Words.Giver, Words.Receiver, Words.Spot }.Max(Fit.Width) + Gap * 2;
        void Pick(string label, ref nint who)
        {
            Label(label, column);
            ImGui.SetNextItemWidth(w - column);
            using var combo = Combo("##" + label, Fit.Phrase("", NameOf(who), "", w - column - ImGui.GetFrameHeight() - FramePadX * 2, out _));
            if (!combo) return;
            foreach (var c in cast)
                if (ImGui.Selectable(c.FullName + "##" + c.Actor, c.Actor == who)) who = c.Actor;
        }
        Pick(Words.Giver, ref giver);
        Pick(Words.Receiver, ref receiver);
        Label(Words.Spot, column);
        ImGui.SetNextItemWidth(w - column);
        place = Math.Clamp(place, 0, Words.PoseActs.Length - 1);
        using (var combo = Combo("##spot", Words.PoseActs[place].Name))
            if (combo) DpsGpose.ActItems(slappy, ref place, NameOf(receiver), NameOf(giver));
        Tip(DpsGpose.ActTip(place, NameOf(receiver), NameOf(giver)));

        ImGui.SetCursorPosX(left);
        var half = (w - Gap) / 2;
        var ok = giver != 0 && receiver != 0 && (giver != receiver || Words.PoseActs[place].Place is 3 or 4) && DpsGpose.ActWhy(slappy, place) == null;
        if (Button("##add", null, Words.Add, new Vector2(half, H), enabled: ok) && !noWrites)
        {
            if (slappy.GetSetting("DpsOn", true) is false) slappy.SetSetting("DpsOn", true, true);
            DpsGpose.AddAct(slappy, giver, receiver, place);
        }
        Tip(Words.SceneAddTip);
        ImGui.SameLine(0, Gap);
        var poses = Testing ? new[] { new PosePair(0, 1, 2, 3, null) } : slappy.Poses();
        if (Button("##clear", null, Words.ClearAll, new Vector2(half, H), enabled: poses.Count > 0) && !noWrites) slappy.ClearPoses();
        Tip(Words.ClearAllTip);
        foreach (var pose in poses)
        {
            using var row = ImRaii.PushId(pose.Index);
            ImGui.SetCursorPosX(left);
            if (Icon("##x", FontAwesomeIcon.Times, Words.PoseRemoveTip) && !noWrites) slappy.RemovePose(pose.Index);
            ImGui.SameLine(0, Gap);
            var who = NameOf(DpsGpose.Other(pose)) + " > " + NameOf(DpsGpose.Whose(pose));
            var spot = Words.PoseActs[DpsGpose.ActOf(pose)].Name;
            RowText(Fit.Phrase("", who, ": " + spot, w - H - Gap, out var cut));
            if (cut) Tip(who + ": " + spot);
        }
    }

    private void Label(string text, float column)
    {
        ImGui.SetCursorPosX(left);
        RowText(text);
        Fit.Check(text, column);
        ImGui.SameLine(left + column);
    }

    private void Note(string text, float w)
    {
        ImGui.SetCursorPosX(left);
        ImGui.PushTextWrapPos(left + w);
        TxtDim(text);
        ImGui.PopTextWrapPos();
    }
}
