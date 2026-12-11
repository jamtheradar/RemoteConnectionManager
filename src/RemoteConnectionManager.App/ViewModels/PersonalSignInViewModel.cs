using CommunityToolkit.Mvvm.ComponentModel;
using RemoteConnectionManager.Core.Models;

namespace RemoteConnectionManager.App.ViewModels;

/// <summary>
/// One of the user's own sign ins in the entry editor: an entry's, or a folder's for its RDP entries
/// or for its SSH and telnet entries. Saved to the user's profile, never to the shared tree.
/// </summary>
public sealed partial class PersonalSignInViewModel : ObservableObject
{
    [ObservableProperty] private bool _use;
    [ObservableProperty] private string _userName = string.Empty;
    [ObservableProperty] private string _domain = string.Empty;

    public CredentialPickerViewModel Credential { get; }

    /// <summary>RDP sign ins have a domain and a Windows choice; SSH and telnet ones type the password at the prompt.</summary>
    public bool IsRdp { get; }
    /// <summary>A heading above the block, for folders, which have two. Empty for an entry.</summary>
    public string Heading { get; }
    public bool ShowHeading => Heading.Length > 0;
    public string UseLabel { get; }
    public string UseToolTip { get; }
    public string UserNameHint { get; }

    public PersonalSignInViewModel(bool isRdp, bool onFolder)
    {
        IsRdp = isRdp;
        var what = isRdp ? "RDP" : "SSH and telnet";
        Heading = onFolder ? $"For {what} entries in this folder" : string.Empty;
        UseLabel = onFolder ? $"Use my own sign in for {what} entries in this folder" : "Use my own sign in for this entry";
        UseToolTip = onFolder
            ? $"Replaces the shared user name{(isRdp ? ", domain" : string.Empty)} and credential for you, on every {what} entry in this folder and the folders inside it, unless an entry or a nearer folder has your own sign in. Untick to go back to the shared sign in."
            : $"Replaces the shared user name{(isRdp ? ", domain" : string.Empty)} and credential for you only. Untick to go back to the shared sign in (or your own sign in on a folder above).";
        UserNameHint = isRdp
            ? "Blank = sign in as you, the logged on user, even if the shared settings name an account. Set a name and Windows prompts for its password unless a credential below supplies it."
            : "Blank = ssh uses your Windows user name and telnet leaves it to the device prompt, even if the shared settings name an account.";
        var prefix = onFolder ? $"Your own sign in for {what} entries" : "Your own sign in";
        Credential = isRdp
            ? new CredentialPickerViewModel(false, "Windows: logged on user, or a prompt for your user name", prefix)
            : new CredentialPickerViewModel(false, "None: type it at the prompt", prefix);
    }

    public void Load(PersonalSignIn? signIn, IReadOnlyCollection<CredentialSource>? enabledSources)
    {
        Credential.Load(signIn?.Credential ?? CredentialReference.Windows(), enabledSources);
        Use = signIn is not null;
        UserName = signIn?.UserName ?? string.Empty;
        Domain = signIn?.Domain ?? string.Empty;
    }

    /// <summary>The sign in as entered, or null when "Use my own sign in" is off.</summary>
    public PersonalSignIn? Build() => Use
        ? new PersonalSignIn
        {
            UserName = Blank(UserName),
            Domain = IsRdp ? Blank(Domain) : null,
            Credential = Credential.Build() is { Source: not CredentialSource.Windows } c ? c : null,
        }
        : null;

    /// <summary>A problem to show, or null.</summary>
    /// <param name="protection">The RDP credential protection set on the form; Remote Credential Guard cannot use a stored credential.</param>
    public string? Problem(CredentialProtection? protection)
    {
        if (!Use) return null;
        if (Credential.Validate() is { } problem) return problem;
        if (IsRdp && Credential.ShowNote && protection == CredentialProtection.RemoteCredentialGuard)
            return "Your own sign in: Remote Credential Guard signs in as the logged on user, so it cannot use a stored credential. Pick Windows, or ask for the protection to change.";
        return null;
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
