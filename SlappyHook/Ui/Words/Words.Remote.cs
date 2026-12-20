namespace SlappyHook.Ui;

// the toy remote (slappy 0.1.1610)
public static partial class Words
{
    public const string RemoteTitle = "Toy remote";
    public static string RemoteIconTip(string? who) => who == null ? "Toy remote: buzz your own toys, to try it." : $"Toy remote: buzz {who}'s toys from your phone.";
    public const string RemoteConnectOwn = "Connect to your own toys";
    public const string RemoteConnectCopy = "Connect to your test copy";
    public const string RemoteConnectBefore = "Connect to ";
    public const string RemoteConnectTip = "Buzz their toys from your phone. They're asked first, as for a DPS.";
    public const string RemoteConnectOwnTip = "Nobody targeted: your own toys, to try it.";
    public const string HoldToBuzz = "Hold to buzz";
    public const string HoldToBuzzTip = "Every toy at full while you hold it.";
    public const string RemoteAllOff = "All off";
    public const string RemoteAllOffTip = "Every toy's strength to 0.";
    public const string RemoteNoToys = "No toys set up.";
    public const string RemotePattern = "Pattern";
    public const string RemoteSpeed = "Speed";
    public const string RemoteTogether = "All toys together";
    public const string RemoteTogetherTip = "One strength for every toy.";
    public const string RemoteStrength = "Strength";
    public const string RemoteConnectFirst = "Connect first.";
    public const string RemoteTogetherOff = "Turn off All toys together first.";
    public const string RemotePhone = "Phone in hand while on";
    public const string RemotePhoneTip = "Your phone comes out with the remote on it. Pairs see it in your hand.";
    public const string RightClickKeys = "Right-click: command.";
    public const string RemoteNoKey = "No key for this. Use the command in a macro or on the hotbar.";
    public static readonly string[] RemotePatterns = { "Steady", "Pulse", "Wave", "Escalate", "Tease", "Heartbeat" };

    /// <summary>"Vibrator (pussy), Butt plug"</summary>
    public static string RemoteToyList(System.Collections.Generic.IEnumerable<Slappy.RemoteToyWorn> toys) =>
        string.Join(", ", System.Linq.Enumerable.Select(toys, t => t.Kind == 0 ? $"Vibrator ({(t.Spot == 1 ? "butthole" : "pussy")})" : DpsSections.RemoteToyNames[t.Kind]));
}
