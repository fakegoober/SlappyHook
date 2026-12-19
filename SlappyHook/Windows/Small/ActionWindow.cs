using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>hug, fight and phone: what it does, a button for it, and its keys and command</summary>
public sealed class ActionWindow : SmallWindow
{
    private readonly SlappyAction action;
    private readonly System.Func<string> about;
    private readonly (KeyBlock.KeyLine[] Keys, string Command, string? NoKey) keys;

    public ActionWindow(ISlappy slappy, SlappyAction action, System.Func<string> about, KeyBlock.KeyLine[] keys, string command)
        : base(slappy, Words.Label(action), "SlappyHookAction" + action, 300)
    {
        this.action = action;
        this.about = about;
        this.keys = (keys, command, keys.Length == 0 ? Words.NoKeyMacro : null);
    }

    protected override IEnumerable<string> Labels => new[] { Words.CommandWord };

    protected override (KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf => keys;

    protected override float WordsNeed() => PillsNeed(0, Words.Label(action));

    protected override void Body()
    {
        var pad = ImGui.GetStyle().FramePadding.X;
        ImGui.SetCursorPosX(left + pad);
        ImGui.PushTextWrapPos(left + W - pad);
        TxtDim(about());
        ImGui.PopTextWrapPos();
        if (Fit.Measuring) Fit.CheckWrapped(about(), W - pad * 2, 3);
        var why = slappy.Target == null && action is SlappyAction.Hug or SlappyAction.Fight ? Words.TargetFirst : null;
        PillRow(0, ("##do", Words.Label(action), why ?? Words.ActionTip(action, slappy.Target?.First, false), why == null,
            () => { if (!Testing && !Debugging) slappy.Run(action); }, null));
        Parts(new[] { KeysPart() });
    }
}
