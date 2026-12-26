using SlappyHook.Slappy;

namespace SlappyHook.Ui;

// our own quick bar, not slappy's
public static partial class Words
{
    public const string QuickBar = "Quick bar";
    public const string QuickBarShow = "Show the quick bar";
    public const string QuickBarShowTip = "Your favorite buttons, without the main window. Also /slappyhook bar.";
    public const string QuickBarWay = "Direction";
    public static readonly string[] QuickBarWays = { "Row", "Column" };
    public const string QuickBarSize = "Size";
    public static readonly string[] QuickBarSizes = { "Small", "Medium", "Large" };
    public const string QuickBarLock = "Lock it in place";
    public const string QuickBarLockTip = "Hides the grip. The bar and its buttons can't be dragged.";
    public const string QuickBarCombat = "Hide in combat";
    public const string QuickBarButtons = "Buttons";
    public const string QuickBarAdd = "Click: put it on the bar.";
    public const string QuickBarRemove = "Click: take it off the bar.";
    public const string QuickBarOrder = "New ones go to the end. Drag them on the bar to change the order.";
    public const string QuickBarGrip = "Drag to move the bar. Right-click: its settings.";
    public const string QuickBarEmpty = "Pick buttons for the bar";
    public const string QuickBarOffFirst = "Turn on Show the quick bar first.";

    public static string QuickName(string id) => id switch
    {
        QuickBarItems.Main => "Main window",
        QuickBarItems.Dps => "DPS window",
        QuickBarItems.Toys => ToyboxTitle,
        QuickBarItems.Stop => StopAll,
        _ => QuickBarItems.Action(id) is { } a ? Label(a) : id,
    };
}
