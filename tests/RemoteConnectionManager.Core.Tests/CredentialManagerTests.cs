using System.Text;
using RemoteConnectionManager.Core.Models;
using RemoteConnectionManager.Plugins;
using RemoteConnectionManager.Plugins.CredentialManager;
using Xunit;

namespace RemoteConnectionManager.Core.Tests;

public class CredentialManagerTests
{
    [Theory]
    [InlineData("P@ssw0rd!")]
    [InlineData("pässwörd €")]
    public void Utf16_secret_is_decoded(string password)
    {
        Assert.Equal(password, WindowsCredentialStore.DecodeSecret(Encoding.Unicode.GetBytes(password)));
    }

    [Theory]
    [InlineData("abcd")]
    [InlineData("abc")]
    [InlineData("pässwörd")]
    public void Utf8_secret_is_decoded(string password)
    {
        Assert.Equal(password, WindowsCredentialStore.DecodeSecret(Encoding.UTF8.GetBytes(password)));
    }

    [Fact]
    public void Empty_and_trailing_null_secrets()
    {
        Assert.Equal(string.Empty, WindowsCredentialStore.DecodeSecret([]));
        Assert.Equal("pw", WindowsCredentialStore.DecodeSecret(Encoding.Unicode.GetBytes("pw\0")));
    }

    [Fact]
    public void Reference_needs_a_target_name()
    {
        var provider = new CredentialManagerProvider();
        Assert.NotNull(provider.Validate(new CredentialReference { Source = CredentialSource.CredentialManager, CredentialTarget = "  " }));
        var reference = new CredentialReference { Source = CredentialSource.CredentialManager, CredentialTarget = " rcm/dc01 " };
        Assert.Null(provider.Validate(reference));
        Assert.Equal("Credential Manager 'rcm/dc01'", provider.Describe(reference));
    }

    [Fact]
    public async Task Missing_credential_says_how_to_add_one()
    {
        var reference = new CredentialReference { Source = CredentialSource.CredentialManager, CredentialTarget = $"rcm-test/{Guid.NewGuid():N}" };
        var ex = await Assert.ThrowsAsync<PluginException>(() => new CredentialManagerProvider().ResolveAsync(reference, CancellationToken.None));
        Assert.Contains("no generic credential", ex.Message);
    }
}
