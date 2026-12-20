using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using SlappyHook.Slappy;
using SlappyHook.Ui;
using static SlappyHook.Ui.Gui;

namespace SlappyHook.Windows;

/// <summary>dangle, under slappy's own names. slappy puts the parts back after gpose, so a line says that there</summary>
public sealed class DangleWindow : SmallWindow
{
    protected override Accent Accent => Theme.Current.Fun;

    public bool TestMode { get; set; }
    public bool TestGpose { get; set; }
    protected override (Ui.KeyBlock.KeyLine[] Keys, string Command, string? NoKey)? KeysOf =>
        (new Ui.KeyBlock.KeyLine[] {  }, "/slappy dangle", Words.NoKeyMacro);

    public override bool Testing => TestMode;

    public DangleWindow(ISlappy slappy) : base(slappy, Words.DangleTitle, "SlappyHookDangle", 300) { }

    /// <summary>with the real settings</summary>
    public void Open()
    {
        EndDebug();
        IsOpen = true;
    }

    public override string[] SampleNames => Words.DebugGposeStates;

    protected override void ApplySample(int index)
    {
        TestMode = true;
        TestGpose = index == 1;
    }

    protected override void ClearSample()
    {
        TestMode = false;
        TestGpose = false;
    }

    protected override IEnumerable<string> Labels =>
        Words.DangleParts.Select(p => p.Label).Append(Words.Style);

    private bool Gpose => Testing ? TestGpose : slappy.InGpose;

    private int GetI(string f) => Testing ? (f == "DangleParts" ? 1 | 2 | 1024 : 0) : slappy.GetSetting(f, true) as int? ?? 0;
    private bool GetB(string f) => !Testing && slappy.GetSetting(f, true) is true;
    private void Set(string f, object v)
    {
        if (!Testing) slappy.SetSetting(f, v, main: true);
    }

    private float BoxWidth => SettingsDrawer.BoxWidth;

    protected override float WordsNeed() => MathF.Max(BoxWidth + Fit.Width(Words.NpcsShort), PartNeed);

    private static float LetterSize => 22 * S;

    private float PartNeed => BoxWidth + Words.DangleParts.Max(p => BarNeed(p.Label, "%.0f %%", 0, 200) + (p.One != null ? 2 * (LetterSize + Gap) : 0));

    protected override void Body()
    {
        if (Gpose) Note(Words.GposeOnlyLine, dim: false);
        var styles = Testing ? new[] { new DangleStyle("Floaty", "Slow drifting, as if underwater.") } : slappy.DangleStyles();
        if (styles.Count > 0)
        {
            var at = Math.Clamp(GetI("DangleStyle"), 0, styles.Count - 1);
            ImGui.SetCursorPosX(left);
            ImGui.SetNextItemWidth(W);
            using (var combo = Gui.Combo("##style", styles[at].Name))
            {
                if (combo)
                    for (var i = 0; i < styles.Count; i++)
                    {
                        if (ImGui.Selectable(styles[i].Name, i == at) && i != at) Set("DangleStyle", i);
                        Tip(Words.DangleStyleTip(styles[i].Name, styles[i].Tip));
                    }
            }
            Tip(Words.Style + "\n" + Words.RightClickReset);
            // slappy has a reset arrow on it (Dangle.cs:605)
            if (slappy.DefaultSetting("DangleStyle") is int def && def >= 0 && def < styles.Count &&
                ResetMenu.Draw("DangleStyle", styles[at].Name, styles[def].Name)) Set("DangleStyle", def);
        }
        var kept = Gpose ? "\n" + Words.KeptAfterGpose : "";
        Tick(Words.PermaDangle, "PermaDangle", Words.PermaDangleTip + kept);
        Tick(Words.NpcsShort, "DangleNpcs", Words.NpcsShortTip + kept);
        // in the dps settings you came for the parts, so no button first
        if (Embedded) PartRows();
        else Parts(new[] { new Part(Words.PartsName, Words.PartsTip, PartRows), KeysPart() });
    }

    private void Tick(string label, string field, string tip)
    {
        var on = GetB(field);
        if (ToggleRow("##" + field, label, ref on, tip)) Set(field, on);
    }

    private void PartRows()
    {
        var parts = GetI("DangleParts");
        int noLeft = GetI("DangleNoLeft"), noRight = GetI("DangleNoRight");
        var strengths = Testing ? new float[11] : slappy.GetSetting("DangleStrength", true) as float[];
        var lala = !Testing && slappy.SelfLalafell;
        foreach (var (label, bit, one) in Words.DangleParts)
        {
            if (lala && label == "Penis") continue;   // (as Slappy: not for Lalafell)
            using var id = ImRaii.PushId(label);
            ImGui.SetCursorPosX(left);
            var on = (parts & bit) != 0;
            if (Check("##on", ref on)) Set("DangleParts", on ? parts | bit : parts & ~bit);
            Tip(on ? null : Words.PartOffTip);
            // an unticked part keeps its row, greyed (decision 28)
            var part = (parts & bit) != 0;
            ImGui.SameLine(left + BoxWidth);
            var slot = BitOperations.TrailingZeroCount(bit);
            var v = strengths != null && slot < strengths.Length ? strengths[slot] * 100 : 100;
            var sides = one != null ? 2 * (LetterSize + Gap) : 0;
            if (BarRow("##strength" + slot, label, ref v, 0, 200, "%.0f %%", part ? Words.PartOnTip : Words.TurnOnFirst(label), part, DefaultOf($"DangleStrength[{slot}]", 100, "%.0f %%"),
                    W - BoxWidth - sides) && strengths != null && slot < strengths.Length)
                Set($"DangleStrength[{slot}]", Math.Clamp(v / 100, 0f, 2f));
            for (var k = 0; one != null && k < 2; k++)
            {
                ImGui.SameLine(0, Gap);
                var lit = ((k == 0 ? noLeft : noRight) & bit) == 0;
                if (Button($"##side{k}", null, Words.SideWords[k], new Vector2(LetterSize, ImGui.GetFrameHeight()), enabled: part, lit: lit, accent: Accent))
                    Set(k == 0 ? "DangleNoLeft" : "DangleNoRight", (k == 0 ? noLeft : noRight) ^ bit);
                Tip(part ? Words.SideTip(k, one, lit) : Words.TurnOnFirst(label));
            }
        }
    }
}
