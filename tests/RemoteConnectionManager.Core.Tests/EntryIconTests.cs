using System.Text.Json;
using RemoteConnectionManager.Core.Models;
using RemoteConnectionManager.Core.Services;
using Xunit;

namespace RemoteConnectionManager.Core.Tests;

public class EntryIconTests
{
    [Fact]
    public void KeysAreUniqueLowerCaseAndStable()
    {
        Assert.Equal(EntryIcons.All.Count, EntryIcons.All.Select(i => i.Key).Distinct().Count());
        Assert.All(EntryIcons.All, i => Assert.Matches("^[a-z]+(-[a-z]+)*$", i.Key));
        // Saved files hold these keys: renaming one would drop the icon from existing entries.
        Assert.Equal(0xEE94, EntryIcons.Find("database")!.Codepoint);
        Assert.Equal(0xE968, EntryIcons.Find("server")!.Codepoint);
    }

    [Fact]
    public void GlyphsAreFromThePrivateUseArea()
    {
        // Segoe Fluent Icons puts its glyphs here; anything else would render as ordinary text.
        Assert.All(EntryIcons.All, i => Assert.InRange(i.Codepoint, 0xE700, 0xF8FF));
        Assert.Equal(EntryIcons.All.Count, EntryIcons.All.Select(i => i.Codepoint).Distinct().Count());
    }

    [Theory]
    [InlineData("database", "database")]
    [InlineData(" Database ", "database")]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("not-an-icon-yet", null)]
    public void FindIgnoresCaseAndUnknownKeys(string? key, string? expected) =>
        Assert.Equal(expected, EntryIcons.Find(key)?.Key);

    [Fact]
    public void IconRoundTripsAndCopiesOnDuplicate()
    {
        var doc = new ConnectionsDocument();
        doc.Connections.Add(new RdpConnection { Name = "sql01", Host = "sql01", Icon = "database" });
        doc.Connections.Add(new RdpConnection { Name = "app01", Host = "app01" });

        var json = JsonSerializer.Serialize(doc, JsonDefaults.Options);
        var back = JsonSerializer.Deserialize<ConnectionsDocument>(json, JsonDefaults.Options)!;

        Assert.Contains("\"icon\": \"database\"", json);
        Assert.Equal("database", back.Connections[0].Icon);
        Assert.Null(back.Connections[1].Icon);
        Assert.Equal("database", back.Connections[0].Clone().Icon);
    }

    [Fact]
    public void EntryIconBeatsFolderIconAndNearestFolderWins()
    {
        var outer = new ConnectionFolder { Name = "Customer", Defaults = new ConnectionDefaults { Icon = "server" } };
        var inner = new ConnectionFolder { Name = "SQL", Defaults = new ConnectionDefaults { Icon = "database" } };
        var plain = new ConnectionFolder { Name = "Prod" };
        var entry = new RdpConnection { Name = "sql01", Host = "sql01" };

        Assert.Equal("database", SettingsResolver.ResolveIcon(entry, new[] { outer, inner, plain })?.Key);
        Assert.Equal("server", SettingsResolver.ResolveIcon(entry, new[] { outer, plain })?.Key);
        Assert.Null(SettingsResolver.ResolveIcon(entry, new[] { plain }));

        entry.Icon = "website";
        Assert.Equal("website", SettingsResolver.ResolveIcon(entry, new[] { outer, inner })?.Key);
    }

    [Fact]
    public void UnknownIconOnEntryFallsBackToTheFolder()
    {
        var folder = new ConnectionFolder { Name = "SQL", Defaults = new ConnectionDefaults { Icon = "database" } };
        var entry = new RdpConnection { Name = "x", Host = "x", Icon = "future-icon" };

        Assert.Equal("database", SettingsResolver.ResolveIcon(entry, new[] { folder })?.Key);
    }

    [Fact]
    public void FolderIconRoundTripsAndCopies()
    {
        var doc = new ConnectionsDocument();
        var folder = new ConnectionFolder { Name = "SQL", Defaults = new ConnectionDefaults { Icon = "database" } };
        doc.Folders.Add(folder);

        var json = JsonSerializer.Serialize(doc, JsonDefaults.Options);
        var back = JsonSerializer.Deserialize<ConnectionsDocument>(json, JsonDefaults.Options)!;

        Assert.Equal("database", back.Folders[0].Defaults.Icon);
        Assert.False(back.Folders[0].Defaults.IsEmpty);
        Assert.Equal("database", folder.Clone().Defaults.Icon);
    }

    [Fact]
    public void UnknownIconKeySurvivesARoundTrip()
    {
        // A key saved by a newer RCM is kept, so an older one does not wipe it.
        var json = """{"connections":[{"type":"ssh","name":"fw01","host":"fw01","icon":"future-icon"}]}""";
        var doc = JsonSerializer.Deserialize<ConnectionsDocument>(json, JsonDefaults.Options)!;

        Assert.Equal("future-icon", doc.Connections[0].Icon);
        Assert.Null(EntryIcons.Find(doc.Connections[0].Icon));
    }
}
