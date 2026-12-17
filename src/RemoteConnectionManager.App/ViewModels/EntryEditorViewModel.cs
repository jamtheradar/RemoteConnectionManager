using CommunityToolkit.Mvvm.ComponentModel;
using RemoteConnectionManager.Core.Models;
using RemoteConnectionManager.Plugins;
using RemoteConnectionManager.Plugins.OnePassword;

namespace RemoteConnectionManager.App.ViewModels;

/// <summary>An icon picker option. A null key means the entry type's own icon.</summary>
public sealed record IconChoice(string Label, string? Key, string Glyph)
{
    public override string ToString() => Label;
}

/// <summary>A combo box option. A null value means "inherit".</summary>
public sealed record Choice<T>(string Label, T Value)
{
    public override string ToString() => Label;
}

/// <summary>
/// Edit form for an entry or a folder. Works on copies of the values and writes back on ApplyTo,
/// so Cancel leaves the model untouched. Three state checkboxes map to nullable bools: null = inherit.
/// </summary>
public sealed partial class EntryEditorViewModel : ObservableObject
{
    [ObservableProperty] private string _windowTitle = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _tags = string.Empty;
    [ObservableProperty] private bool _favourite;
    /// <summary>Icon colour as typed: a hex value or a preset name. Blank inherits from the folder, then the type's colour.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedColour), nameof(IconColourPreview))]
    private string _iconColour = string.Empty;

    /// <summary>Inherit, then the presets. A custom hex value shows no selection here; the text box holds it.</summary>
    public IReadOnlyList<Choice<string?>> ColourChoices { get; } =
        new[] { new Choice<string?>("Inherit (folder or type colour)", null) }
            .Concat(IconColours.Presets.Select(p => new Choice<string?>(p.Hint.Length > 0 ? $"{p.Name} ({p.Hint})" : p.Name, p.Hex)))
            .ToList();

    public Choice<string?>? SelectedColour
    {
        get
        {
            if (string.IsNullOrWhiteSpace(IconColour)) return ColourChoices[0];
            var hex = IconColours.Normalise(IconColour);
            return hex is null ? null : ColourChoices.FirstOrDefault(c => c.Value == hex);
        }
        set { if (value is not null) IconColour = value.Value ?? string.Empty; }
    }

    /// <summary>
    /// Custom icon key from EntryIcons. Blank inherits from the folders above, then the type's icon.
    /// On a folder it is the icon for the entries beneath it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedIcon), nameof(PreviewGlyph), nameof(ColourPreviewGlyph))]
    private string _iconKey = string.Empty;

    /// <summary>Inherit (or the type's own icon when nothing is inherited), then the catalogue.</summary>
    public IReadOnlyList<IconChoice> IconChoices => _iconChoices ??= BuildIconChoices();
    private IReadOnlyList<IconChoice>? _iconChoices;

    private IReadOnlyList<IconChoice> BuildIconChoices()
    {
        var first = _inheritedIcon is { } inherited
            ? new IconChoice($"Inherit: {inherited.Label} (from folder)", null, inherited.Glyph)
            : IsFolder
                ? new IconChoice("None (entries show their type's icon)", null, TypeGlyph)
                : new IconChoice($"{TypeLabel} (type default)", null, TypeGlyph);
        return new[] { first }.Concat(EntryIcons.All.Select(i => new IconChoice(i.Label, i.Key, i.Glyph))).ToList();
    }

    public IconChoice? SelectedIcon
    {
        // An icon key this version does not know (saved by a newer RCM) shows no selection and is kept on save.
        get => IconChoices.FirstOrDefault(c => string.Equals(c.Key ?? string.Empty, IconKey.Trim(), StringComparison.OrdinalIgnoreCase));
        set { if (value is not null) IconKey = value.Key ?? string.Empty; }
    }

    /// <summary>The icon key the folders above pass down, or null. Only used for the preview and the Inherit choice.</summary>
    public string? InheritedIcon
    {
        get => _inheritedIcon?.Key;
        set
        {
            _inheritedIcon = EntryIcons.Find(value);
            _iconChoices = null;
            OnPropertyChanged(nameof(IconChoices));
            OnPropertyChanged(nameof(SelectedIcon));
            OnPropertyChanged(nameof(PreviewGlyph));
            OnPropertyChanged(nameof(ColourPreviewGlyph));
        }
    }
    private EntryIcon? _inheritedIcon;

    /// <summary>The type's glyph (the folder glyph for a folder): what shows with no custom icon.</summary>
    private string TypeGlyph { get; init; } = TreeNodeViewModel.GlyphFor(null);

    /// <summary>The type's short name, for example "RDP".</summary>
    private string TypeLabel { get; init; } = "Folder";

