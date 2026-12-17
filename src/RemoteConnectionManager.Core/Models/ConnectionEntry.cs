using System.Text.Json.Serialization;

namespace RemoteConnectionManager.Core.Models;

/// <summary>
/// Base for every leaf in the navigation tree. The JSON "type" discriminator picks the
/// concrete class: "rdp", "terminal", "keyvault", "ssh", "web", "webapp" or "storage". Never stores a password.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RdpConnection), "rdp")]
[JsonDerivedType(typeof(TerminalConnection), "terminal")]
[JsonDerivedType(typeof(KeyVaultConnection), "keyvault")]
[JsonDerivedType(typeof(SshConnection), "ssh")]
[JsonDerivedType(typeof(WebConnection), "web")]
[JsonDerivedType(typeof(WebAppConnection), "webapp")]
[JsonDerivedType(typeof(StorageAccountConnection), "storage")]
public abstract class ConnectionEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<string> Tags { get; set; } = new();
    public bool Favourite { get; set; }
    /// <summary>Icon colour as "#RRGGBB". Null inherits from the folders above, then the type's own colour.</summary>
    public string? IconColour { get; set; }
    /// <summary>Custom icon key from <see cref="EntryIcons"/>, for example "database". Null shows the type's icon. Not inherited.</summary>
    public string? Icon { get; set; }

    [JsonIgnore]
    public abstract ConnectionKind Kind { get; }

    /// <summary>Short protocol prefix shown in the tree, for example "(RDP)". Overrides must repeat [JsonIgnore]: System.Text.Json does not inherit it.</summary>
    [JsonIgnore]
    public abstract string Prefix { get; }

    public abstract ConnectionEntry Clone();

    protected void CopyBaseTo(ConnectionEntry target)
    {
        target.Id = Guid.NewGuid();
        target.Name = Name;
        target.Description = Description;
        target.Tags = new List<string>(Tags);
        target.Favourite = Favourite;
        target.IconColour = IconColour;
        target.Icon = Icon;
    }
}

public enum ConnectionKind
{
    Rdp,
    Terminal,
    KeyVault,
    /// <summary>SSH or telnet.</summary>
    Ssh,
    Web,
    /// <summary>Azure Web App or Function App.</summary>
    WebApp,
    /// <summary>Azure Storage account (blob containers).</summary>
    StorageAccount,
}
