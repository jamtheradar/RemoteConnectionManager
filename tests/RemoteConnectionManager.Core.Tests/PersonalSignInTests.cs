using System.Text.Json;
using RemoteConnectionManager.Core.Models;
using RemoteConnectionManager.Core.Services;
using RemoteConnectionManager.Core.Storage;
using Xunit;

namespace RemoteConnectionManager.Core.Tests;

public class PersonalSignInTests
{
    private static readonly CredentialReference SharedVault = new() { Source = CredentialSource.KeyVault, VaultUri = "https://shared.vault.azure.net/", SecretName = "svc-admin" };

    private static (ConnectionsDocument Doc, ConnectionFolder Folder, RdpConnection Rdp, SshConnection Ssh) Tree()
    {
        var rdp = new RdpConnection { Name = "web01", Host = "web01" };
        var ssh = new SshConnection { Name = "sw01", Host = "sw01", UserName = "netadmin", Credential = SharedVault };
        var folder = new ConnectionFolder
        {
            Name = "Prod",
            Defaults = new ConnectionDefaults { Domain = "CORP", UserName = "svc-admin", Credential = SharedVault },
            Connections = { rdp, ssh },
        };
        return (new ConnectionsDocument { Folders = { folder } }, folder, rdp, ssh);
    }

    private static Func<Guid, PersonalEntrySettings?> Mine(Guid id, PersonalSignIn signIn) =>
        x => x == id ? new PersonalEntrySettings { SignIn = signIn } : null;

    [Fact]
    public void NoPersonalSignIn_UsesShared()
    {
        var (doc, _, rdp, _) = Tree();
        var s = SettingsResolver.Resolve(doc, rdp, _ => null);
        Assert.Equal("svc-admin", s.UserName);
        Assert.Equal("CORP", s.Domain);
        Assert.Equal("svc-admin", s.VaultCredential?.SecretName);
        Assert.False(s.PersonalSignIn);
    }

    [Fact]
    public void Rdp_PersonalSignIn_ReplacesUserAndCredential()
    {
        var (doc, _, rdp, _) = Tree();
        var mine = new PersonalSignIn
        {
            UserName = " jnoonan-adm ",
            Domain = "ADMIN",
            Credential = new CredentialReference { Source = CredentialSource.CredentialManager, CredentialTarget = "rcm/me" },
        };
        var s = SettingsResolver.Resolve(doc, rdp, Mine(rdp.Id, mine));
        Assert.Equal("jnoonan-adm", s.UserName);
        Assert.Equal("ADMIN", s.Domain);
        Assert.Equal(CredentialSource.CredentialManager, s.VaultCredential?.Source);
        Assert.Equal("rcm/me", s.VaultCredential?.CredentialTarget);
        Assert.True(s.PersonalSignIn);
    }

    [Fact]
    public void Rdp_BlankPersonalUser_IsLoggedOnUser_AndKeepsSharedDomain()
    {
        var (doc, _, rdp, _) = Tree();
        var s = SettingsResolver.Resolve(doc, rdp, Mine(rdp.Id, new PersonalSignIn()));
        Assert.Null(s.UserName);
        Assert.Null(s.VaultCredential);
        Assert.Equal("CORP", s.Domain);
        Assert.True(s.PersonalSignIn);
    }

    [Fact]
    public void Rdp_PersonalSignIn_DoesNotChangeTheSharedEntry()
    {
        var (doc, folder, rdp, _) = Tree();
        SettingsResolver.Resolve(doc, rdp, Mine(rdp.Id, new PersonalSignIn { UserName = "me" }));
        Assert.Null(rdp.UserName);
        Assert.Equal("svc-admin", folder.Defaults.UserName);
        // A colleague without a personal sign in still gets the shared one.
        Assert.Equal("svc-admin", SettingsResolver.Resolve(doc, rdp).UserName);
    }

    [Fact]
    public void Rdp_FolderPersonalSignIn_AppliesToEntriesBelow()
    {
        var (doc, folder, rdp, _) = Tree();
        var s = SettingsResolver.Resolve(doc, rdp, Mine(folder.Id, new PersonalSignIn { UserName = "me" }));
        Assert.Equal("me", s.UserName);
        Assert.Equal("CORP", s.Domain);
        Assert.Null(s.VaultCredential);
        Assert.True(s.PersonalSignIn);
    }

    [Fact]
    public void Rdp_FolderPersonalSignIn_BeatsTheEntrysSharedSignIn()
    {
        var (doc, folder, rdp, _) = Tree();
        rdp.UserName = "local-admin";
        rdp.Credential = SharedVault;
        var s = SettingsResolver.Resolve(doc, rdp, Mine(folder.Id, new PersonalSignIn { UserName = "me" }));
        Assert.Equal("me", s.UserName);
        Assert.Null(s.VaultCredential);
    }