    /// <summary>The icon swatch: the icon chosen here, else the inherited one, else the type's. For a folder, what its entries get.</summary>
    public string PreviewGlyph => EntryIcons.Find(IconKey)?.Glyph ?? _inheritedIcon?.Glyph ?? TypeGlyph;

    /// <summary>The colour swatch: the entry's icon, but a folder keeps the folder glyph.</summary>
    public string ColourPreviewGlyph => IsFolder ? TypeGlyph : PreviewGlyph;

    private string TypeBrushKey { get; init; } = TreeNodeViewModel.TypeBrushKeyFor(null);

    /// <summary>The colour the folders above pass down ("#RRGGBB"), or null. Only used for the preview.</summary>
    public string? InheritedColour
    {
        get => _inheritedColour;
        set { _inheritedColour = value; OnPropertyChanged(nameof(IconColourPreview)); }
    }
    private string? _inheritedColour;

    /// <summary>What the swatch shows: the colour typed here, else the inherited one, else the type's own (a brush key).</summary>
    public string IconColourPreview => IconColours.Normalise(IconColour) ?? InheritedColour ?? TypeBrushKey;

    // RDP and folder defaults
    [ObservableProperty] private string _host = string.Empty;
    [ObservableProperty] private string _port = string.Empty;
    [ObservableProperty] private string _domain = string.Empty;
    [ObservableProperty] private string _userName = string.Empty;
    [ObservableProperty] private bool? _adminSession;
    [ObservableProperty] private bool? _keyboardPassThrough;
    [ObservableProperty] private bool? _redirectClipboard;
    [ObservableProperty] private bool? _smartSizing;
    [ObservableProperty] private bool? _ignoreCertificateErrors;

    // Sign in, gateway and credential protection (RDP and folder defaults)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowVaultFields), nameof(ShowOnePasswordFields), nameof(ShowCredentialManagerFields), nameof(ShowCredentialNote))]
    private Choice<CredentialSource?> _selectedCredential = null!;
    [ObservableProperty] private string _credentialVault = string.Empty;
    [ObservableProperty] private string _credentialSecret = string.Empty;
    [ObservableProperty] private string _credentialTenant = string.Empty;
    [ObservableProperty] private string _onePasswordItem = string.Empty;
    [ObservableProperty] private string _onePasswordVault = string.Empty;
    [ObservableProperty] private string _onePasswordAccount = string.Empty;
    [ObservableProperty] private string _credentialTarget = string.Empty;
    /// <summary>Comma separated service names or wildcards. Blank inherits.</summary>
    [ObservableProperty] private string _watchedServices = string.Empty;
    [ObservableProperty] private Choice<CredentialProtection?> _selectedProtection = null!;
    [ObservableProperty] private string _gatewayHost = string.Empty;
    [ObservableProperty] private Choice<GatewayUsage?> _selectedGateway = null!;

    // Terminal
    [ObservableProperty] private TerminalShell _shell = TerminalShell.Pwsh;
    [ObservableProperty] private string _workingDirectory = string.Empty;
    [ObservableProperty] private string _arguments = string.Empty;
    [ObservableProperty] private string _startScript = string.Empty;

    // Key Vault
    [ObservableProperty] private string _vaultUri = string.Empty;
    [ObservableProperty] private string _tenantId = string.Empty;
    /// <summary>The Web App's resource ID, or a portal address that contains it.</summary>
    [ObservableProperty] private string _webAppResourceId = string.Empty;
    [ObservableProperty] private string _webAppTenantId = string.Empty;
    [ObservableProperty] private string _storageResourceId = string.Empty;
    [ObservableProperty] private string _storageTenantId = string.Empty;
    [ObservableProperty] private string _storageContainer = string.Empty;

    // SSH and telnet (Host is shared with RDP)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSshProtocol), nameof(SshPortHint), nameof(SelectedProtocol))]
    private TerminalProtocol _sshProtocol = TerminalProtocol.Ssh;
    [ObservableProperty] private string _sshPort = string.Empty;
    /// <summary>The entry's SSH user, or the folder's SSH default.</summary>
    [ObservableProperty] private string _sshUserName = string.Empty;
    [ObservableProperty] private string _identityFile = string.Empty;
    [ObservableProperty] private string _jumpHost = string.Empty;
    [ObservableProperty] private bool _legacyAlgorithms;
    [ObservableProperty] private string _sshArguments = string.Empty;
    /// <summary>Vault credential for Send password, on SSH and telnet entries and folders.</summary>
    public CredentialPickerViewModel SshCredential { get; } = new();

    // Website
    [ObservableProperty] private string _url = string.Empty;
    [ObservableProperty] private WebOpenMode _openIn = WebOpenMode.Browser;

