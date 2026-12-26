using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>slappy's props: a hand, what goes in it, what to do with it. slappy draws the props and its bubble itself</summary>
public sealed partial class PropsWindow : SmallWindow
{
    private const int LipsSpot = 2, WornSpot = 3;
    private readonly Action openSlappyProps;
    private readonly ColourSlab colours = new("props");
    private readonly HashSet<string> opened = new();
    private int hand = 1, phoneWas = -1;
    private string tab = "", mixName = "";
    private bool slowly;

    public PropsWindow(ISlappy slappy, Action openSlappyProps) : base(slappy, Words.PropsTitle, "SlappyHookProps", 300) => this.openSlappyProps = openSlappyProps;

    protected override Accent Accent => Theme.Current.Fun;

    /// <summary>for the self test: 0 a drink, 1 a smoke, 2 nothing, 3 a bag. nothing is written</summary>
    public int? TestHeld { get; set; }

    public override bool Testing => TestHeld != null;

    private bool Live => !Testing && !Debugging;

    public Func<Vector2, Vector2, bool>? Covered { get; set; }

    /// <summary>slappy's bubble opens its window at a hand, or at the lips</summary>
    public void At(int spot)
    {
        hand = Math.Clamp(spot, 0, WornSpot);
        tab = "";
    }

    protected override IEnumerable<string> Labels => new[] { Words.PropLips, Words.PropColour, Words.PropAuto };

