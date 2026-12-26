using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Windows;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

// sync, auto pair, pair sounds and permissions, as icons on the sync card
public sealed partial class SyncView
{
    private const string AllSounds = "PairAudio.All", CodeSounds = "PairAudio.Direct", AutoSounds = "PairAudio.Auto";
    private static float SwitchesWidth => H * 4 + Gap * 3;

    private bool On(string field) => Test != null || slappy.GetSetting(field, true) is true;

    private void Switches(bool on, bool off)
    {
        if (Icon("##sync", FontAwesomeIcon.Wifi, on ? Words.SyncOnTip : Words.TurnOnSync + ": " + Words.TurnOnSyncTip, !off, lit: on, accent: T.Sync) && Test == null)
            slappy.SetSync(!on);
        ImGui.SameLine(0, Gap);
        var found = Found;
        var auto = On("AutoPair");
        if (Icon("##auto", FontAwesomeIcon.UserPlus, !on ? Words.SyncIsOff : Words.AutoPairTip(auto, found) + (auto && found.Count == 0 ? "\n" + Words.NoSyncPlugin : ""),
                on && !off, lit: on && auto, accent: T.Sync) && Test == null) slappy.SetAutoPair(!auto);
        ImGui.SameLine(0, Gap);
        Sounds("##sounds", AllSounds, on && !off, on ? null : Words.SyncIsOff, Words.PairSoundsTip);
        ImGui.SameLine(0, Gap);
        // no circle, it opens a menu and isn't on or off
        var open = Bare("##permissions", FontAwesomeIcon.ShieldAlt, Words.PermissionsTip, off ? null : T.Heading(T.Sync), !off);
#if SELFTEST
        if (Test != null && !permissionsTested) open = permissionsTested = true;
#endif
        if (open) ImGui.OpenPopup("##permissionsmenu");
        Permissions();
    }

#if SELFTEST
    private bool permissionsTested;
#endif

    /// <summary>blue while they're heard. why greys it, small is only the icon</summary>
    private void Sounds(string id, string field, bool enabled, string? why, Func<bool, string> tip, bool small = false)
    {
        var has = Test != null || slappy.HasSetting(field);
        var heard = !has || On(field);
        var icon = heard && enabled ? FontAwesomeIcon.VolumeUp : FontAwesomeIcon.VolumeMute;
        var text = why ?? (has ? tip(heard) : Words.MissingSetting);
        var clicked = small ? Bare(id, icon, text, heard ? T.Heading(T.Sync) : null, enabled && has, small: true)
            : Icon(id, icon, text, enabled && has, lit: heard && enabled && has, accent: T.Sync);
        if (clicked && Test == null) slappy.SetSetting(field, !heard, main: true);
    }

    private static float PermissionsW => 236 * S;
    private static float PermissionsCol => 94 * S;

    private void Permissions()
    {
        ImGui.SetNextWindowSize(new Vector2(PermissionsW + ImGui.GetStyle().WindowPadding.X * 2, 0));
        using var popup = ImRaii.Popup("##permissionsmenu");
        if (!popup) return;
        Txt(Words.Permissions);
        Tip(Words.PermissionsAbout);
        ImGui.SameLine(0, Gap);
        TxtDim("(?)");
        Tip(Words.PermissionsAbout);
        Grid(PermissionsW, PermissionsCol, 24 * S, missingWords: false);
        ImGui.Dummy(new Vector2(1, 2 * S));
        var has = slappy.HasSetting("ConsentNotifications");
        var pick = slappy.GetSetting("ConsentNotifications", true) is Enum e ? Convert.ToInt32(e) : 0;
        var about = has ? Words.PermissionRequestsTip : Words.MissingSetting;
        var x0 = ImGui.GetCursorPosX();
        ImGui.AlignTextToFramePadding();
        TxtDim(Words.RequestsShort);
        Tip(about);
        var label = Fit.Width(Words.RequestsShort) + Gap * 2;
        ImGui.SameLine(x0 + label);
        using (ImRaii.Disabled(!has))
            if (Choice("##requests", Words.RequestWays, ref pick, PermissionsW - label, new[] { Words.ToastRequests + "\n" + about, Words.WindowRequests + "\n" + about })
                && has && Test == null) slappy.SetSetting("ConsentNotifications", pick, true);
    }