    // Session log (terminal, SSH, telnet, folders): null = inherit
    [ObservableProperty] private bool? _sessionLogging;

    // The user's own sign in. Saved to their profile, never the shared tree.
    /// <summary>
    /// An RDP, SSH or telnet entry's own sign in, or a folder's sign in for its RDP entries.
    /// Null for other entry types.
    /// </summary>
    public PersonalSignInViewModel? MySignIn { get; private set; }
    /// <summary>Folders only: the sign in for the SSH and telnet entries in the folder.</summary>
    public PersonalSignInViewModel? MySshSignIn { get; private set; }

    public bool ShowPersonalSignIn => MySignIn is not null;
    public bool ShowPersonalSshSignIn => MySshSignIn is not null;

    /// <summary>The heading of the box: a folder's sign ins pass down to what is inside.</summary>
    public string PersonalHeading => IsFolder ? "Your own sign in for this folder (only you)" : "Your own sign in (only you)";

    /// <summary>False when the user can only view the entry: the shared parts are read only, their own sign in is not.</summary>
    public bool CanEditShared { get; init; } = true;

    /// <summary>True for the SQL back end, where the connections are shared with colleagues.</summary>
    public bool SharedStore { get; init; }

    /// <summary>The line at the top that says who sees what is saved here.</summary>
    public string SharedBanner
    {
        get
        {
            var thing = IsFolder ? "this folder" : "this entry";
            return (SharedStore, CanEditShared, ShowPersonalSignIn) switch
            {
                (true, false, _) => $"View only. These settings are shared and you do not have Edit on {thing}. You can still set your own sign in at the bottom; it is saved for you only.",
                (true, true, true) => $"Shared: everything on this form is saved to the shared database, and everyone who can see {thing} gets it. The exception is Your own sign in at the bottom, which is saved for you only.",
                (true, true, false) => $"Shared: everything on this form is saved to the shared database, and everyone who can see {thing} gets it.",
                (false, _, true) => "Saved to the connections file, so anyone who opens the same file gets these settings. The exception is Your own sign in at the bottom, which is saved in your own settings.",
                _ => "Saved to the connections file, so anyone who opens the same file gets these settings.",
            };
        }
    }

    /// <summary>Shown under the shared RDP (or entry) sign in when the user's own sign in replaces it for them.</summary>
    public string SharedSignInNote => MySignIn is { Use: true }
        ? IsFolder
            ? "You have your own sign in for RDP entries in this folder (below), so for you it replaces the user name, domain and credential set here. Colleagues still use these."
            : "You have your own sign in below, so for you it replaces the user name, domain and credential set here. Colleagues still use these."
        : string.Empty;

    /// <summary>Shown under a folder's shared SSH and telnet defaults when the user's own sign in replaces them.</summary>
    public string SharedSshSignInNote => MySshSignIn is { Use: true }
        ? "You have your own sign in for SSH and telnet entries in this folder (below), so for you it replaces the user name and Send password set here. Colleagues still use these."
        : string.Empty;

    /// <summary>Where the user's own sign in is kept, and for a folder how it passes down.</summary>
    public string PersonalStorageNote => (SharedStore
            ? "Saved to your own profile in the database, not to the shared settings. Colleagues never see it and keep using the shared sign in above."
            : "Saved in your own settings on this PC, not in the connections file. Anyone else who opens the file keeps using the sign in above.")
        + (IsFolder ? " It applies to entries in this folder and the folders inside it; your own sign in on an entry or a nearer folder wins." : string.Empty);

    /// <summary>The window's title in View only mode.</summary>
    public void MarkViewOnly(string name) => WindowTitle = $"View: {name} (shared settings are read only)";