    protected override (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (Array.Empty<KeyBlock.KeyLine>(), "/slappy props", Words.NoKeyMacro);

    protected override float WordsNeed() => new[]
    {
        ChoiceNeed(Words.PropSpots), ChoiceNeed(Samples.PropTabs), PillsNeed(0, Words.PropHandles), PillsNeed(0, Words.PropReset, Words.PropAllAway),
        PillsNeed(0, Words.PropLightUp(LongestSmoke), LongestSmoke), PillsNeed(0, LongestProp, LongestProp),
        Fit.Width(Words.PropShare) + BarPad + H + Gap, BarNeed(Words.PropHead, "%.0f %%", 0, 300), BarNeed(Words.PropLips, "%.0f", -100, 100),
        ChoiceNeed(Words.PropFedWays), BarNeed(Words.PropStaysFor, "%.0f s", 1, 30), BarNeed(Words.PropScreenCaffeine, "%.0f %%", 0, 100),
        new[] { Words.PropShare, Words.PropLetIn, Words.PropRealSmokes }.Max(Fit.Width) + BarPad + H + Gap,
        PillsNeed(0, LongestPose, LongestPose), ColourSlab.RowNeed(Words.PropColours, LongestSet), ColourSlab.RowNeed(LongestPart, LongestSet),
        ColourSlab.RowNeed(Words.PropColour, Words.LongestColour), Fit.Width(LongestProp) + (H + Gap) * 2 + BarPad,
    }.Max();

    private const string LongestProp = "Burning cigarette", LongestSmoke = "Burning cigarette", LongestPose = "Over the shoulder", LongestSet = "Pink top, black bottom", LongestPart = "Pipe and bowl";

    private IReadOnlyList<PropShelf> Shelves => Live ? slappy.PropShelves : Samples.PropShelves;

    protected override void Body()
    {
        if (Live && !slappy.HasProps) { Note(Words.MissingFeature); return; }
        if (Live && !slappy.Enabled) { Note(Words.SlappyIsOff); return; }
        if (Live && slappy.PropsReady() is var ready && ready != true) { Note(ready == null ? Words.PropsBroken : Words.PropsLoading); return; }
        if (Fit.Measuring) MeasureTips();

        var phone = Live ? slappy.PhoneSide : -1;
        // the phone came into the hand picked here: on to the other one, where what it held is
        if (phone != phoneWas && phone == hand) hand = 1 - phone;
        phoneWas = phone;

        var spots = !Live || slappy.HasWornProps ? Words.PropSpots : Words.PropSpots[..WornSpot];
        if (hand >= spots.Length) hand = 1;
        var names = Enumerable.Range(0, spots.Length).Select(i => Live ? slappy.PropNameIn(i) : i == hand ? Sample()?.Name : null).ToArray();
        ImGui.SetCursorPosX(left);
        var pick = hand;
        if (Gui.Choice("##propspot", spots, ref pick, W, names.Select((n, i) => Words.PropSpot(i, n ?? (i == phone ? Words.PropPhone : null))).ToArray()))
            At(pick);
        var held = Live ? slappy.PropIn(hand) : Sample();
        if (tab.Length == 0 && held != null) tab = Shelves.FirstOrDefault(s => s.Props.Any(p => p.Type == held.Type))?.Tab ?? "";

        Over(Words.PropSpot(hand, held?.Name ?? (hand == phone ? Words.PropPhone : null)));
        if (held == null) Note(hand == phone ? Words.PropPhoneHand : Words.PropPick);
        else Actions(held);
        // its line is always there, said or not
        var says = !Live ? "" : held != null && slappy.PlacingProp(held) ? Words.PropClickWhere : held != null && slappy.TossingProp(held) ? Words.PropClickToss : slappy.PropSays;
        if (says.Length > 0) Note(says);
        else ImGui.Dummy(new Vector2(1, ImGui.GetTextLineHeight()));

        Line();
        Picker(held, phone);
        Placed(held);

        Line();
        var any = !Live || slappy.AnyProp;
        PillRow(0, ("##prophandles", Words.PropHandles, Words.PropHandlesTip, held != null, () => { if (Live) openSlappyProps(); }, null));
        PillRow(0,
            ("##propreset", Words.PropReset, Words.PropResetTip, held != null && hand < LipsSpot, () => { if (Live && held != null) slappy.ResetPropPose(held, hand); }, null),
            ("##propaway", Words.PropAllAway, null, any, () => { if (Live) slappy.PutPropsAway(); }, null));
        Parts(new[] { new Part(Words.PropFeelsPart, Words.PropFeelsPartTip, Feeling), new Part(Words.PropPairsPart, Words.PropPairsPartTip, WithPairs), KeysPart() });
    }

    private HeldProp? Sample() => TestHeld is 2 ? null : Samples.PropsHeld[TestHeld switch { 1 => 1, 3 => 2, _ => 0 }];

    // ---- what the one in this hand does

    private int cell;

    /// <summary>two next to each other. true on click</summary>
    private bool Cell(string id, string label, string? tip, bool lit = false, bool enabled = true)
    {
        var each = (W - Gap) / 2;
        if (cell % 2 == 0) ImGui.SetCursorPosX(left);
        else ImGui.SameLine(left + each + Gap);
        cell++;
        var clicked = Button(id, null, label, new Vector2(each, H), lit: lit, enabled: enabled, accent: Accent);
        Tip(string.IsNullOrEmpty(tip) ? null : tip);
        return clicked && Live;
    }

    private void Actions(HeldProp p)
    {
        if (p.Capacity > 0) Note(Words.PropHolds(p));
        cell = 0;
        if (p.Doing)
        {
            if (p.Lights is { } burning && Cell("##proplight", Words.PropLightUp(burning), null)) slappy.LightWith(p);
            if (Cell("##propstop", p.Making ? Words.PropStopMaking : Words.PropStop, p.Making ? Words.PropStopMakingTip : null, lit: true)) slappy.StopProp(p);
            return;
        }
        foreach (var use in p.Uses) Use(p, use);
        if (p.Lights is { } other && Cell("##proplight", Words.PropLightUp(other), null)) slappy.LightWith(p);
        if (p.CanPutDown)
        {
            var placing = Live && slappy.PlacingProp(p);
            if (Cell("##propdown", Words.PropPutDown, Words.PropPutDownTip, lit: placing)) slappy.PlaceProp(p, !placing);
        }
        ForThem(p);
        var smoke = p.Kind == "smoke";
        if (p.Burns && !p.Mouth && Cell("##proptoss", Words.PropToss, Words.PropTossTip, lit: Live && slappy.TossingProp(p))) slappy.TossProp(p);
        if (smoke && p.Lit)
        {
            if (!p.Mouth && Cell("##proprest", Words.PropRest, Words.PropRestTip)) slappy.UseProp(p, "RestOn", hand);
            if (Cell("##propout", Words.PropPutOut, null)) slappy.PutOutProp(p);
        }
        if (p.Tops.Count > 0)
        {
            Cell("##proptops", Words.PropToppings, Words.PropToppingsTip, lit: p.Tops.Any(t => t.On));
            if (ImGui.IsItemClicked()) ImGui.OpenPopup("##proptopmenu");
            using var menu = ImRaii.Popup("##proptopmenu");
            if (menu)
                foreach (var top in p.Tops)
                {
                    var on = top.On;
                    if (Check(top.Name + "##top" + top.Bit, ref on) && Live) slappy.DressProp(p, top.Bit, on);
                }
        }
        if (p.PoursOut && !p.Can && p.Fill < 0.98f && Cell("##propfill", Words.PropFill, null)) slappy.FillProp(p);
        if (p.Open)
        {
            Cell("##propadd", Words.PropAdd, Words.PropAddTip);
            if (ImGui.IsItemClicked()) ImGui.OpenPopup("##propaddmenu");
            AddMenu(p);
            if (p.Fill > 0 && Cell("##propstir", Words.PropStir, null)) slappy.StirProp(p);
        }
        if (p.Type == "rp_highball" && Cell("##propfizz", Words.PropFizzy, null, lit: p.Fizzy)) slappy.FizzProp(p, !p.Fizzy);
        if (Cell("##propaway1", Words.PropPutAway, null)) slappy.LetGoProp(p);

        if (smoke) Smoke(p);
        else HeldHow(p, p.Poses);
        if (!smoke && p.Lipping) InLips(p);
        if (p.Paint is { } paint) Paint(p, paint);
        if (p.Breakable) Tick("RpBreaks", Words.PropBreaks, Words.PropBreaksTip, null);
        if (p.Kind == "drink" && !p.Can && p.Capacity > 0) Drink(p);
    }

    private void Use(HeldProp p, PropUse use)
    {
        var drinks = use.Use == "Finish";
        var pours = use.Use == "Pour";
        var clicked = Cell("##propuse" + use.Use, drinks ? Words.PropDrink : use.Name, drinks ? Words.PropDrinkTip : use.Tip);
        if (pours)
        {
            // begun as it's pressed, for as long as it's held
            if (Live && ImGui.IsItemActivated())
            {
                var into = slappy.PourInto(p);
                if (into.Count == 1) slappy.HoldProp(p, use.Use, into[0].Id, ImGui.GetIO().KeyShift);
                else if (into.Count == 0) slappy.SayProp(Words.PropPourNone);
                else ImGui.OpenPopup("##propinto");
            }
            using var popup = ImRaii.Popup("##propinto");
            if (popup)
                foreach (var glass in slappy.PourInto(p))
                    if (ImGui.Selectable($"{glass.Name}, {glass.Fill * 100:0} %##{glass.Id}")) slappy.HoldProp(p, use.Use, glass.Id, false);
            return;
        }
        if (drinks)
        {
            // let go of before it was held: just a sip
            if (Live && ImGui.IsItemActive() && ImGui.IsMouseDown(ImGuiMouseButton.Left) && ImGui.GetIO().MouseDownDuration[0] > 0.25f)
                slappy.HoldProp(p, use.Use, 0, ImGui.GetIO().KeyShift);
            else if (clicked) slappy.SipProp(p);
            return;
        }
        // held down: drawn on until you let go
        if (use.Use == "Puff" && Live && ImGui.IsItemActive() && ImGui.IsMouseDown(ImGuiMouseButton.Left) && ImGui.GetIO().MouseDownDuration[0] > 0.25f)
            slappy.PuffProp(p, hand);
        else if (clicked) hand = slappy.UseProp(p, use.Use, hand);
    }

    private void AddMenu(HeldProp p)
    {
        using var popup = ImRaii.Popup("##propaddmenu");
        if (!popup) return;
        Check(Words.PropSlowly + "##slowly", ref slowly);
        foreach (var (shelf, things) in Live ? slappy.PropThings : Samples.PropThings)
        {
            using var menu = ImRaii.Menu(shelf);
            if (!menu) continue;
            foreach (var (id, name) in things)
            {
                ImGui.Selectable(name + "##" + id, false, ImGuiSelectableFlags.DontClosePopups);
                // from when it's pressed: poured for as long as it is
                if (ImGui.IsItemActivated() && Live) slappy.AddToProp(p, id, slowly);
            }
        }
    }

    private void Smoke(HeldProp p)
    {
        var auto = p.Auto;
        if (ToggleRow("##propauto", Words.PropAuto, ref auto, Words.PropAutoTip) && Live) slappy.SetPropAuto(p, auto);
        SettingBar("RpPuffs", Words.PropPuffs, 40, 250, 100, "%.0f %%", Words.PropPuffsTip, p.Auto ? null : Words.PropAutoFirst);
        if (!p.Mouth) HeldHow(p, SmokePoses);
        InLips(p);
        if (!p.Burns) return;
        SettingBar("RpBurnsFor", Words.PropBurnsFor, 1, 20, 1, "%.1f min", Words.PropBurnsForTip, step: 0.5f);
        SettingBar("RpTossStays", Words.PropStaysFor, 1, 30, 1, "%.0f s", Words.PropStaysForTip, step: 1);
        Tick("RpTossSpent", Words.PropTossSpent, Words.PropTossSpentTip, null);
        Tick("RpRealSmokes", Words.PropRealSmokes, Words.PropRealSmokesTip, null);
    }

    private void InLips(HeldProp p)
    {
        // slappy counts the other way round: 1 is your left
        var aside = -p.Lips * 100;
        var moved = BarRow("##proplips", Words.PropLips, ref aside, -100, 100, "%.0f", Words.PropLipsTip, reset: new ResetTo(0, "%.0f"));
        if ((moved || EditDone) && Live) slappy.SetPropLips(p, MathF.Abs(aside) < 3 ? 0 : -aside / 100, EditDone);
    }

    private void Drink(HeldProp p)
    {
        ImGui.SetCursorPosX(left);
        var ready = (Live ? slappy.PropColours : Samples.PropColours)
            .Select(c => (c.Name, (Vector3?)c.Colour, LeashLookPanel.Same(c.Colour, p.Colour), (Action)(() => Put(c.Colour)))).ToArray();
        var name = ready.FirstOrDefault(c => c.Item3).Name ?? Words.OwnColour;
        colours.Row(new ColourSlab.Menu(Words.PropColour, ready, p.Colour, Put), Words.PropColour, name, p.Colour, W, Words.PropColourTip, null);
        PillRow(0, ("##propkept", Words.PropKept, Words.PropKeptTip, true, () => { mixName = ""; ImGui.OpenPopup("##propkeptmenu"); }, null));
        using var popup = ImRaii.Popup("##propkeptmenu");
        if (!popup) return;
        foreach (var mix in Live ? slappy.PropMixes() : Array.Empty<PropMix>())
        {
            if (ImGui.Selectable(mix.Name)) slappy.ColourProp(p, mix.Colour, mix.Strength, mix.Wakes);
            Tip(Words.PropKeptItemTip);
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) slappy.DropMix(mix.Name);
        }
        var done = Input("##propmixname", Words.PropKeepHint, ref mixName, 32, 150 * S, ImGuiInputTextFlags.EnterReturnsTrue);
        ImGui.SameLine(0, Gap);
        done |= Button("##propmixkeep", null, Words.PropKeep, new Vector2(Fit.Width(Words.PropKeep) + 16 * S, ImGui.GetFrameHeight()), enabled: mixName.Trim().Length > 0);
        if (!done || mixName.Trim().Length == 0 || !Live) return;
        slappy.KeepMix(mixName, p.Colour, p.Strength, p.Wakes);
        ImGui.CloseCurrentPopup();

        void Put(Vector3 c) { if (Live && !LeashLookPanel.Same(c, p.Colour)) slappy.ColourProp(p, c); }
    }