    /// <summary>the consent page: the grid with its explanations</summary>
    public void ConsentGrid(float width, float col)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        TxtDim(Words.ConsentIntro);
        ImGui.PopTextWrapPos();
        ImGui.Dummy(new Vector2(1, Gap));
        Grid(width, col, ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.Y, missingWords: true);
        ImGui.Dummy(new Vector2(1, Gap));
        TxtDim(Words.PairsOwnChoices);
        ImGui.SameLine(0, Gap);
        TxtDim("(?)");
        Tip(Words.PairsOwnChoicesTip);
    }

    private static readonly FontAwesomeIcon[] ConsentIcons = { FontAwesomeIcon.Check, FontAwesomeIcon.Question, FontAwesomeIcon.Times };

    /// <summary>green check, yellow question mark or red cross. only the picked one is filled</summary>
    private static bool ConsentDot(int i, Vector2 centre, bool picked)
    {
        var size = 20 * S;
        ImGui.SetCursorScreenPos(centre - new Vector2(size, size) / 2);
        var clicked = ImGui.InvisibleButton("##c" + i, new Vector2(size, size));
        var hovered = ImGui.IsItemHovered();
        var fill = Theme.ConsentFills[i];
        var bg = picked ? hovered ? Theme.Hover(fill) : fill : hovered ? T.WellHover : T.Well;
        RoundIcon(ImGui.GetWindowDrawList(), centre, size, ConsentIcons[i], bg, picked ? T.OnFill : hovered ? T.TextDim : T.TextOff);
        return clicked && !picked;
    }

    /// <summary>allow, ask or deny for each thing</summary>
    private void Grid(float width, float col, float rowH, bool missingWords)
    {
        var x0 = ImGui.GetCursorPosX();
        var cell = ConsentCell(width, col);
        var heads = new[] { (Words.Allow, Words.AllowTip), (Words.Ask, Words.AskTip), (Words.Deny, Words.DenyTip) };
        for (var i = 0; i < 3; i++)
        {
            var x = x0 + col + cell * i + (cell - Fit.Width(heads[i].Item1)) / 2;
            if (i == 0) ImGui.SetCursorPosX(x); else ImGui.SameLine(x);
            TxtDim(heads[i].Item1);
            Tip(heads[i].Item2);
        }
        ImGui.SetCursorPosX(x0);
        var top = ImGui.GetCursorScreenPos();
        var line = ImGui.GetTextLineHeight();
        var row = -1;
        bool B(string field) => slappy.GetSetting(field, true) is true;
        void Write(string field, bool value) { if (Test == null) slappy.SetSetting(field, value, main: true); }
        foreach (var (label, kind, tip) in Words.ConsentRows.Where(r => MainWindow.AdultOn || !Words.AdultConsent(r.Kind)))
        {
            row++;
            using var id = ImRaii.PushId(kind);
            var mid = top.Y + row * rowH + rowH / 2;
            ImGui.SetCursorScreenPos(new Vector2(top.X, mid - line / 2));
            Txt(label);
            Tip(tip);
            void Dim(string text, float x, string? why)
            {
                ImGui.SetCursorScreenPos(new Vector2(x, mid - line / 2));
                TxtDim(text);
                Tip(why);
            }
            var emotes = kind == Words.EmotesKind || kind == Words.AnimKind;   // one setting with three values
            var okField = emotes ? kind == Words.AnimKind ? "AnimSync" : "PairEmotes" : $"Def{kind}Ok";
            var denyField = $"AutoDeny{kind}";
            var touch = kind == "Touch";
            if (!slappy.HasSetting(okField))
            {
                Dim(missingWords ? Words.MissingSetting : "-", top.X + col, Words.MissingSetting);
                continue;
            }
            var ok = B(okField);
            var deny = !touch && !emotes && slappy.HasSetting(denyField) && B(denyField);
            var state = emotes ? kind == Words.AnimKind ? slappy.AnimSync : slappy.PairEmotes : touch ? ok ? 0 : 2 : ok && !deny ? 0 : deny && !ok ? 2 : 1;
            for (var i = 0; i < 3; i++)
            {
                var x = top.X + col + cell * i + cell / 2;
                if (touch && i == 1)
                {
                    Dim("-", x - Fit.Width("-") / 2, Words.TouchNoAsk);
                    continue;
                }
                if (ConsentDot(i, new Vector2(MathF.Round(x), MathF.Round(mid)), state == i))
                {
                    if (!emotes) Write(okField, i == 0);
                    else if (Test == null) slappy.SetSetting(okField, i, main: true);
                    if (!touch && !emotes && slappy.HasSetting(denyField)) Write(denyField, i == 2);
                }
                Tip(heads[i].Item1 + "\n" + heads[i].Item2);
            }
        }
        ImGui.SetCursorScreenPos(top + new Vector2(0, (row + 1) * rowH));
        ImGui.Dummy(new Vector2(width, 0));
    }

    private PairChoices Defaults => Test != null ? new PairChoices(false, false, false, false, false, false, true) : slappy.DefaultChoices;

    private static float PairCol => 90 * S;

    /// <summary>
    /// slappy only stores allowed or not for a pair. not allowed is refused where your own default is deny, else you're
    /// asked, so the second button shows which. returns the new choices after a click
    /// </summary>
    private PairChoices? PairGrid(PairChoices c, float width)
    {
        PairChoices? next = null;
        var d = Defaults;
        var x0 = ImGui.GetCursorPosX();
        var cell = (width - PairCol) / 2;
        var rowH = 24 * S;
        var line = ImGui.GetTextLineHeight();
        var heads = new[] { (Words.Allow, Words.AllowTip), (Words.Otherwise, Words.OtherwiseTip) };
        for (var i = 0; i < 2; i++)
        {
            var x = x0 + PairCol + cell * i + (cell - Fit.Width(heads[i].Item1)) / 2;
            if (i == 0) ImGui.SetCursorPosX(x); else ImGui.SameLine(x);
            TxtDim(heads[i].Item1);
            Tip(heads[i].Item2);
        }
        ImGui.SetCursorPosX(x0);
        var top = ImGui.GetCursorScreenPos();
        var row = -1;
        foreach (var (label, kind, tip) in Words.ConsentRows.Where(r => r.Kind != Words.EmotesKind && r.Kind != Words.AnimKind && (MainWindow.AdultOn || !Words.AdultConsent(r.Kind))))
        {
            row++;
            using var id = ImRaii.PushId(kind);
            var (ok, usual, flipped) = kind switch
            {
                "Hands" => (c.Hands, d.Hands, c with { Hands = !c.Hands }),
                "Leash" => (c.Leash, d.Leash, c with { Leash = !c.Leash }),
                "Carry" => (c.Carry, d.Carry, c with { Carry = !c.Carry }),
                "Kiss" => (c.Kiss, d.Kiss, c with { Kiss = !c.Kiss }),
                "Undress" => (c.Undress, d.Undress, c with { Undress = !c.Undress }),
                "Dps" => (c.Dps, d.Dps, c with { Dps = !c.Dps }),
                _ => (c.Touch, d.Touch, c with { Touch = !c.Touch }),
            };
            var touch = kind == "Touch";
            var refused = touch || (!usual && Test == null && slappy.HasSetting($"AutoDeny{kind}") && slappy.GetSetting($"AutoDeny{kind}", true) is true);
            var mid = MathF.Round(top.Y + row * rowH + rowH / 2);
            if (ok != usual) OwnBar(top.X, mid);
            ImGui.SetCursorScreenPos(new Vector2(top.X, mid - line / 2));
            Txt(label);
            Tip(tip + (ok != usual ? "\n" + Words.DiffersTip : ""));
            for (var i = 0; i < 2; i++)
            {
                var icon = i == 0 ? 0 : refused ? 2 : 1;
                if (ConsentDot(icon, new Vector2(MathF.Round(top.X + PairCol + cell * i + cell / 2), mid), ok == (i == 0))) next = flipped;
                Tip(i == 0 ? Words.Allow + "\n" + Words.AllowTip
                    : touch ? Words.Deny + "\n" + Words.DenyTip
                    : refused ? Words.Deny + "\n" + Words.PairDenyTip : Words.Ask + "\n" + Words.AskTip);
            }
        }
        ImGui.SetCursorScreenPos(top + new Vector2(0, (row + 1) * rowH));
        ImGui.Dummy(new Vector2(width, 0));
        return next;
    }

    /// <summary>blue, in the window's margin, so the labels stay in line</summary>
    private static void OwnBar(float x, float mid)
    {
        var draw = ImGui.GetWindowDrawList();
        draw.PushClipRectFullScreen();
        draw.AddRectFilled(new Vector2(x - 6 * S, mid - 8 * S), new Vector2(x - 3 * S, mid + 8 * S), Theme.U32(T.Heading(T.Sync)), 1 * S);
        draw.PopClipRect();
    }

    /// <summary>
    /// pair emotes and partner animations under the other permissions. slappy stores all three here, so ask and deny share the second column.
    /// following your default has no bar, their own choice the blue one. right click goes back to the default
    /// </summary>
    private PairChoices? PolicyRow(Row r, bool anim, float width)
    {
        var c = r.Choices;
        PairChoices With(int? policy) => anim ? c with { Anim = policy } : c with { Emotes = policy };
        var (word, about) = anim ? (Words.AnimRow, Words.AnimTip) : (Words.EmotesRow, Words.EmotesTip);
        if (anim && Test == null && slappy.HasPlappy(r.Key) is { } there) about += "\n" + (there ? Words.AnimTheyHave : Words.AnimTheyLack);
        PairChoices? next = null;
        using var id = ImRaii.PushId(anim ? "anim" : "emotes");
        var cell = (width - PairCol) / 2;
        var rowH = 24 * S;
        var line = ImGui.GetTextLineHeight();
        var top = ImGui.GetCursorScreenPos();
        var mid = MathF.Round(top.Y + rowH / 2);
        var has = Test != null || (anim ? slappy.HasAnimSync : slappy.HasPairEmotes);
        var own = anim ? c.Anim : c.Emotes;
        if (own != null) OwnBar(top.X, mid);
        ImGui.SetCursorScreenPos(new Vector2(top.X, mid - line / 2));
        if (has) Txt(word); else TxtDim(word);
        var note = own != null ? Words.EmotesOwn + "\n" + Words.EmotesUseDefaultTip : Words.EmotesFollows;
        Tip(has ? about + "\n" + note : Words.MissingSetting);
        if (!has)
        {
            ImGui.SetCursorScreenPos(new Vector2(top.X + PairCol + (cell - Fit.Width("-")) / 2, mid - line / 2));
            TxtDim("-");
            Tip(Words.MissingSetting);
        }
        else
        {
            var right = own != null && ImGui.IsItemClicked(ImGuiMouseButton.Right);
            var now = own ?? (Test != null ? 1 : anim ? slappy.AnimSync : slappy.PairEmotes);
            var second = top.X + PairCol + cell * 1.5f;
            var heads = new[] { (Words.Allow, Words.AllowTip), (Words.Ask, Words.AskTip), (Words.Deny, Words.DenyTip) };
            for (var i = 0; i < 3; i++)
            {
                var x = i == 0 ? top.X + PairCol + cell / 2 : second + (i == 1 ? -13 : 13) * S;
                // the one your default gives can be picked too, so it stays when the default changes
                if (ConsentDot(i, new Vector2(MathF.Round(x), mid), now == i) || (own == null && now == i && ImGui.IsItemClicked())) next = With(i);
                Tip(heads[i].Item1 + "\n" + heads[i].Item2 + "\n" + note);
                right |= own != null && ImGui.IsItemClicked(ImGuiMouseButton.Right);
            }
            if (right) ImGui.OpenPopup("##emotesdefault");
            using var popup = ImRaii.Popup("##emotesdefault");
            if (popup.Success && ImGui.Selectable(Words.EmotesUseDefault)) next = With(null);
        }
        ImGui.SetCursorScreenPos(top + new Vector2(0, rowH));
        ImGui.Dummy(new Vector2(width, 0));
        return next;
    }

    /// <summary>heard or muted, in the allow and deny colours</summary>
    private static bool SoundDot(bool muted, Vector2 centre, bool picked)
    {
        var size = 20 * S;
        ImGui.SetCursorScreenPos(centre - new Vector2(size, size) / 2);
        var clicked = ImGui.InvisibleButton(muted ? "##muted" : "##heard", new Vector2(size, size));
        var hovered = ImGui.IsItemHovered();
        var fill = Theme.ConsentFills[muted ? 2 : 0];
        var bg = picked ? hovered ? Theme.Hover(fill) : fill : hovered ? T.WellHover : T.Well;
        RoundIcon(ImGui.GetWindowDrawList(), centre, size, muted ? FontAwesomeIcon.VolumeMute : FontAwesomeIcon.VolumeUp, bg, picked ? T.OnFill : hovered ? T.TextDim : T.TextOff);
        return clicked && !picked;
    }

    /// <summary>
    /// the pair's own sounds under their permissions, in the same columns. following the list has no bar, their own
    /// choice the blue one. right click goes back to the list's
    /// </summary>
    private void PairSounds(Row r, float width)
    {
        if (Test == null && !slappy.PairMuteHere) return;
        var cell = (width - PairCol) / 2;
        var rowH = 24 * S;
        var line = ImGui.GetTextLineHeight();
        var top = ImGui.GetCursorScreenPos();
        var mid = MathF.Round(top.Y + rowH / 2);
        var own = Test != null ? null : slappy.PairMuted(r.Key);
        var muted = own ?? (Test == null && slappy.PairListMuted(r.Auto, r.Own));
        if (own != null) OwnBar(top.X, mid);
        ImGui.SetCursorScreenPos(new Vector2(top.X, mid - line / 2));
        Txt(Words.PairSoundsRow);
        var tip = Words.PairSoundsRowTip + (own != null ? "\n" + Words.DiffersTip + "\n" + Words.UseListSoundTip : "");
        Tip(tip);
        var right = own != null && ImGui.IsItemClicked(ImGuiMouseButton.Right);
        for (var i = 0; i < 2; i++)
        {
            var m = i == 1;
            if (SoundDot(m, new Vector2(MathF.Round(top.X + PairCol + cell * i + cell / 2), mid), muted == m) && Test == null && CanEdit)
                slappy.SetPairMuted(r.Key, m, r.Auto ? r.AutoName : null);
            Tip((m ? Words.PairMutedWord : Words.PairHeardWord) + "\n" + tip);
            right |= own != null && ImGui.IsItemClicked(ImGuiMouseButton.Right);
        }
        if (right) ImGui.OpenPopup("##listsound");
        using (var popup = ImRaii.Popup("##listsound"))
            if (popup.Success && ImGui.Selectable(Words.UseListSound) && Test == null) slappy.SetPairMuted(r.Key, null, null);
        ImGui.SetCursorScreenPos(top + new Vector2(0, rowH));
        ImGui.Dummy(new Vector2(width, 0));
    }

    /// <summary>a third of the room, but not much wider than its word</summary>
    private static float ConsentCell(float width, float col)
        => MathF.Min((width - col) / 3, new[] { Words.Allow, Words.Ask, Words.Deny }.Max(Fit.Width) + 48 * S);

    public static void MeasureConsent(float width, float col)
    {
        Fit.CheckWrapped(Words.ConsentIntro, width, 2);
        var cell = ConsentCell(width, col);
        foreach (var h in new[] { Words.Allow, Words.Ask, Words.Deny }) Fit.Check(h, cell);
        foreach (var (label, _, _) in Words.ConsentRows) Fit.Check(label, col - Gap);
        Fit.Check(Words.PairsOwnChoices + " (?)", width);
    }

    private static void MeasurePermissions()
    {
        foreach (var h in new[] { Words.Allow, Words.Ask, Words.Deny }) Fit.Check(h, ConsentCell(PermissionsW, PermissionsCol));
        foreach (var (label, _, _) in Words.ConsentRows) Fit.Check(label, PermissionsCol - Gap);
        foreach (var h in new[] { Words.Allow, Words.Otherwise }) Fit.Check(h, (PermissionsW - PairCol) / 2);
        foreach (var (label, _, _) in Words.ConsentRows) Fit.Check(label, PairCol - 2 * S);
        Fit.Inside("note hint", Words.NoteHint, PermissionsW - Fit.Width(Words.NoteLabel) - Gap * 2 - FramePadX * 2);
        Fit.Check(Words.UseDefaults, PermissionsW - FramePadX * 2);
        Fit.CheckWidth("permission requests", Fit.Width(Words.RequestsShort) + Gap * 2 + Words.RequestWays.Sum(Fit.Width) + 48 * S, PermissionsW);
    }
}