    private void AttachPersonal(PersonalSignInViewModel? mine, string noteProperty)
    {
        if (mine is null) return;
        mine.Credential.KnownVaults = KnownVaults;
        mine.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(PersonalSignInViewModel.Use)) OnPropertyChanged(noteProperty); };
    }

    [ObservableProperty] private string _validationMessage = string.Empty;

    public bool IsFolder { get; private init; }
    public bool IsRdp { get; private init; }
    public bool IsTerminal { get; private init; }
    public bool IsKeyVault { get; private init; }
    public bool IsSsh { get; private init; }
    public bool IsWeb { get; private init; }
    public bool IsWebApp { get; private init; }
    public bool IsStorage { get; private init; }
    public bool IsSshProtocol => SshProtocol == TerminalProtocol.Ssh;
    public string SshPortHint => SshProtocol == TerminalProtocol.Telnet ? "Blank = 23" : "Blank = 22";
    public bool ShowSshCredential => IsSsh || IsFolder;
    public bool ShowSessionLogging => IsTerminal || IsSsh || IsFolder;
    public IReadOnlyList<Choice<TerminalProtocol>> ProtocolChoices { get; } =
    [
        new("SSH", TerminalProtocol.Ssh),
        new("Telnet (not encrypted)", TerminalProtocol.Telnet),
    ];
    public Choice<TerminalProtocol> SelectedProtocol
    {
        get => ProtocolChoices.First(c => c.Value == SshProtocol);
        set { if (value is not null) SshProtocol = value.Value; }
    }
    public IReadOnlyList<Choice<WebOpenMode>> OpenInChoices { get; } =
    [
        new("Default browser (keeps SSO, saved passwords and extensions)", WebOpenMode.Browser),
        new("A tab in RCM", WebOpenMode.Tab),
    ];
    public Choice<WebOpenMode> SelectedOpenIn
    {
        get => OpenInChoices.First(c => c.Value == OpenIn);
        set { if (value is not null) OpenIn = value.Value; }
    }
    public bool ShowRdpFields => IsRdp || IsFolder;
    public bool ShowTags => !IsFolder;
    public string RdpSectionTitle => IsFolder ? "Defaults for everything in this folder" : "RDP";
    public Array Shells => Enum.GetValues<TerminalShell>();

    private static readonly IReadOnlyList<Choice<CredentialSource?>> AllCredentialChoices =
    [
        new("Inherit", null),
        new("Windows: logged on user, or a prompt for the user name above", CredentialSource.Windows),
        new("Key Vault secret, read at connect time", CredentialSource.KeyVault),
        new("1Password item, read at connect time (you approve the unlock)", CredentialSource.OnePassword),
        new("Windows Credential Manager, a generic credential read at connect time", CredentialSource.CredentialManager),
    ];

    /// <summary>Inherit, Windows, and the sources whose plugin is switched on (plus the current one, so it is never lost).</summary>
    public IReadOnlyList<Choice<CredentialSource?>> CredentialChoices { get; private set; } = AllCredentialChoices;

    public IReadOnlyList<Choice<CredentialProtection?>> ProtectionChoices { get; } =
    [
        new("Inherit", null),
        new("Normal (credential is delegated to the host)", CredentialProtection.None),
        new("Restricted Admin (nothing delegated, needs admin on the host)", CredentialProtection.RestrictedAdmin),
        new("Remote Credential Guard (Kerberos stays on this PC)", CredentialProtection.RemoteCredentialGuard),
    ];

    public IReadOnlyList<Choice<GatewayUsage?>> GatewayChoices { get; } =
    [
        new("Inherit", null),
        new("Never (direct)", GatewayUsage.Never),
        new("Always", GatewayUsage.Always),
        new("Not for local addresses", GatewayUsage.BypassLocal),
    ];

    /// <summary>Vaults pinned in the tree, offered in the credential's vault box.</summary>
    public IReadOnlyList<string> KnownVaults
    {
        get => _knownVaults;
        set
        {
            _knownVaults = value;
            SshCredential.KnownVaults = value;
            if (MySignIn is not null) MySignIn.Credential.KnownVaults = value;
            if (MySshSignIn is not null) MySshSignIn.Credential.KnownVaults = value;
        }
    }
    private IReadOnlyList<string> _knownVaults = Array.Empty<string>();

    public bool ShowVaultFields => SelectedCredential?.Value == CredentialSource.KeyVault;
    public bool ShowOnePasswordFields => SelectedCredential?.Value == CredentialSource.OnePassword;
    public bool ShowCredentialManagerFields => SelectedCredential?.Value == CredentialSource.CredentialManager;
    public bool ShowCredentialNote => ShowVaultFields || ShowOnePasswordFields || ShowCredentialManagerFields;

    /// <summary>Generic credentials in the user's Credential Manager, offered in the credential name box. Read once, when first shown.</summary>
    public IReadOnlyList<string> KnownCredentialTargets => _knownCredentialTargets ??= ReadCredentialTargets();
    private IReadOnlyList<string>? _knownCredentialTargets;

    internal static IReadOnlyList<string> ReadCredentialTargets()
    {
        try { return Plugins.CredentialManager.WindowsCredentialStore.ListGenericTargets(); }
        catch (Exception) { return Array.Empty<string>(); }
    }

    private EntryEditorViewModel()
    {
        _selectedCredential = AllCredentialChoices[0];
        _selectedProtection = ProtectionChoices[0];
        _selectedGateway = GatewayChoices[0];
    }

    /// <summary>Limits the credential list to sources with a switched on plugin. Call before loading values.</summary>
    private void OfferSources(IReadOnlyCollection<CredentialSource>? enabled, CredentialSource? current)
    {
        if (enabled is null) return;
        CredentialChoices = AllCredentialChoices
            .Where(c => c.Value is null or CredentialSource.Windows || enabled.Contains(c.Value.Value) || c.Value == current)
            .ToList();
    }

    private void LoadSignIn(CredentialReference? credential, CredentialProtection? protection, string? gatewayHost, GatewayUsage? gateway, List<string>? watched)
    {
        SelectedCredential = CredentialChoices.First(c => c.Value == credential?.Source);
        OnePasswordItem = credential?.OnePasswordItem ?? string.Empty;
        OnePasswordVault = credential?.OnePasswordVault ?? string.Empty;
        OnePasswordAccount = credential?.OnePasswordAccount ?? string.Empty;
        CredentialTarget = credential?.CredentialTarget ?? string.Empty;
        WatchedServices = watched is null ? string.Empty : string.Join(Environment.NewLine, watched);
        CredentialVault = credential?.VaultUri ?? string.Empty;
        CredentialSecret = credential?.SecretName ?? string.Empty;
        CredentialTenant = credential?.TenantId ?? string.Empty;
        SelectedProtection = ProtectionChoices.First(c => c.Value == protection);
        GatewayHost = gatewayHost ?? string.Empty;
        SelectedGateway = GatewayChoices.First(c => c.Value == gateway);
    }

    private CredentialReference? BuildCredential() => SelectedCredential.Value switch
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
            VaultUri = KeyVault.VaultNames.NormaliseVaultUri(CredentialVault)?.ToString() ?? CredentialVault.Trim(),
            SecretName = Blank(CredentialSecret),
            TenantId = Blank(CredentialTenant),
        },
    };

    private List<string>? BuildWatchedServices() => ServiceFilter.ParseList(WatchedServices) is { Count: > 0 } list ? list : null;

    /// <param name="personalSignIn">The user's own sign in for RDP entries in the folder, or null.</param>
    /// <param name="personalSshSignIn">The user's own sign in for SSH and telnet entries in the folder, or null.</param>
    /// <param name="canEditShared">False opens the shared settings read only.</param>
    /// <param name="sharedStore">True for the SQL back end.</param>
    public static EntryEditorViewModel ForFolder(ConnectionFolder folder, bool isNew, IReadOnlyCollection<CredentialSource>? enabledSources = null,
        PersonalSignIn? personalSignIn = null, PersonalSignIn? personalSshSignIn = null, bool canEditShared = true, bool sharedStore = false)
    {
        var d = folder.Defaults;
        var vm = new EntryEditorViewModel
        {
            CanEditShared = canEditShared,
            SharedStore = sharedStore,
            IsFolder = true,
            WindowTitle = isNew ? "New folder" : $"Edit folder: {folder.Name}",
            Name = folder.Name,
            Description = folder.Description ?? string.Empty,
            Port = d.Port?.ToString() ?? string.Empty,
            Domain = d.Domain ?? string.Empty,
            UserName = d.UserName ?? string.Empty,
            AdminSession = d.AdminSession,
            KeyboardPassThrough = d.KeyboardPassThrough,
            RedirectClipboard = d.RedirectClipboard,
            SmartSizing = d.SmartSizing,
            IgnoreCertificateErrors = d.IgnoreCertificateErrors,
        };
        vm.OfferSources(enabledSources, d.Credential?.Source);
        vm.LoadSignIn(d.Credential, d.CredentialProtection, d.GatewayHost, d.GatewayUsage, d.WatchedServices);
        vm.SshUserName = d.SshUserName ?? string.Empty;
        vm.SshCredential.Load(d.SshCredential, enabledSources);
        vm.SessionLogging = d.SessionLogging;
        vm.IconColour = d.IconColour ?? string.Empty;
        vm.IconKey = d.Icon ?? string.Empty;
        vm.MySignIn = new PersonalSignInViewModel(isRdp: true, onFolder: true);
        vm.MySignIn.Load(personalSignIn, enabledSources);
        vm.AttachPersonal(vm.MySignIn, nameof(SharedSignInNote));
        vm.MySshSignIn = new PersonalSignInViewModel(isRdp: false, onFolder: true);
        vm.MySshSignIn.Load(personalSshSignIn, enabledSources);
        vm.AttachPersonal(vm.MySshSignIn, nameof(SharedSshSignInNote));
        return vm;
    }

    partial void OnOpenInChanged(WebOpenMode value) => OnPropertyChanged(nameof(SelectedOpenIn));

    /// <param name="personalSignIn">The user's own sign in on this entry, or null when they have none.</param>
    /// <param name="canEditShared">False opens the shared settings read only.</param>
    /// <param name="sharedStore">True for the SQL back end.</param>
    public static EntryEditorViewModel ForEntry(ConnectionEntry entry, bool isNew, IReadOnlyCollection<CredentialSource>? enabledSources = null,
        PersonalSignIn? personalSignIn = null, bool canEditShared = true, bool sharedStore = false)
    {
        var vm = new EntryEditorViewModel
        {
            CanEditShared = canEditShared,
            SharedStore = sharedStore,
            IsRdp = entry is RdpConnection,
            IsTerminal = entry is TerminalConnection,
            IsKeyVault = entry is KeyVaultConnection,
            IsSsh = entry is SshConnection,
            IsWeb = entry is WebConnection,
            IsWebApp = entry is WebAppConnection,
            IsStorage = entry is StorageAccountConnection,
            WindowTitle = isNew ? $"New {entry.Prefix} entry" : $"Edit: {entry.Name}",
            Name = entry.Name,
            Description = entry.Description ?? string.Empty,
            Tags = string.Join(", ", entry.Tags),
            Favourite = entry.Favourite,
            IconColour = entry.IconColour ?? string.Empty,
            IconKey = entry.Icon ?? string.Empty,
            TypeGlyph = TreeNodeViewModel.GlyphFor(entry.Kind),
            TypeLabel = entry.Prefix.Trim('(', ')'),
            TypeBrushKey = TreeNodeViewModel.TypeBrushKeyFor(entry.Kind),
        };
        switch (entry)
        {
            case RdpConnection rdp:
                vm.Host = rdp.Host;
                vm.Port = rdp.Port?.ToString() ?? string.Empty;
                vm.Domain = rdp.Domain ?? string.Empty;
                vm.UserName = rdp.UserName ?? string.Empty;
                vm.AdminSession = rdp.AdminSession;
                vm.KeyboardPassThrough = rdp.KeyboardPassThrough;
                vm.RedirectClipboard = rdp.RedirectClipboard;
                vm.SmartSizing = rdp.SmartSizing;
                vm.IgnoreCertificateErrors = rdp.IgnoreCertificateErrors;
                vm.OfferSources(enabledSources, rdp.Credential?.Source);
                vm.LoadSignIn(rdp.Credential, rdp.CredentialProtection, rdp.GatewayHost, rdp.GatewayUsage, rdp.WatchedServices);
                break;
            case TerminalConnection t:
                vm.Shell = t.Shell;
                vm.WorkingDirectory = t.WorkingDirectory ?? string.Empty;
                vm.Arguments = t.Arguments ?? string.Empty;
                vm.StartScript = t.StartScript ?? string.Empty;
                vm.SessionLogging = t.SessionLogging;
                break;
            case SshConnection ssh:
                vm.SshProtocol = ssh.Protocol;
                vm.Host = ssh.Host;
                vm.SshPort = ssh.Port?.ToString() ?? string.Empty;
                vm.SshUserName = ssh.UserName ?? string.Empty;
                vm.IdentityFile = ssh.IdentityFile ?? string.Empty;
                vm.JumpHost = ssh.JumpHost ?? string.Empty;
                vm.LegacyAlgorithms = ssh.LegacyAlgorithms;
                vm.SshArguments = ssh.Arguments ?? string.Empty;
                vm.SshCredential.Load(ssh.Credential, enabledSources);
                vm.SessionLogging = ssh.SessionLogging;
                break;
            case WebConnection web:
                vm.Url = web.Url;
                vm.OpenIn = web.OpenIn;
                break;
            case KeyVaultConnection kv:
                vm.VaultUri = kv.VaultUri;
                vm.TenantId = kv.TenantId ?? string.Empty;
                break;
            case WebAppConnection app:
                vm.WebAppResourceId = app.ResourceId;
                vm.WebAppTenantId = app.TenantId ?? string.Empty;
                break;
            case StorageAccountConnection storage:
                vm.StorageResourceId = storage.ResourceId;
                vm.StorageTenantId = storage.TenantId ?? string.Empty;
                vm.StorageContainer = storage.Container ?? string.Empty;
                break;
        }
        if (entry is RdpConnection or SshConnection)
        {
            vm.MySignIn = new PersonalSignInViewModel(isRdp: entry is RdpConnection, onFolder: false);
            vm.MySignIn.Load(personalSignIn, enabledSources);
            vm.AttachPersonal(vm.MySignIn, nameof(SharedSignInNote));
        }
        return vm;
    }

    /// <summary>The user's own sign in as entered (an entry's, or a folder's for RDP entries), or null when it is off.</summary>
    public PersonalSignIn? BuildPersonalSignIn() => MySignIn?.Build();

    /// <summary>Folders: the user's own sign in for SSH and telnet entries, or null when it is off.</summary>
    public PersonalSignIn? BuildPersonalSshSignIn() => MySshSignIn?.Build();

    /// <summary>A problem with the user's own sign ins, or null.</summary>
    private string? PersonalProblem()
    {
        // Remote Credential Guard only matters for RDP; on an SSH entry the protection fields are not shown.
        var protection = IsRdp || IsFolder ? SelectedProtection.Value : null;
        return MySignIn?.Problem(protection) ?? MySshSignIn?.Problem(null);
    }

    public bool Validate()
    {
        if (!CanEditShared)
        {
            // Only the user's own sign in can change here.
            ValidationMessage = PersonalProblem() ?? string.Empty;
            return ValidationMessage.Length == 0;
        }
        if (string.IsNullOrWhiteSpace(Name)) { ValidationMessage = "Name is required."; return false; }
        if (!string.IsNullOrWhiteSpace(IconColour) && IconColours.Normalise(IconColour) is null)
        { ValidationMessage = "Icon colour must be a hex colour such as #F85149, or blank to inherit."; return false; }
        if (IsRdp && string.IsNullOrWhiteSpace(Host)) { ValidationMessage = "Host is required."; return false; }
        if (ShowRdpFields && !string.IsNullOrWhiteSpace(Port) && (!int.TryParse(Port, out var p) || p is < 1 or > 65535))
        { ValidationMessage = "Port must be a number between 1 and 65535."; return false; }
        if (ShowRdpFields && ShowVaultFields)
        {
            if (KeyVault.VaultNames.NormaliseVaultUri(CredentialVault) is null) { ValidationMessage = "Enter the credential's vault name or its https://name.vault.azure.net address."; return false; }
            if (KeyVault.VaultNames.ItemNameProblem(CredentialSecret) is { } problem) { ValidationMessage = $"Secret name: {problem}"; return false; }
        }
        if (ShowRdpFields && ShowOnePasswordFields)
        {
            OnePasswordReference.TryParse(BuildCredential()!, out var problem);
            if (problem is not null) { ValidationMessage = problem; return false; }
        }
        if (ShowRdpFields && ShowCredentialManagerFields && Plugins.CredentialManager.CredentialManagerProvider.Problem(BuildCredential()!) is { } cmProblem)
        { ValidationMessage = cmProblem; return false; }
        if (ShowRdpFields && ShowCredentialNote && SelectedProtection.Value == CredentialProtection.RemoteCredentialGuard)
        { ValidationMessage = "Remote Credential Guard signs in as the logged on user, so it cannot use a vault credential. Pick one or the other."; return false; }
        if (ShowRdpFields && !string.IsNullOrWhiteSpace(GatewayHost) && Uri.CheckHostName(GatewayHost.Trim().Split(':')[0]) == UriHostNameType.Unknown)
        { ValidationMessage = "Gateway must be a host name, for example rdgw.contoso.com."; return false; }
        if (IsSsh && string.IsNullOrWhiteSpace(Host)) { ValidationMessage = "Host is required."; return false; }
        if (IsSsh && Host.Trim().Contains(' ')) { ValidationMessage = "Host must be a single name or address, with no spaces. Put a user name in User name."; return false; }
        if (IsSsh && !string.IsNullOrWhiteSpace(SshPort) && (!int.TryParse(SshPort, out var sp) || sp is < 1 or > 65535))
        { ValidationMessage = "Port must be a number between 1 and 65535."; return false; }
        if (ShowSshCredential && SshCredential.Validate() is { } sshProblem) { ValidationMessage = sshProblem; return false; }
        if (IsWeb && Core.Models.WebConnection.Normalise(Url) is null)
        { ValidationMessage = "Enter a web address, for example https://fw01.contoso.local. Only http and https are allowed."; return false; }
        if (IsKeyVault && KeyVault.VaultNames.NormaliseVaultUri(VaultUri) is null) { ValidationMessage = "Enter the vault name or its https://name.vault.azure.net address."; return false; }
        if (IsWebApp && AppService.WebAppId.Parse(WebAppResourceId) is null)
        { ValidationMessage = "Paste the app's resource ID (/subscriptions/.../providers/Microsoft.Web/sites/name) or its Azure portal address. Pin from the Azure browser to skip this."; return false; }
        if (IsStorage && Storage.StorageAccountId.Parse(StorageResourceId) is null)
        { ValidationMessage = "Paste the storage account's resource ID (/subscriptions/.../providers/Microsoft.Storage/storageAccounts/name) or its Azure portal address. Pin from the Azure browser to skip this."; return false; }
        if (IsStorage && !string.IsNullOrWhiteSpace(StorageContainer) && Storage.BlobPaths.ValidateContainerName(StorageContainer.Trim()) is { } containerProblem
            && StorageContainer.Trim() is not ("$root" or "$web" or "$logs"))
        { ValidationMessage = containerProblem; return false; }
        if (PersonalProblem() is { } personalProblem) { ValidationMessage = personalProblem; return false; }
        ValidationMessage = string.Empty;
        return true;
    }

    public void ApplyTo(ConnectionFolder folder)
    {
        folder.Name = Name.Trim();
        folder.Description = Blank(Description);
        folder.Defaults.Port = int.TryParse(Port, out var p) ? p : null;
        folder.Defaults.Domain = Blank(Domain);
        folder.Defaults.UserName = Blank(UserName);
        folder.Defaults.AdminSession = AdminSession;
        folder.Defaults.KeyboardPassThrough = KeyboardPassThrough;
        folder.Defaults.RedirectClipboard = RedirectClipboard;
        folder.Defaults.SmartSizing = SmartSizing;
        folder.Defaults.IgnoreCertificateErrors = IgnoreCertificateErrors;
        folder.Defaults.Credential = BuildCredential();
        folder.Defaults.CredentialProtection = SelectedProtection.Value;
        folder.Defaults.GatewayHost = Blank(GatewayHost);
        folder.Defaults.GatewayUsage = SelectedGateway.Value;
        folder.Defaults.WatchedServices = BuildWatchedServices();
        folder.Defaults.SshUserName = Blank(SshUserName);
        folder.Defaults.SshCredential = SshCredential.Build();
        folder.Defaults.SessionLogging = SessionLogging;
        folder.Defaults.IconColour = IconColours.Normalise(IconColour);
        folder.Defaults.Icon = EntryIcons.Find(IconKey)?.Key ?? Blank(IconKey);
    }

    public void ApplyTo(ConnectionEntry entry)
    {
        entry.Name = Name.Trim();
        entry.Description = Blank(Description);
        entry.Favourite = Favourite;
        entry.IconColour = IconColours.Normalise(IconColour);
        entry.Icon = EntryIcons.Find(IconKey)?.Key ?? Blank(IconKey);
        entry.Tags = Tags.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        switch (entry)
        {
            case RdpConnection rdp:
                rdp.Host = Host.Trim();
                rdp.Port = int.TryParse(Port, out var p) ? p : null;
                rdp.Domain = Blank(Domain);
                rdp.UserName = Blank(UserName);
                rdp.AdminSession = AdminSession;
                rdp.KeyboardPassThrough = KeyboardPassThrough;
                rdp.RedirectClipboard = RedirectClipboard;
                rdp.SmartSizing = SmartSizing;
                rdp.IgnoreCertificateErrors = IgnoreCertificateErrors;
                rdp.Credential = BuildCredential();
                rdp.CredentialProtection = SelectedProtection.Value;
                rdp.GatewayHost = Blank(GatewayHost);
                rdp.GatewayUsage = SelectedGateway.Value;
                rdp.WatchedServices = BuildWatchedServices();
                break;
            case TerminalConnection t:
                t.Shell = Shell;
                t.WorkingDirectory = Blank(WorkingDirectory);
                t.Arguments = Blank(Arguments);
                t.StartScript = Blank(StartScript);
                t.SessionLogging = SessionLogging;
                break;
            case SshConnection ssh:
                ssh.Protocol = SshProtocol;
                ssh.Host = Host.Trim();
                ssh.Port = int.TryParse(SshPort, out var sshPort) ? sshPort : null;
                ssh.UserName = Blank(SshUserName);
                ssh.IdentityFile = Blank(IdentityFile);
                ssh.JumpHost = Blank(JumpHost);
                ssh.LegacyAlgorithms = LegacyAlgorithms;
                ssh.Arguments = Blank(SshArguments);
                ssh.Credential = SshCredential.Build();
                ssh.SessionLogging = SessionLogging;
                break;
            case WebConnection web:
                web.Url = Core.Models.WebConnection.Normalise(Url)?.ToString() ?? Url.Trim();
                web.OpenIn = OpenIn;
                break;
            case KeyVaultConnection kv:
                kv.VaultUri = KeyVault.VaultNames.NormaliseVaultUri(VaultUri)?.ToString() ?? VaultUri.Trim();
                kv.TenantId = Blank(TenantId);
                break;
            case WebAppConnection app:
                app.ResourceId = AppService.WebAppId.Parse(WebAppResourceId)?.ToString() ?? WebAppResourceId.Trim();
                app.TenantId = Blank(WebAppTenantId);
                break;
            case StorageAccountConnection storage:
                storage.ResourceId = Storage.StorageAccountId.Parse(StorageResourceId)?.ToString() ?? StorageResourceId.Trim();
                storage.TenantId = Blank(StorageTenantId);
                storage.Container = Blank(StorageContainer);
                break;
        }
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
