using RemoteConnectionManager.Core.Models;

namespace RemoteConnectionManager.Plugins.CredentialManager;

/// <summary>
/// Reads a password from a generic credential in the logged on user's Windows Credential Manager
/// at connect time. The entry stores only the credential's target name, so a shared connections
/// database can point everyone at the same name and each person keeps their own password.
/// </summary>
public sealed class CredentialManagerProvider : ICredentialProvider
{
    public string Id => "credentialmanager";
    public string Name => "Windows Credential Manager";
    public string Description =>
        "RDP and Send password credentials from generic credentials in your own Windows Credential Manager, read when a session connects. " +
        "Windows credentials (such as TERMSRV/host saved by Remote Desktop) cannot be read by apps, so save the account as a generic credential.";

    public CredentialSource Source => CredentialSource.CredentialManager;
    public string SourceName => "Credential Manager";

    public string Describe(CredentialReference reference) =>
        Target(reference) is { } target ? $"Credential Manager '{target}'" : "Credential Manager (not set)";

    public string? Validate(CredentialReference reference) => Problem(reference);

    /// <summary>Null when the reference names a credential, otherwise what is missing. Shared with the editor.</summary>
    public static string? Problem(CredentialReference reference) =>
        Target(reference) is null ? "Enter the name of the generic credential in Credential Manager (its Internet or network address)." : null;

    public Task<PluginStatus> GetStatusAsync(CancellationToken ct)
    {
        try
        {
            var count = WindowsCredentialStore.ListGenericTargets().Count;
            return Task.FromResult(PluginStatus.Ok($"Ready. {count} generic {(count == 1 ? "credential" : "credentials")} in your Credential Manager."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(PluginStatus.Problem($"Could not read Credential Manager: {ex.Message}"));
        }
    }

    public Task<ResolvedCredential> ResolveAsync(CredentialReference reference, CancellationToken ct)
    {
        var target = Target(reference) ?? throw new PluginException(Problem(reference) + " Edit the entry or its folder.");
        ct.ThrowIfCancellationRequested();

        if (WindowsCredentialStore.ReadGeneric(target) is { } found)
        {
            if (string.IsNullOrEmpty(found.Password))
                throw new PluginException($"Credential Manager '{target}' has no password saved.");
            return Task.FromResult(new ResolvedCredential(found.UserName, found.Password));
        }

        throw new PluginException(WindowsCredentialStore.Find(target) == StoredCredentialKind.Windows
            ? $"'{target}' is saved in Credential Manager as a Windows credential, and Windows does not let apps read those passwords. " +
              "Add it again under Generic Credentials with the same name, or run: cmdkey /generic:" + target + " /user:DOMAIN\\name /pass"
            : $"There is no generic credential named '{target}' in your Credential Manager. " +
              "Add one in Control Panel > Credential Manager > Windows Credentials > Add a generic credential, or run: cmdkey /generic:" + target + " /user:DOMAIN\\name /pass");
    }

    private static string? Target(CredentialReference reference) =>
        string.IsNullOrWhiteSpace(reference.CredentialTarget) ? null : reference.CredentialTarget.Trim();
}