    // ---- what there is to hold

    private int FreeSide(int phone) => hand < LipsSpot ? hand : phone >= 0 ? 1 - phone : slappy.PropNameIn(1) == null ? 1 : 0;

    private void Picker(HeldProp? held, int phone)
    {
        var tabs = (Live ? slappy.PropTabs : Samples.PropTabs).ToArray();
        if (tabs.Length == 0) return;
        var at = Math.Max(0, Array.IndexOf(tabs, tab));
        ImGui.SetCursorPosX(left);
        if (Gui.Choice("##proptab", tabs, ref at, W)) tab = tabs[at];
        var shelves = Shelves.Where(s => s.Tab == tabs[at]).ToList();
        if (shelves.Any(s => s.Props.Any(p => p.Vessel)))
        {
            PillRow(0, ("##propmake", Words.PropMake, phone == hand ? Words.PropPhoneHand : Words.PropMakeTip, phone != hand, () => ImGui.OpenPopup("##propmakemenu"), null));
            MakeMenu(phone);
        }
        foreach (var shelf in shelves)
        {
            var open = opened.Contains(shelf.Title) || Testing;
            ImGui.SetCursorPosX(left);
            if (Button("##propfold" + shelf.Title, open ? FontAwesomeIcon.CaretDown : FontAwesomeIcon.CaretRight, shelf.Title, new Vector2(W, H)) && !opened.Remove(shelf.Title))
                opened.Add(shelf.Title);
            if (!open) continue;
            cell = 0;
            foreach (var prop in shelf.Props)
            {
                var here = held?.Type == prop.Type;
                var pack = prop.Type == "rp_cigarette" && !here;
                var free = phone != hand;
                var tip = !free ? Words.PropPhoneHand : here ? Words.PropPutAway : prop.Vessel ? Words.PropVesselTip : prop.Stands ? Words.PropStandsTip : pack ? Words.PropPackTip : null;
                if (Cell("##prop" + prop.Type, prop.Name, tip, lit: here, enabled: free))
                {
                    if (here) slappy.LetGoProp(held!);
                    else Take(prop.Type, !prop.Vessel);
                }
                if ((prop.Vessel || pack) && free && Live && ImGui.IsItemClicked(ImGuiMouseButton.Right)) Take(prop.Type, prop.Vessel);
            }
        }

        void Take(string type, bool full)
        {
            var side = FreeSide(phone);
            // what stands by itself goes in no hand
            if (!shelves.Any(s => s.Props.Any(p => p.Type == type && p.Stands))) hand = side;
            slappy.TakeProp(type, side, full);
        }
    }

