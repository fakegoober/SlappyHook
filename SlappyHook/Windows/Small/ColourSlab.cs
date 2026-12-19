using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>colours that slide out of a window's side, next to the row you clicked</summary>
public sealed class ColourSlab
{
    private static Theme T => Theme.Current;
    private static float S => Gui.S;

    /// <summary>Any adds a picker for any other colour</summary>
    public sealed record Menu(string Title, IReadOnlyList<(string Name, Vector3? Colour, bool Picked, Action Pick)> Colours, Vector3? Now, Action<Vector3>? Any);

    private readonly string id;
    private Menu? menu, next;
    private string? title;
    private float rowY, left, content;
    private Glide slide, height;
    private Vector3? draft;
    private bool wasOut, onRight = true;
    private Attached attached;

    public ColourSlab(string id) => this.id = "##colours" + id;

    /// <summary>what has a colour, and the colour now. why greys it and is its tooltip</summary>
    public void Row(Menu m, string label, string name, Vector3? colour, float width, string tip, string? why, bool held = false)
    {
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, H);
        var draw = ImGui.GetWindowDrawList();
        var clicked = ImGui.InvisibleButton("##row" + label, size) && why == null;
        var hovered = why == null && ImGui.IsItemHovered();
        Tip(why ?? tip);
        if (clicked) title = title == m.Title ? null : m.Title;
        if (held) title = m.Title;
        if (why != null && title == m.Title) title = null;
        var open = title == m.Title;
        if (open)
        {
            next = m;
            rowY = p.Y;
        }
        var ground = T.Cards ? T.Well : T.ButtonBg;
        draw.AddRectFilled(p, p + size, Theme.U32(open ? T.Washed(ground, 0.14f) : hovered ? T.Washed(ground, 0.05f) : ground), 6 * S);
        var text = why != null ? T.TextOff : T.TileText;
        var y = p.Y + (H - ImGui.GetTextLineHeight()) / 2;
        draw.AddText(new Vector2(p.X + 8 * S, y), Theme.U32(why != null ? text : T.TextDim), label);
        var arrow = p.X + size.X - 12 * S;
        CentredIcon(draw, new Vector2(arrow, p.Y + H / 2), open == onRight ? FontAwesomeIcon.AngleLeft : FontAwesomeIcon.AngleRight, text);
        var x = arrow - 10 * S - Fit.Width(name);
        draw.AddText(new Vector2(x, y), Theme.U32(text), name);
        Dot(draw, new Vector2(x - 13 * S, p.Y + H / 2), colour, 6 * S, why != null);
        Fit.CheckWidth(label + " " + name, RowNeed(label, name), width);
    }

    public static float RowNeed(string label, string name) => 8 * S + Fit.Width(label) + Gap * 2 + 20 * S + Fit.Width(name) + 22 * S;

    private static void Dot(ImDrawListPtr draw, Vector2 centre, Vector3? colour, float r, bool faint = false)
    {
        var c = colour is { } dye ? Theme.Dye(dye) : T.NoDye;
        draw.AddCircleFilled(centre, r, Theme.U32(faint ? Theme.Faded(c, 0.4f) : c), 24);
        draw.AddCircle(centre, r, Theme.U32(T.Border), 24, 1 * S);
    }

    /// <summary>after the window's End. covered: something of ours is there already</summary>
    public void Draw(Vector2 at, Vector2 size, ImGuiWindowPtr window, bool focused, Func<Vector2, Vector2, bool>? covered)
    {
        if (next != null)
        {
            if (menu?.Title != next.Title) (content, draft) = (0, null);
            menu = next;
        }
        else if (title != null) title = null;   // its row is gone
        var wanted = next != null;
        next = null;
        var t = slide.Step(wanted ? 100 : 0, window.IsNull) / 100;
        if (t < 0.01f || menu is not { } m)
        {
            wasOut = false;
            return;
        }
        var pushed = T.PushWindow("Colour slab");
        var pad = ImGui.GetStyle().WindowPadding;
        var strip = ImGui.GetFrameHeight();
        var column = MathF.Max(84 * S, MathF.Ceiling(m.Colours.Max(c => Fit.Width(c.Name)) + 32 * S));
        var inner = MathF.Max(column * 2 + Gap, m.Any != null ? 190 * S : 0);
        var full = MathF.Round(inner + (pad.X + CardPad) * 2);
        var shown = MathF.Round(full * t);
        var screen = ImGui.GetMainViewport();
        var (right, leftX) = (at.X + size.X, at.X - full);
        bool Room(bool r) => r ? right + full <= screen.Pos.X + screen.Size.X : leftX >= screen.Pos.X;
        bool Clear(bool r) => Room(r) && covered?.Invoke(new Vector2(r ? right : leftX, at.Y), new Vector2(full, size.Y)) != true;
        onRight = Clear(true) || (!Clear(false) && (Room(true) || !Room(false)));
        if (content <= 0) content = (m.Colours.Count + 1) / 2 * (H + ImGui.GetStyle().ItemSpacing.Y) + (m.Any != null ? inner : 0) + CardPadY * 2;
        var tall = MathF.Round(height.Step(strip + pad.Y * 2 + content, !wasOut));
        // next to its row, but never over the title bar
        var y = MathF.Round(MathF.Max(at.Y + strip, MathF.Min(rowY - strip, screen.Pos.Y + screen.Size.Y - tall - 4 * S)));
        ImGui.SetNextWindowPos(new Vector2(onRight ? right : at.X - shown, y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(shown, tall), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        var open = ImGui.Begin(id, ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBackground |
                                   ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse);
        ImGui.PopStyleVar(3);
        var slabFocused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        var measuring = Fit.Measuring;
        Fit.Measuring = measuring && shown >= full && !height.Moving;
        if (open)
        {
            var x = onRight ? shown - full : 0;
            T.Slab(ImGui.GetWindowDrawList(), ImGui.GetWindowPos() + new Vector2(x, 0), new Vector2(full, tall), strip, onRight, focused, 1, 1);
            left = x + pad.X + CardPad;
            ImGui.SetCursorPos(new Vector2(left, 0));
            RowText(m.Title);
            Fit.CheckWidth(m.Title, Fit.Width(m.Title), inner - H - Gap);
            ImGui.SameLine(left + inner - H);
            if (Icon("##close", FontAwesomeIcon.Times, Words.Close)) title = null;
            ImGui.SetCursorPos(new Vector2(left - CardPad, strip + pad.Y));
            using var child = ImRaii.Child("##body", new Vector2(full - pad.X * 2, content), false,
                ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
            if (child)
            {
                PadIn();
                left = ImGui.GetCursorPosX();
                BeginCard(T.Together, inner);
                Colours(m, inner);
                EndCard(rule: false, last: true);
                content = ImGui.GetCursorPosY() - (T.Cards ? 0 : ImGui.GetStyle().ItemSpacing.Y);
                PadOut();
            }
        }
        ImGui.End();
        Fit.Measuring = measuring;
        Theme.PopWindowStyle(pushed);
        attached.Stack(window, focused, slabFocused, !wasOut, id);
        wasOut = true;
    }

    private void Colours(Menu m, float w)
    {
        var column = (w - Gap) / 2;
        for (var i = 0; i < m.Colours.Count; i++)
        {
            var (name, colour, picked, pick) = m.Colours[i];
            if (i % 2 == 0) ImGui.SetCursorPosX(left);
            else ImGui.SameLine(left + column + Gap);
            var p = ImGui.GetCursorScreenPos();
            var size = new Vector2(column, H);
            var draw = ImGui.GetWindowDrawList();
            if (ImGui.InvisibleButton($"##colour{i}", size) && !picked) pick();
            if (picked || ImGui.IsItemHovered())
                draw.AddRectFilled(p, p + size, Theme.U32(Theme.Faded(T.Text, picked ? 0.14f : 0.06f)), 6 * S);
            Dot(draw, p + new Vector2(13 * S, H / 2), colour, 7 * S);
            draw.AddText(new Vector2(p.X + 26 * S, p.Y + (H - ImGui.GetTextLineHeight()) / 2), Theme.U32(picked ? T.Text : T.TileText), name);
            Fit.Check(name, column - 28 * S);
        }
        if (m.Any == null) return;
        ImGui.SetCursorPosX(left);
        RowText(Words.AnyColour, dim: true);
        ImGui.SetCursorPosX(left);
        ImGui.SetNextItemWidth(w);
        var c = draft ?? m.Now ?? Theme.HandleBrown;
        if (ImGui.ColorPicker3("##picker", ref c, ImGuiColorEditFlags.NoSidePreview | ImGuiColorEditFlags.NoSmallPreview | ImGuiColorEditFlags.DisplayHex |
                                                  ImGuiColorEditFlags.NoLabel)) draft = c;
        // taken once you let go
        if (draft is not { } picked2 || ImGui.IsMouseDown(ImGuiMouseButton.Left)) return;
        draft = null;
        m.Any(picked2);
    }
}