    [Fact]
    public void PersonalSignIn_NearestWins_EntryThenInnerFolderThenOuter()
    {
        var rdp = new RdpConnection { Name = "web01", Host = "web01" };
        var inner = new ConnectionFolder { Name = "Web", Connections = { rdp } };
        var outer = new ConnectionFolder { Name = "Prod", Folders = { inner } };
        var doc = new ConnectionsDocument { Folders = { outer } };
        var personal = new Dictionary<Guid, PersonalEntrySettings>
        {
            [outer.Id] = new() { SignIn = new PersonalSignIn { UserName = "outer" } },
            [inner.Id] = new() { SignIn = new PersonalSignIn { UserName = "inner" } },
        };
        Assert.Equal("inner", SettingsResolver.Resolve(doc, rdp, id => personal.GetValueOrDefault(id)).UserName);

        personal[rdp.Id] = new() { SignIn = new PersonalSignIn { UserName = "entry" } };
        Assert.Equal("entry", SettingsResolver.Resolve(doc, rdp, id => personal.GetValueOrDefault(id)).UserName);

        personal.Remove(rdp.Id);
        personal.Remove(inner.Id);
        Assert.Equal("outer", SettingsResolver.Resolve(doc, rdp, id => personal.GetValueOrDefault(id)).UserName);
    }

    [Fact]
    public void Folder_RdpAndSshSignIns_AreSeparate()
    {
        var (doc, folder, rdp, ssh) = Tree();
        var personal = new Dictionary<Guid, PersonalEntrySettings>
        {
            [folder.Id] = new() { SignIn = new PersonalSignIn { UserName = "rdp-me" } },
        };
        Func<Guid, PersonalEntrySettings?> lookup = id => personal.GetValueOrDefault(id);
        Assert.Equal("rdp-me", SettingsResolver.Resolve(doc, rdp, lookup).UserName);
        // The folder's RDP sign in does not reach SSH entries.
        var sshShared = SettingsResolver.Resolve(doc, ssh, lookup);
        Assert.Equal("netadmin", sshShared.UserName);
        Assert.False(sshShared.PersonalSignIn);

        personal[folder.Id].SshSignIn = new PersonalSignIn { UserName = "ssh-me" };
        var sshMine = SettingsResolver.Resolve(doc, ssh, lookup);
        Assert.Equal("ssh-me", sshMine.UserName);
        Assert.Null(sshMine.VaultCredential);
        Assert.True(sshMine.PersonalSignIn);
        Assert.Equal("rdp-me", SettingsResolver.Resolve(doc, rdp, lookup).UserName);
    }

    [Fact]
    public void Ssh_EntryPersonalSignIn_BeatsFolderSshSignIn()
    {
        var (doc, folder, _, ssh) = Tree();
        var personal = new Dictionary<Guid, PersonalEntrySettings>
        {
            [folder.Id] = new() { SshSignIn = new PersonalSignIn { UserName = "folder-me" } },
            [ssh.Id] = new() { SignIn = new PersonalSignIn { UserName = "entry-me" } },
        };
        Assert.Equal("entry-me", SettingsResolver.Resolve(doc, ssh, id => personal.GetValueOrDefault(id)).UserName);
    }

    [Fact]
    public void Ssh_PersonalSignIn_ReplacesUserAndCredential()
    {
        var (doc, _, _, ssh) = Tree();
        var mine = new PersonalSignIn { UserName = "me", Credential = CredentialReference.Windows() };
        var s = SettingsResolver.Resolve(doc, ssh, Mine(ssh.Id, mine));
        Assert.Equal("me", s.UserName);
        Assert.Null(s.VaultCredential);
        Assert.True(s.PersonalSignIn);
        Assert.Equal("me@sw01", s.DisplayTarget);

        var shared = SettingsResolver.Resolve(doc, ssh);
        Assert.Equal("netadmin", shared.UserName);
        Assert.False(shared.PersonalSignIn);
    }

    [Fact]
    public void IsEmpty_CountsTheSignIn()
    {
        Assert.True(new PersonalEntrySettings().IsEmpty);
        Assert.False(new PersonalEntrySettings { SignIn = new PersonalSignIn() }.IsEmpty);
        Assert.False(new PersonalEntrySettings { SshSignIn = new PersonalSignIn() }.IsEmpty);
    }

    [Fact]
    public void SignIn_RoundTripsThroughJson()
    {
        var value = new PersonalEntrySettings
        {
            WatchedServices = ["Spooler"],
            SignIn = new PersonalSignIn { UserName = "me", Domain = "CORP", Credential = SharedVault },
            SshSignIn = new PersonalSignIn { UserName = "net-me" },
        };
        var back = JsonSerializer.Deserialize<PersonalEntrySettings>(JsonSerializer.Serialize(value))!;
        Assert.Equal("net-me", back.SshSignIn?.UserName);
        Assert.Equal("me", back.SignIn?.UserName);
        Assert.Equal("CORP", back.SignIn?.Domain);
        Assert.Equal("svc-admin", back.SignIn?.Credential?.SecretName);
        Assert.Equal(["Spooler"], back.WatchedServices);
    }

    [Fact]
    public void LocalProfile_KeepsSignIn()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rcm-settings-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AppSettingsStore(path);
            var profile = new LocalUserProfileStore(new AppSettings(), store);
            var id = Guid.NewGuid();
            profile.SaveEntrySettings(id, new PersonalEntrySettings { SignIn = new PersonalSignIn { UserName = "me" } });
            Assert.Equal("me", store.Load().PersonalEntrySettings[id].SignIn?.UserName);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