    private void MakeMenu(int phone)
    {
        using var popup = ImRaii.Popup("##propmakemenu");
        if (!popup) return;
        foreach (var shelf in (Live ? slappy.PropDrinks : Samples.PropDrinks).GroupBy(d => d.Shelf))
        {
            using var menu = ImRaii.Menu(shelf.Key);
            if (!menu) continue;
            foreach (var drink in shelf)
            {
                using var ways = ImRaii.Menu(drink.Name + "##" + drink.Id);
                if (!ways) continue;
                foreach (var (name, how, tip) in Words.PropMakeHow)
                {
                    if (ImGui.MenuItem(name) && Live)
                    {
                        hand = FreeSide(phone);
                        slappy.MakeDrink(drink, hand, how);
                    }
                    Tip(tip);
                }
            }
        }
    }

    private void Placed(HeldProp? held)
    {
        var down = Live ? slappy.PropsPlaced() : Samples.PropsHeld;
        if (down.Count == 0) return;
        Over(Words.PropsDown(down.Count));
        foreach (var p in down)
        {
            using var id = ImRaii.PushId((int)p.Id);
            ImGui.SetCursorPosX(left + BarPad);
            RowText(p.Name);
            ImGui.SameLine(left + W - H * 2 - Gap);
            var free = held == null && !p.Doing && hand < LipsSpot;
            if (Icon("##up", FontAwesomeIcon.HandHolding, free ? Words.PropPickUp : Words.PropHandFull, free, accent: Accent) && Live) slappy.PickUpProp(p, hand);
            ImGui.SameLine(0, Gap);
            if (Icon("##gone", FontAwesomeIcon.Times, Words.PropRemove) && Live) slappy.RemoveProp(p);
        }
    }

