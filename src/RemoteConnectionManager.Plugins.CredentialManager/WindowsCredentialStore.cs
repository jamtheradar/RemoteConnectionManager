using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace RemoteConnectionManager.Plugins.CredentialManager;

/// <summary>What a credential's target holds, as Credential Manager files it.</summary>
public enum StoredCredentialKind
{
    /// <summary>Not in the vault.</summary>
    None,
    /// <summary>A generic credential: its password can be read.</summary>
    Generic,
    /// <summary>A Windows (domain) credential, such as TERMSRV/host saved by mstsc: only Windows' own sign in code can read its password.</summary>
    Windows,
}

/// <summary>
/// Thin wrapper over the Credential Manager API in advapi32. Reads the logged on user's own vault;
/// nothing is written or deleted.
/// </summary>
public static class WindowsCredentialStore
{
    private const int ErrorNotFound = 1168;

    /// <summary>Reads a generic credential. Null when there is none with that target name.</summary>
    public static (string? UserName, string Password)? ReadGeneric(string target)
    {
        if (!Native.CredReadW(target, Native.CredTypeGeneric, 0, out var handle))
        {
            var error = Marshal.GetLastWin32Error();
            if (error == ErrorNotFound) return null;
            throw new PluginException($"Could not read '{target}' from Credential Manager: {new Win32Exception(error).Message}");
        }
        try
        {
            var cred = Marshal.PtrToStructure<Native.CREDENTIAL>(handle);
            var blob = new byte[cred.CredentialBlobSize];
            if (blob.Length > 0) Marshal.Copy(cred.CredentialBlob, blob, 0, blob.Length);
            try
            {
                return (string.IsNullOrWhiteSpace(cred.UserName) ? null : cred.UserName.Trim(), DecodeSecret(blob));
            }
            finally
            {
                Array.Clear(blob);
            }
        }
        finally
        {
            Native.CredFree(handle);
        }
    }

    /// <summary>Whether a target is in the vault, and as which kind. Used to explain a failed read.</summary>
    public static StoredCredentialKind Find(string target)
    {
        if (Exists(target, Native.CredTypeGeneric)) return StoredCredentialKind.Generic;
        if (Exists(target, Native.CredTypeDomainPassword)) return StoredCredentialKind.Windows;
        return StoredCredentialKind.None;
    }

    /// <summary>Target names of the user's generic credentials, sorted, for the entry editor's suggestions.</summary>
    public static IReadOnlyList<string> ListGenericTargets()
    {
        if (!Native.CredEnumerateW(null, 0, out var count, out var list)) return Array.Empty<string>();
        try
        {
            var targets = new List<string>(count);
            for (var i = 0; i < count; i++)
            {
                var item = Marshal.ReadIntPtr(list, i * IntPtr.Size);
                var cred = Marshal.PtrToStructure<Native.CREDENTIAL>(item);
                if (cred.Type == Native.CredTypeGeneric && !string.IsNullOrWhiteSpace(cred.TargetName))
                    targets.Add(cred.TargetName);
            }
            return targets.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
        }
        finally
        {
            Native.CredFree(list);
        }
    }

    /// <summary>
    /// Credential Manager and cmdkey store the password as UTF-16. Some tools (Git Credential
    /// Manager, Python keyring on some versions) store UTF-8, so a blob with no zero high bytes is
    /// read as UTF-8 instead.
    /// </summary>
    public static string DecodeSecret(byte[] blob)
    {
        if (blob.Length == 0) return string.Empty;
        var looksUtf16 = blob.Length % 2 == 0;
        if (looksUtf16)
        {
            looksUtf16 = false;
            for (var i = 1; i < blob.Length; i += 2)
                if (blob[i] == 0) { looksUtf16 = true; break; }
        }
        var text = looksUtf16 ? Encoding.Unicode.GetString(blob) : Encoding.UTF8.GetString(blob);
        return text.TrimEnd('\0');
    }

    private static bool Exists(string target, int type)
    {
        if (!Native.CredReadW(target, type, 0, out var handle)) return false;
        Native.CredFree(handle);
        return true;
    }

    private static class Native
    {
        public const int CredTypeGeneric = 1, CredTypeDomainPassword = 2;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct CREDENTIAL
        {
            public int Flags;
            public int Type;
            public string TargetName;
            public string Comment;
            public long LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public string TargetAlias;
            public string UserName;
        }

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CredReadW(string target, int type, int flags, out IntPtr credential);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CredEnumerateW(string? filter, int flags, out int count, out IntPtr credentials);

        [DllImport("advapi32.dll")]
        public static extern void CredFree(IntPtr buffer);
    }
}
