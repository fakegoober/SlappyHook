namespace SlappyHook.Ui;

/// <summary>
/// whether things that need a target look greyed without one. clicking does nothing either way, since some
/// of slappy's commands do something else then
/// </summary>
public static class NoTarget
{
    /// <summary>set from the settings every frame</summary>
    public static bool Greys { get; set; } = true;

    public static bool Ready(bool hasTarget) => hasTarget || !Greys;

    /// <summary>other reasons always grey</summary>
    public static bool Ready(string? why) => why == null || (!Greys && why == Words.TargetFirst);
}
