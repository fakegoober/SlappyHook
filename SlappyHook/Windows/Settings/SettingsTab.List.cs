using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>the list of pages, with the search next to it</summary>
public sealed partial class SettingsTab
{
    // as wide as the longest page name
    private float ListW => MathF.Max(92 * S, Pages.Max(p => Fit.Width(p.Name)) + ListPad * 2 + 2 * S);

    private void DrawAll(float all, float height)
    {
        AdultQuestion();
        var side = ListW;
        var panelAt = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddRectFilled(panelAt, panelAt + new Vector2(side, height), Theme.U32(T.CardBg), ImGui.GetStyle().ChildRounding + 6 * S);
        using (var list = ImRaii.Child("##pages2", new Vector2(side, height), false))
        {
            if (list)
            {
                ImGui.Dummy(new Vector2(1, 2 * S));
                string? group = null;
                foreach (var p in Shown)
                {
                    if (p.Group != group && p.Group != null)
                    {
                        ImGui.Dummy(new Vector2(1, 6 * S));
                        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ListPad);
                        Gui.TxtDim(p.Group);
                        Fit.Check(p.Group, side - ListPad * 2);
                    }
                    group = p.Group;
                    if (ListEntry(p.Name, p.Id == (TestPage ?? page) && query.Trim().Length == 0))
                    {
                        page = p.Id;
                        query = "";
                    }
                }
            }
        }
        ImGui.SameLine(0, Gap);
        using var right = ImRaii.Child("##right2", new Vector2(all - side - Gap, height), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!right) return;
        var w = ImGui.GetContentRegionAvail().X;
        // ends where the page's rows end
        var searchW = w - CardPad - Gap - ImGui.GetStyle().ScrollbarSize;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + CardPad);
        Search("##settingssearch", Words.SearchSettings, ref query, searchW);
        Fit.Check(Words.SearchSettings, SearchRoom(searchW));
        var q = (TestQuery ?? query).Trim();
        var current = Shown.FirstOrDefault(p => p.Id == (TestPage ?? page)) ?? Pages[0];
        if (q.Length > 0 || current.Id != "sync") EndSyncDebug();
        using var pane = ImRaii.Child(q.Length > 0 ? "##results2" : "##page2" + current.Id, new Vector2(w, ImGui.GetContentRegionAvail().Y), false, Scrolls);
        if (!pane) return;
        PadIn();
        if (q.Length > 0) Results(ImGui.GetContentRegionAvail().X - Gap, q);
        else
        {
            var controls = T.PushCard(T.SettingsTab);
            var spacing = ImGui.GetStyle().ItemSpacing;
            using (ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(spacing.X, MathF.Max(spacing.Y, 6 * S))))
                DrawPage(current, ImGui.GetContentRegionAvail().X - Gap);
            Theme.PopCard(controls);
        }
        PadOut();
    }

    /// <summary>turning 18+ on asks first. only its two buttons close it</summary>
    private void AdultQuestion()
    {
        if (askAdult)
        {
            askAdult = false;
            asking = true;
        }
        if (!asking) return;
        var textW = 300 * S;
        // only this window dims, not the game
        var root = ImGuiP.GetCurrentWindow().RootWindow;
        var (min, max) = (root.Pos, root.Pos + root.Size);
        Ui.TourLook.Cover("##slappyhookadultcover", min, max);
        var boxW = textW + ImGui.GetStyle().WindowPadding.X * 2;
        var at = new Vector2(MathF.Round((min.X + max.X - boxW) / 2), MathF.Round(min.Y + (max.Y - min.Y) / 3));
        if (Ui.TourLook.Begin("##slappyhookadultask", at, boxW, null))
            AdultQuestionBody(textW);
        Ui.TourLook.End();
    }

    private bool asking;

    private void AdultQuestionBody(float textW)
    {
        Gui.Heading(Words.AdultAskTitle, Ui.Theme.Guide);
        Fit.Check(Words.AdultAskTitle, textW);
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + textW);
        Gui.Txt(Words.AdultAskSettingsText);
        Gui.TxtDim(Words.AdultAskOffAgain);
        ImGui.PopTextWrapPos();
        ImGui.Dummy(new Vector2(1, 2 * S));
        var bw = (textW - 8 * S) / 2;
        var size = new Vector2(bw, ImGui.GetFrameHeight() + 4 * S);
        if (Gui.Button("##adultno", null, Words.No, size)) asking = false;
        Fit.Check(Words.No, bw - 32 * S);
        ImGui.SameLine(0, 8 * S);
        if (Gui.Button("##adultyes", null, Words.AdultAskYes, size, lit: true, accent: Ui.Theme.Guide))
        {
            slappy.SetSetting("DpsOn", true, true);
            asking = false;
        }
        Fit.Check(Words.AdultAskYes, bw - 32 * S);
    }
}