    // ---- how it's gone to your head

    private void Feeling()
    {
        Note(Live ? slappy.PropFeels + "." : "Tipsy, a little high.");
        PillRow(0, ("##propsober", Words.PropSober, Words.PropSoberTip, true, () => { if (Live) hand = slappy.SoberUp(hand); }, null));
        SettingBar("RpHead", Words.PropHead, 0, 300, 100, "%.0f %%", Words.PropHeadTip);
        SettingBar("RpWears", Words.PropWears, 0, 4, 1, "%.1fx", Words.PropWearsTip);
        Over(Words.PropGroupScreen);
        SettingBar("RpScreenDrunk", Words.PropScreenDrunk, 0, 100, 100, "%.0f %%", Words.PropScreenTip);
        SettingBar("RpScreenHigh", Words.PropScreenHigh, 0, 100, 100, "%.0f %%", Words.PropScreenTip);
        SettingBar("RpScreenCaffeine", Words.PropScreenCaffeine, 0, 100, 100, "%.0f %%", Words.PropCaffeineTip);
        CaffeineLooks();
        var ears = slappy.GetSetting("RpEarsOn", true) is true;
        var seen = Number("RpScreenDrunk", 0) > 0 || Number("RpScreenHigh", 0) > 0 || Number("RpScreenCaffeine", 0) > 0 || ears && Number("RpEars", 0) > 0;
        Tick("RpScreenCalm", Words.PropCalm, Words.PropCalmTip, seen ? null : Words.PropCalmWhy);
        Over(Words.PropGroupSound);
        Tick("RpEarsOn", Words.PropEars, Words.PropEarsTip, null);
        SettingBar("RpEars", Words.PropEarsHow, 5, 100, 100, "%.0f %%", Words.PropEarsHowTip, ears ? null : Words.TurnOnFirst(Words.PropEars));
        Tick("RpEarsAll", Words.PropEarsAll, Words.PropEarsAllTip, ears ? null : Words.TurnOnFirst(Words.PropEars));
        Over(Words.PropGroupOut);
        Tick("RpPassOut", Words.PropOut, Words.PropOutTip, null);
        SettingBar("RpScreenOut", Words.PropBlackout, 0, 100, 100, "%.0f %%", Words.PropBlackoutTip,
            slappy.GetSetting("RpPassOut", true) is false ? Words.TurnOnFirst(Words.PropOut) : null);
        Over(Words.PropGroupBody);
        Tick("RpTipsyBody", Words.PropSway, Words.PropSwayTip, null);
        Tick("RpTipsyWalk", Words.PropWalk, Words.PropWalkTip, slappy.GetSetting("RpTipsyBody", true) is false ? Words.TurnOnFirst(Words.PropSway) : null);
        Tick("RpCaffeineBody", Words.PropJitters, Words.PropJittersTip, null);
    }

