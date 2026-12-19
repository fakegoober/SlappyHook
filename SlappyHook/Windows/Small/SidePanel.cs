using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>
/// a box without a title bar, stuck to the side of a small window. goes left if there's no room on the
/// right, and closes with the window
/// </summary>
public abstract class SidePanel : SmallWindow
{
    protected readonly SmallWindow Owner;

    protected SidePanel(ISlappy slappy, SmallWindow owner, string title, string id, float width) : base(slappy, title, id, width)
    {
        Owner = owner;
        Flags |= ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing;
    }

    public override bool Testing => Owner.Testing;

    /// <summary>for the self test</summary>
    public float AttachOffset { get; private set; }
    public bool OnLeft { get; private set; }

    /// <summary>there's something to show</summary>
    protected abstract bool HasContent { get; }

    /// <summary>the window draws first. without it there's no box</summary>
    public override bool DrawConditions() => Owner.IsOpen && Owner.DrawnFrame == ImGui.GetFrameCount() && HasContent;

    public override void PreDraw()
    {
        base.PreDraw();
        // left if it would run off the screen
        var at = Owner.LastPos;
        var size = Owner.LastSize;
        var own = LastSize.X > 0 ? LastSize.X : W + CardPad * 2 + ImGui.GetStyle().WindowPadding.X * 2;
        var screen = ImGui.GetMainViewport();
        var right = at.X + size.X;
        OnLeft = right + own > screen.Pos.X + screen.Size.X && at.X - own >= screen.Pos.X;
        ImGui.SetNextWindowPos(new Vector2(OnLeft ? at.X - own : right, at.Y), ImGuiCond.Always);
    }

    protected override bool FixedWidth => true;

    protected sealed override void Body()
    {
        var pos = ImGui.GetWindowPos();
        AttachOffset = OnLeft ? Owner.LastPos.X - (pos.X + ImGui.GetWindowSize().X) : pos.X - (Owner.LastPos.X + Owner.LastSize.X);
        PanelBody();
    }

    protected abstract void PanelBody();
}
