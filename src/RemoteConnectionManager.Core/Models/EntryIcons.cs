namespace RemoteConnectionManager.Core.Models;

/// <summary>An icon the user can give an entry. The key is what gets stored; the glyph is a Segoe Fluent Icons character.</summary>
public sealed record EntryIcon(string Key, string Label, int Codepoint)
{
    public string Glyph => char.ConvertFromUtf32(Codepoint);
}

/// <summary>
/// Custom icons for entries, so a database server can look like a database. The entry stores the key
/// (for example "database"), never the glyph, so the font can change without touching saved files.
/// </summary>
public static class EntryIcons
{
    /// <summary>Glyphs from Segoe Fluent Icons (Windows 11), checked to read at tree size on the dark theme.</summary>
    public static IReadOnlyList<EntryIcon> All { get; } =
    [
        // Servers and data
        new("server", "Server", 0xE968),
        new("database", "Database", 0xEE94),
        new("disk", "Disk / storage", 0xEDA2),
        new("file-share", "File share", 0xE8B7),
        new("backup", "Backup / archive", 0xE7B8),
        new("cloud", "Cloud", 0xE753),
        new("container", "Container / VM", 0xF158),
        new("hardware", "Hardware / appliance", 0xE950),
        // Network
        new("network", "Network", 0xF22C),
        new("switch", "Switch / router", 0xE8CE),
        new("firewall", "Firewall", 0xEA18),
        new("wireless", "Wireless", 0xE701),
        new("antenna", "Radio / cellular", 0xEC05),
        new("website", "Website", 0xE774),
        // Identity and security
        new("directory", "Domain / directory", 0xE716),
        new("user", "User", 0xE77B),
        new("admin", "Admin", 0xE7EF),
        new("key", "Key / secrets", 0xE8D7),
        new("lock", "Locked down", 0xE72E),
        // Devices and services
        new("desktop", "Desktop", 0xE7F4),
        new("laptop", "Laptop", 0xE7F8),
        new("mobile", "Phone / mobile", 0xE8EA),
        new("printer", "Printer", 0xE749),
        new("telephony", "Telephony", 0xE717),
        new("mail", "Mail", 0xE715),
        new("camera", "Camera / CCTV", 0xE714),
        new("terminal", "Terminal", 0xE756),
        new("code", "Code / dev", 0xF54C),
        new("settings", "Settings", 0xE713),
        new("monitoring", "Monitoring", 0xE9D9),
        new("reporting", "Reporting", 0xE9D2),
        new("lab", "Test / lab", 0xF196),
        new("automation", "Automation", 0xE99A),
        new("support", "Support", 0xE95B),
        new("scheduled", "Scheduled", 0xE823),
        // Places and markers
        new("site", "Office / site", 0xE731),
        new("home", "Home", 0xE80F),
        new("power", "Power", 0xE945),
        new("star", "Star", 0xE734),
        new("flag", "Flag", 0xE7C1),
        new("warning", "Warning", 0xE7BA),
        new("bug", "Bug", 0xEBE8),
    ];

    private static readonly Dictionary<string, EntryIcon> ByKey = All.ToDictionary(i => i.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>The icon for a stored key, or null for blank or a key this version does not know (the entry then shows its type's icon).</summary>
    public static EntryIcon? Find(string? key) =>
        string.IsNullOrWhiteSpace(key) ? null : ByKey.GetValueOrDefault(key.Trim());
}