    private float Number(string field, float fallback) => slappy.GetSetting(field, true) is { } v ? Convert.ToSingle(v) : fallback;

    /// <summary>why greys it and is its tooltip</summary>
    private void SettingBar(string field, string label, float min, float max, float scale, string format, string? tip, string? why = null, float step = 0)
    {
        why = slappy.HasSetting(field) ? why : Words.MissingSetting;
        var v = Math.Clamp(Number(field, min / scale) * scale, min, max);
        if (!BarRow("##" + field, label, ref v, min, max, format, why ?? tip, why == null, DefaultOf(field, scale, format)) || !Live) return;
        if (step > 0) v = MathF.Round(v / step) * step;
        slappy.SetSetting(field, v / scale, main: true);
    }

    private void Tick(string field, string label, string? tip, string? why)
    {
        why = slappy.HasSetting(field) ? why : Words.MissingSetting;
        var on = slappy.GetSetting(field, true) is true;
        if (ToggleRow("##" + field, label, ref on, why ?? tip, why == null) && Live) slappy.SetSetting(field, on, main: true);
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (DrawnFrame == ImGui.GetFrameCount()) colours.Draw(LastPos, LastSize, Self, Focused, Covered);
    }

    private static void MeasureTips()
    {
        foreach (var t in new[]
                 {
                     Words.PropStandsTip, Words.PropTossTip, Words.PropPuffsTip, Words.PropBurnsForTip, Words.PropStaysForTip, Words.PropTossSpentTip, Words.PropRealSmokesTip, Words.PropBreaksTip,
                     Words.PropColoursTip, Words.PropCaffeineTip, Words.PropEarsTip, Words.PropEarsAllTip, Words.PropOutTip, Words.PropBlackoutTip, Words.PropJittersTip, Words.PropLetInTip,
                     Words.PropVesselTip, Words.PropPackTip, Words.PropDrinkTip, Words.PropPutDownTip, Words.PropRestTip, Words.PropAutoTip, Words.PropLipsTip, Words.PropToppingsTip,
                     Words.PropAddTip, Words.PropHandlesTip, Words.PropResetTip, Words.PropSoberTip, Words.PropHeadTip, Words.PropWearsTip, Words.PropScreenTip, Words.PropCalmTip, Words.PropWalkTip,
                 }.Concat(Words.PropPoses.Select(p => p.Tip)).Concat(Words.PropFedTips).Concat(Words.BagPoses(true).Concat(Words.BagPoses(false)).Select(b => b.Tip)))
            Fit.CheckWrapped(t, 320 * S, 2);
    }
}
