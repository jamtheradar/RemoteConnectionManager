using System.Text.Json.Serialization;

namespace RemoteConnectionManager.Core.Models;

/// <summary>
/// One person's own settings on an entry or folder, kept apart from the shared tree so
/// colleagues are not affected. Folder settings apply to everything beneath, like shared defaults.
/// </summary>
public sealed class PersonalEntrySettings
{
    /// <summary>Extra service patterns this person wants Check services to list.</summary>
    public List<string>? WatchedServices { get; set; }

    /// <summary>True to ignore the shared watch list and use only personal patterns.</summary>
    public bool ReplaceSharedWatchList { get; set; }

    /// <summary>
    /// This person's own sign in. On an RDP, SSH or telnet entry it is that entry's; on a folder it
    /// applies to the RDP entries beneath it. Null uses the next one up, then the shared sign in.
    /// </summary>
    public PersonalSignIn? SignIn { get; set; }

    /// <summary>Folders only: this person's own sign in for the SSH and telnet entries beneath it.</summary>
    public PersonalSignIn? SshSignIn { get; set; }

    [JsonIgnore]
    public bool IsEmpty => (WatchedServices is null || WatchedServices.Count == 0) && !ReplaceSharedWatchList && SignIn is null && SshSignIn is null;

    public PersonalEntrySettings Clone() => new()
    {
        WatchedServices = WatchedServices is null ? null : new List<string>(WatchedServices),
        ReplaceSharedWatchList = ReplaceSharedWatchList,
        SignIn = SignIn?.Clone(),
        SshSignIn = SshSignIn?.Clone(),
    };
}

/// <summary>
/// A sign in that replaces the shared one for one person. It replaces the whole sign in, not single
/// fields: a blank user name means the logged on user (RDP) or ssh's default (SSH), even when the
/// shared entry names an account. Only a blank domain falls back to the shared domain.
/// Like the shared one it only points at a credential; no password is stored.
/// </summary>
public sealed class PersonalSignIn
{
    public string? UserName { get; set; }
    /// <summary>RDP only. Blank uses the shared domain.</summary>
    public string? Domain { get; set; }
    /// <summary>Null or Source Windows: no stored credential (RDP: logged on user or a Windows prompt; SSH: type it at the prompt).</summary>
    public CredentialReference? Credential { get; set; }

    public PersonalSignIn Clone() => new() { UserName = UserName, Domain = Domain, Credential = Credential?.Clone() };
}
