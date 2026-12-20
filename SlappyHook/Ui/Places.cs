using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Ui;

/// <summary>one place in the leash, carry or hold hands window</summary>
public sealed class PlaceCell
{
    /// <summary>like "L1" or "R"</summary>
    public required string Id { get; init; }
    /// <summary>the number or hand it shows</summary>
    public required string Num { get; init; }
    /// <summary>null if free</summary>
    public string? Who { get; init; }
    /// <summary>dim text after the name</summary>
    public string? Sub { get; init; }
    public FontAwesomeIcon? Icon { get; init; }
    public bool Lit { get; init; }
    /// <summary>null for the normal lit colour</summary>
    public Accent? LitAs { get; init; }
    public bool IconRight { get; init; }
    public bool Enabled { get; init; } = true;
    public string? Tip { get; init; }
    /// <summary>can be dragged to another place</summary>
    public bool Drag { get; init; }
    /// <summary>can be dropped on</summary>
    public bool Drop { get; init; }
    /// <summary>the wheel does something here</summary>
    public bool Wheel { get; init; }
}

public readonly record struct PlaceInput(bool Click, bool RightClick, float Wheel, string? DroppedFrom);

/// <summary>
/// a place means the same in every window: click, right click for a menu, drag to another place, and
/// sometimes the wheel
/// </summary>
public static class Places
{
    private const string PayloadType = "SLAPPYHOOK_PLACE";
    private static readonly byte[] PayloadByte = { 1 };
    private static string? dragging;
    private static string? hint;
    private static int hintFrame;
    private static int dragFrame = -10;

    public static string? Dragging => ImGui.GetDragDropPayload().IsNull ? null : dragging;

    /// <summary>dropHint says what dropping here would do, null for nothing. only the name gets cut</summary>
    public static PlaceInput Draw(PlaceCell c, Vector2 size, Func<string, string?>? dropHint = null)
    {
        using var id = ImRaii.PushId(c.Id);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##place", size);
        var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var held = ImGui.IsItemActive();
        var draw = ImGui.GetWindowDrawList();
        var t = Theme.Current;
        var rounding = t.Round ? TileRounding : ImGui.GetStyle().FrameRounding;
        var taken = c.Who != null;
        var bg = !c.Enabled ? t.PlaceEmpty : held ? t.ButtonHeld : hovered && !(c.Lit && c.LitAs != null) ? t.ButtonHover : c.Lit ? t.LitFill(c.LitAs) : taken ? t.ButtonBg : t.PlaceEmpty;
        if (!c.Enabled) bg = Theme.Faded(bg, 0.5f);
        draw.AddRectFilled(p, p + size, Theme.U32(bg), rounding);
        if (c.Lit) draw.AddRect(p, p + size, Theme.U32(t.LitRing), rounding, ImDrawFlags.None, 2 * S);
        if (Dragging is { } from && from != c.Id && c.Drop && hovered)
            draw.AddRect(p, p + size, Theme.U32(t.DropTarget), rounding, ImDrawFlags.None, 2 * S);

        var text = c.Enabled ? (c.Lit && t.Round ? t.OnFill : t.Text) : t.TextDim;
        var dim = t.TextDim;
        var x = p.X + PadX;
        var y = p.Y + (size.Y - ImGui.GetTextLineHeight()) / 2;
        var num = c.Num.Length > 0 ? Fit.Width(c.Num) + 5 * S : 0;
        draw.AddText(new Vector2(x, y), ImGui.GetColorU32(dim), c.Num);
        x += num;
        var end = 0f;
        if (c is { Icon: { } mark, IconRight: true })
        {
            GlyphAt(draw, new Vector2(p.X + size.X - PadX - 8 * S, p.Y + size.Y / 2), mark, text);
            end = 20 * S;
        }
        else if (c.Icon is { } icon)
        {
            var isz = IconSize(icon);
            using (ImRaii.PushFont(UiBuilder.IconFont))
                draw.AddText(new Vector2(x, p.Y + (size.Y - isz.Y) / 2), ImGui.GetColorU32(text), icon.ToIconString());
            x += isz.X + 4 * S;
        }
        var subWidth = string.IsNullOrEmpty(c.Sub) ? 0 : Fit.Width(c.Sub) + 6 * S;
        var room = p.X + size.X - PadX - x - subWidth - end;
        var cut = false;
        var name = taken ? Fit.Phrase("", c.Who!, "", room, out cut) : "";
        if (!taken) Fit.CheckWidth(c.Num + " " + c.Sub, num + PadX + subWidth, size.X - PadX);
        // centred in the box, moved left if it would run into the icon on the right
        if (c.Num.Length == 0 && (c.Icon == null || c.IconRight))
        {
            var words = taken ? Fit.Width(name) + subWidth : string.IsNullOrEmpty(c.Sub) ? 0 : Fit.Width(c.Sub);
            x = MathF.Max(x, MathF.Round(p.X + MathF.Min((size.X - words) / 2, size.X - PadX - end - words)));
        }
        if (taken)
        {
            draw.AddText(new Vector2(x, y), ImGui.GetColorU32(text), name);
            x += Fit.Width(name) + 6 * S;
        }
        if (!string.IsNullOrEmpty(c.Sub))
            draw.AddText(new Vector2(x, y), ImGui.GetColorU32(dim), c.Sub);

        var dragged = false;
        if (c.Drag && taken && c.Enabled && ImGui.BeginDragDropSource(ImGuiDragDropFlags.None))
        {
            dragging = c.Id;
            dragFrame = ImGui.GetFrameCount();
            ImGui.SetDragDropPayload(PayloadType, PayloadByte, ImGuiCond.None);
            // the tooltip fits itself to the text, measuring it would report a false problem
            ImGui.TextUnformatted(hint != null && hintFrame >= ImGui.GetFrameCount() - 1 ? hint : c.Who!);
            ImGui.EndDragDropSource();
            dragged = true;
        }
        string? droppedFrom = null;
        if (c.Drop && Dragging is { } src && src != c.Id && ImGui.BeginDragDropTarget())
        {
            var payload = ImGui.AcceptDragDropPayload(PayloadType, ImGuiDragDropFlags.AcceptBeforeDelivery | ImGuiDragDropFlags.AcceptNoPreviewTooltip);
            if (!payload.IsNull)
            {
                hint = dropHint?.Invoke(src);
                hintFrame = ImGui.GetFrameCount();
                if (payload.IsDelivery() && hint != null)
                {
                    droppedFrom = src;
                    dragging = null;
                }
            }
            ImGui.EndDragDropTarget();
        }

        var wheel = 0f;
        if (c.Wheel && hovered && !ImGui.GetIO().KeyCtrl && ImGui.GetIO().MouseWheel is var turn and not 0)
        {
            wheel = turn;   // these windows don't scroll
        }
        if (!dragged && Dragging == null)
        {
            var tip = c.Tip;
            if (cut && c.Who != null) tip = tip == null ? c.Who : c.Who + "\n" + tip;
            Tip(tip);
        }
        var right = c.Enabled && ImGui.IsItemClicked(ImGuiMouseButton.Right);
        // the end of a drag isn't a click
        var click = clicked && c.Enabled && dragFrame < ImGui.GetFrameCount() - 1;
        return new PlaceInput(click, right, wheel, droppedFrom);
    }

    public static float PadX => BarPad;
}
