// Copied 2026-12-15 from ROROROblox/src/ROROROblox.App/Properties/Strings.resx (Plugin_Cap_*),
// keyed by the ids in PluginCapability.cs. CapabilityWordsParityTests holds this table to
// RoRoRo's resx: any difference in ids or text fails it.
namespace Labs626.UrPlug.Words;

public static class CapabilityWords
{
    private static readonly IReadOnlyDictionary<string, string> Table = new Dictionary<string, string>
    {
        ["host.events.account-launched"] = "Notify the plugin when an account launches.",
        ["host.events.account-exited"] = "Notify the plugin when an account exits.",
        ["host.events.mutex-state-changed"] = "Notify the plugin when multi-instance state changes.",
        ["host.events.memory-pressure"] = "Notify the plugin when an account's memory use gets high enough to risk the machine running out of RAM.",
        ["host.commands.request-launch"] = "Allow the plugin to ask RoRoRo to launch a Roblox account.",
        ["host.commands.request-install"] = "Ask RoRoRo to install other plugins. RoRoRo shows you its own consent sheet for each one, and nothing installs without your click.",
        ["host.commands.launch-target"] = "Allow the plugin to launch one of your accounts into a Roblox server it chooses, from a link, a friend, or one specific server.",
        ["host.commands.mark-account-active"] = "Let this plugin tell RoRoRo an account is still active (so idle warnings don't misfire). It cannot see what you type or do — only mark an account active.",
        ["host.commands.stop-accounts"] = "Allow the plugin to close Roblox clients that RoRoRo launched. Any unsaved in-game progress in those clients is lost.",
        ["host.queries.current-server"] = "Allow the plugin to read the private-server link you most recently launched, so it can share it.",
        ["host.queries.account-activity"] = "See how long each account has been idle — timestamps only, never what you type or do.",
        ["host.queries.accounts"] = "See your saved accounts — names and which one is your main. Never reads cookies or passwords.",
        ["host.metrics.report"] = "Report numbers it gathers, so RoRoRo can alert you about them",
        ["host.ui.tray-menu"] = "Allow the plugin to add tray menu items.",
        ["host.ui.row-badge"] = "Allow the plugin to add a badge on each saved-account row.",
        ["host.ui.status-panel"] = "Allow the plugin to add a status panel to the main window.",
        ["system.synthesize-keyboard-input"] = "The plugin will synthesize keyboard input on your machine.",
        ["system.synthesize-mouse-input"] = "The plugin will synthesize mouse input on your machine.",
        ["system.watch-global-input"] = "The plugin will watch your keyboard + mouse input system-wide.",
        ["system.prevent-sleep"] = "The plugin will prevent your computer from sleeping while it runs.",
        ["system.focus-foreign-windows"] = "The plugin will activate / focus other applications' windows.",
        ["system.read-screen"] = "The plugin will read pixels from your screen.",
    };

    /// <summary>The 22 capability ids RoRoRo knows.</summary>
    public static IReadOnlyCollection<string> Ids => Table.Keys.ToArray();

    /// <summary>The table itself, for tests.</summary>
    public static IReadOnlyDictionary<string, string> All => Table;

    /// <summary>The consent-sheet wording for an id, or "Unknown capability: {id}".</summary>
    public static string Display(string? id)
        => id is not null && Table.TryGetValue(id, out var text) ? text : "Unknown capability: " + id;
}
