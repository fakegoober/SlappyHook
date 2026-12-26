using Dalamud.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SlappyHook;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public bool ReplaceMainWindow { get; set; } = true;

    /// <summary>slappy's "show the climax heart" while we hold it off to draw ours, null when we don't. kept for a crash</summary>
    public bool? HeartClimaxUi { get; set; }

    public Ui.ThemeChoice Theme { get; set; }

    /// <summary>old setting. read once and turned into <see cref="Theme"/></summary>
    public bool UseDalamudTheme { get; set; }

    /// <summary>dps settings as a window of their own, not docked to the main one</summary>
    public bool DpsDetached { get; set; }
    /// <summary>docked on the left side of the main window</summary>
    public bool DpsDockLeft { get; set; }

    /// <summary>the dps settings show the main window's dps buttons too, so you can close the main window</summary>
    public bool DpsMainButtons { get; set; }

    /// <summary>ctrl+alt+click a tile opens its window with sample data</summary>
    public bool DebugMode { get; set; }

    public bool CompactActions { get; set; }

    /// <summary>give or receive. ours, not slappy's CompactBottom</summary>
    public bool DpsReceive { get; set; } = true;

    /// <summary>icons on the dps buttons instead of names</summary>
    public bool DpsIcons { get; set; }

    /// <summary>sections folded away, only the search row left</summary>
    public bool DpsFolded { get; set; }

    /// <summary>no dps buttons in the main window while the dps settings show the same ones</summary>
    public bool HideDpsInMain { get; set; }

    /// <summary>pairs unfold inside the main window</summary>
    public bool SyncListInMain { get; set; }

    public bool SyncListOpen { get; set; }
    public bool SyncCodeFolded { get; set; }
    public bool SyncAutoFolded { get; set; }

    /// <summary>how much wider the main window was dragged, in units. 0 is its own size</summary>
    public float MainWider { get; set; }
    public float MainTaller { get; set; }
    /// <summary>same for the settings tab, kept apart from the slappy tab</summary>
    public float SettingsWider { get; set; } = 140;
    public float SettingsTaller { get; set; }

    /// <summary>extra height of the buttons in %, 0 to 100</summary>
    public int ButtonScale { get; set; }

    /// <summary>buttons as boxes, icon over the name</summary>
    public bool BoxMode { get; set; }

    /// <summary>old setting. read once and turned into the four layout settings below</summary>
    public bool OriginalLook { get; set; }
    /// <summary>together and fun as two cards side by side</summary>
    public bool ActionsGrouped { get; set; }
    /// <summary>give and receive each get their own row</summary>
    public bool DpsTwoRows { get; set; }
    /// <summary>big stop all button next to right now</summary>
    public bool BigStop { get; set; }
    /// <summary>parts from top to bottom: now, actions, dps, sync</summary>
    public List<string> MainOrder { get; set; } = new(DefaultOrder);

    public static readonly string[] DefaultOrder = { "actions", "dps", "now", "sync" };
    public static readonly string[] OriginalOrder = { "now", "actions", "dps", "sync" };

    /// <summary>the saved order, each part once. missing ones go where the default has them</summary>
    public static IEnumerable<string> Order(List<string> saved)
    {
        var seen = new List<string>();
        foreach (var p in saved)
            if (DefaultOrder.Contains(p) && !seen.Contains(p)) seen.Add(p);
        foreach (var p in DefaultOrder)
            if (!seen.Contains(p)) seen.Add(p);
        return seen;
    }

    public bool LayoutIs(bool original) => ActionsGrouped == original && DpsTwoRows == original && BigStop == original && BoxMode == original
        && Order(MainOrder).SequenceEqual(original ? OriginalOrder : DefaultOrder);

    /// <summary>slappy's layout (original) or ours</summary>
    public void UseLayout(bool original)
    {
        ActionsGrouped = DpsTwoRows = BigStop = BoxMode = original;
        MainOrder = new List<string>(original ? OriginalOrder : DefaultOrder);
    }
    /// <summary>each body part's sections get their own colour</summary>
    public bool ColourDps { get; set; }
    /// <summary>offered once, whatever the answer was</summary>
    public bool TutorialAsked { get; set; }
    public bool DpsTutorialAsked { get; set; }
    public bool ActionTutorialAsked { get; set; }
    public bool AdultQuestionAsked { get; set; }

    /// <summary>a new install turns slappy's 18+ off once</summary>
    public bool DpsDefaultDone { get; set; }

    // what 18+ off put aside, to put back later
    public bool AdultParked { get; set; }
    public System.Collections.Generic.Dictionary<string, int> ParkedKeys { get; set; } = new();
    public System.Collections.Generic.Dictionary<string, bool> ParkedSwitches { get; set; } = new();
    public bool ScaleTogether { get; set; } = true;
    public bool ScaleFun { get; set; } = true;
    public bool ScaleDps { get; set; } = true;

    /// <summary>our own small bar of buttons</summary>
    public bool QuickBar { get; set; }
    public bool QuickBarColumn { get; set; }
    public bool QuickBarLocked { get; set; }
    public bool QuickBarHideInCombat { get; set; } = true;
    /// <summary>0 small, 1 medium, 2 large</summary>
    public int QuickBarSize { get; set; }
    /// <summary>where, as a part of the room the screen leaves</summary>
    public float QuickBarX { get; set; } = 0.5f;
    public float QuickBarY { get; set; } = 0.8f;
    /// <summary>an array: reading a list would add the saved ones after these</summary>
    public string[] QuickBarButtons { get; set; } = { "HoldHands", "Hug", "Kiss", "Phone", "Props", QuickBarItems.Stop };

    public bool GreyNoTarget { get; set; } = true;
    public bool DockOutlines { get; set; } = true;

    /// <summary>0 dropdown, 1 cards, 2 sidebar</summary>
    public int DpsSectionView { get; set; } = 1;

    /// <summary>the dps window got its default height once</summary>
    public bool DpsHeightFitted { get; set; }

    /// <summary>the dps window's height in units for cards and sidebar. the dropdown view sizes itself</summary>
    public float DpsTall { get; set; }

    public string DpsSection { get; set; } = "hands";

    /// <summary>sections ("id") and fields ("id/field") already seen. anything else shows as new</summary>
    public HashSet<string> SeenDps { get; set; } = new();
    public bool SeenDpsInit { get; set; }
    /// <summary>SeenDps was moved to slappy's section names once</summary>
    public bool SeenDpsSections { get; set; }

    /// <summary>per character ("Name@world"): your last code, and who your pairs were when last near</summary>
    public Dictionary<string, SyncCharacter> Sync { get; set; } = new();

    public void Save()
    {
#if !SELFTEST   // the self test tries every setting, none of that should reach the real file
        Plugin.PluginInterface.SavePluginConfig(this);
#endif
    }
}

[Serializable]
public class SyncCharacter
{
    /// <summary>last code the server gave, shown while connecting</summary>
    public string Code { get; set; } = "";
    /// <summary>pairs from before this never say "not seen yet", we weren't watching then</summary>
    public bool Started { get; set; }
    /// <summary>by slappy's 10 character uid</summary>
    public Dictionary<string, SyncPairMemory> Pairs { get; set; } = new();
}

[Serializable]
public class SyncPairMemory
{
    /// <summary>their name when last near you, empty if never</summary>
    public string Name { get; set; } = "";
    /// <summary>null if not online since we started watching</summary>
    public DateTime? LastSeen { get; set; }
    /// <summary>was already a pair when we started watching</summary>
    public bool Before { get; set; }
}
