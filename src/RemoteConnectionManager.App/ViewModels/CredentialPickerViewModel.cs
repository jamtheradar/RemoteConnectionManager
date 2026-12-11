using CommunityToolkit.Mvvm.ComponentModel;
using RemoteConnectionManager.Core.Models;
using RemoteConnectionManager.Plugins.OnePassword;

namespace RemoteConnectionManager.App.ViewModels;

/// <summary>
/// Picks a credential reference. Used for the terminal's Send password button (SSH and telnet entries
/// and their folder defaults), where Inherit = null and None = Source Windows (stops an inherited one),
/// and for the user's own sign in on an entry, which has no Inherit.
/// Kept apart from the RDP sign in fields because network gear rarely shares the RDP account.
/// </summary>
public sealed partial class CredentialPickerViewModel : ObservableObject
{
    private readonly IReadOnlyList<Choice<CredentialSource?>> _allChoices;
    private readonly string _problemPrefix;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowVaultFields), nameof(ShowOnePasswordFields), nameof(ShowCredentialManagerFields), nameof(ShowNote))]
    private Choice<CredentialSource?> _selected;

    /// <param name="allowInherit">Offer Inherit (null) as the first choice.</param>
    /// <param name="noneLabel">The label for Source Windows: no stored credential.</param>
    /// <param name="problemPrefix">Starts each validation message, so it is clear which credential is wrong.</param>
    public CredentialPickerViewModel(bool allowInherit = true, string noneLabel = "None: type it at the prompt", string problemPrefix = "Send password")
    {
        _problemPrefix = problemPrefix;
        var choices = new List<Choice<CredentialSource?>>();
        if (allowInherit) choices.Add(new("Inherit", null));
        choices.Add(new(noneLabel, CredentialSource.Windows));
        choices.Add(new("Key Vault secret", CredentialSource.KeyVault));
        choices.Add(new("1Password item", CredentialSource.OnePassword));
        choices.Add(new("Windows Credential Manager", CredentialSource.CredentialManager));
        _allChoices = choices;
        Choices = choices;
        _selected = choices[0];
    }
    [ObservableProperty] private string _vault = string.Empty;
    [ObservableProperty] private string _secret = string.Empty;
    [ObservableProperty] private string _tenant = string.Empty;
    [ObservableProperty] private string _onePasswordItem = string.Empty;
    [ObservableProperty] private string _onePasswordVault = string.Empty;
    [ObservableProperty] private string _onePasswordAccount = string.Empty;
    [ObservableProperty] private string _credentialTarget = string.Empty;

    public IReadOnlyList<Choice<CredentialSource?>> Choices { get; private set; }
    public IReadOnlyList<string> KnownVaults { get; set; } = Array.Empty<string>();

    public bool ShowVaultFields => Selected.Value == CredentialSource.KeyVault;
    public bool ShowOnePasswordFields => Selected.Value == CredentialSource.OnePassword;
    public bool ShowCredentialManagerFields => Selected.Value == CredentialSource.CredentialManager;
    public bool ShowNote => ShowVaultFields || ShowOnePasswordFields || ShowCredentialManagerFields;

    /// <summary>Generic credentials in the user's Credential Manager, offered in the credential name box.</summary>
    public IReadOnlyList<string> KnownCredentialTargets => _knownCredentialTargets ??= EntryEditorViewModel.ReadCredentialTargets();
    private IReadOnlyList<string>? _knownCredentialTargets;

    public void Load(CredentialReference? credential, IReadOnlyCollection<CredentialSource>? enabledSources)
    {
        if (enabledSources is not null)
        {
            Choices = _allChoices
                .Where(c => c.Value is null or CredentialSource.Windows || enabledSources.Contains(c.Value.Value) || c.Value == credential?.Source)
                .ToList();
            OnPropertyChanged(nameof(Choices));
        }
        Selected = Choices.FirstOrDefault(c => c.Value == credential?.Source) ?? Choices[0];
        Vault = credential?.VaultUri ?? string.Empty;
        Secret = credential?.SecretName ?? string.Empty;
        Tenant = credential?.TenantId ?? string.Empty;
        OnePasswordItem = credential?.OnePasswordItem ?? string.Empty;
        OnePasswordVault = credential?.OnePasswordVault ?? string.Empty;
        OnePasswordAccount = credential?.OnePasswordAccount ?? string.Empty;
        CredentialTarget = credential?.CredentialTarget ?? string.Empty;
    }

    public CredentialReference? Build() => Selected.Value switch
    {
        null => null,
        CredentialSource.Windows => CredentialReference.Windows(),
        CredentialSource.OnePassword => new CredentialReference
        {
            Source = CredentialSource.OnePassword,
            OnePasswordItem = Blank(OnePasswordItem),
            OnePasswordVault = Blank(OnePasswordVault),
            OnePasswordAccount = Blank(OnePasswordAccount),
        },
        CredentialSource.CredentialManager => new CredentialReference
        {
            Source = CredentialSource.CredentialManager,
            CredentialTarget = Blank(CredentialTarget),
        },
        _ => new CredentialReference
        {
            Source = CredentialSource.KeyVault,
            VaultUri = KeyVault.VaultNames.NormaliseVaultUri(Vault)?.ToString() ?? Vault.Trim(),
            SecretName = Blank(Secret),
            TenantId = Blank(Tenant),
        },
    };

    /// <summary>A problem to show, or null when the choice is complete.</summary>
    public string? Validate()
    {
        if (ShowVaultFields)
        {
            if (KeyVault.VaultNames.NormaliseVaultUri(Vault) is null) return $"{_problemPrefix}: enter the vault name or its https://name.vault.azure.net address.";
            if (KeyVault.VaultNames.ItemNameProblem(Secret) is { } problem) return $"{_problemPrefix} secret name: {problem}";
        }
        if (ShowOnePasswordFields)
        {
            OnePasswordReference.TryParse(Build()!, out var problem);
            if (problem is not null) return $"{_problemPrefix}: {problem}";
        }
        if (ShowCredentialManagerFields && Plugins.CredentialManager.CredentialManagerProvider.Problem(Build()!) is { } cmProblem)
            return $"{_problemPrefix}: {cmProblem}";
        return null;
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
