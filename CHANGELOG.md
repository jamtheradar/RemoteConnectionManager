# Changelog

All notable changes to Remote Connection Manager are listed here. Each release on the
[Releases](https://github.com/jamtheradar/RemoteConnectionManager/releases) page has an installer.

## [Unreleased]

## [0.7.0] - 2026-12-18

### Added
- Custom icons on entries, so a database server can look like a database. In the entry editor, pick one from the Icon list (server, database, firewall, switch, printer, mail and about 40 others), or leave it on the type's own icon. The tree and the entry's tabs show it, in the entry's icon colour, and the (RDP) style prefix still shows the type. It is saved with the entry, so everyone using the shared database or connections file sees it.
- Folders can set an icon for everything in them, the same way as the icon colour: give a SQL folder the database icon and every entry in it, and in the folders inside it, shows a database. An entry's own icon wins, then the nearest folder's. The folder itself keeps the folder icon.

### Changed
- Updated WebView2, Microsoft.Extensions.Hosting and the Key Vault keys package.

### Security
- Moved Microsoft.Bcl.Cryptography, which the shared database support pulls in, to 11.0.1 for CVE-2026-128145 (a .NET denial of service flaw), and System.Security.Cryptography.Pkcs to 11.0.1 with it.

## [0.6.0] - 2026-12-12

### Added
- Your own sign in on RDP, SSH and telnet entries. In the entry editor, tick "Use my own sign in for this entry" at the bottom and set your user name, domain (RDP) and credential (Windows, Key Vault, 1Password or Credential Manager). It replaces the shared user name, domain and credential for you only, and is saved to your profile (the shared database, or your settings.json with a connections file), never to the shared entry. A blank user name means you, the logged on user, even when the shared entry names an account; a blank domain keeps the shared one. The dashboard marks sign in rows that use it.
- Your own sign in on folders too, with one for the RDP entries in the folder and a separate one for its SSH and telnet entries. It applies to everything in the folder and the folders inside it. The nearest one wins: your own sign in on the entry, then on the nearest folder above, and any of yours beats the shared sign in wherever that is set. The folder's dashboard lists them.
- Folders, and RDP, SSH and telnet entries, you can only view (no Edit) still open in the editor, with the shared settings read only, so you can set your own sign in.

### Changed
- The entry editor says at the top who gets what you save: everyone who can see the entry in the shared database, or anyone who opens the same connections file. When you have your own sign in, the shared sign in section says it is replaced for you.
- The entry editor can be resized. Save and Cancel stay in view while the form scrolls, and the size you drag it to is kept until RCM closes.
- The password generator has its own icon (a shuffle sign, in pink) so it is no longer confused with Key Vault's key.

## [0.5.0] - 2026-12-11

### Added
- Windows Credential Manager as a credential source for RDP sign in and the Send password. Pick "Windows Credential Manager" and give the name of a generic credential; the box lists your generic credentials. Only the name is stored, so a shared connections database can point everyone at the same name while each person keeps their own password. Windows credentials (the `TERMSRV/host` kind Remote Desktop saves) cannot be read by apps, and RCM says so if the name is one.
- The dashboard's signed in sessions now show when the host last started and how long it has been up. It is read over the same connection as the sessions, so it needs no WinRM.

### Changed
- Moved to Microsoft.Data.SqlClient 8.0 for the shared database, with its separate Azure package for Entra sign in. Updated WebView2, MsRdpEx, ConPTY and other packages.

## [0.4.1] - 2026-11-25

### Fixed
- The left rail buttons now act on every click. Clicking Favourites again turns the filter off, and the Home button always goes back to the full list (it clears the favourites and text filters). A bar above the tree says when only favourites are shown, with a Show all button, and the count shows how many entries are listed.

## [0.4.0] - 2026-11-23

### Added
- Move entries and folders to another folder or the top level:
  - Drag them in the navigation tree. Dropping on a folder moves into it; dropping on an entry moves into that entry's folder; dropping on empty space moves to the top level. Closed folders open if you hover on them, and the tree scrolls near its edges. Moving a folder asks first.
  - Or right click > Move to... (Ctrl+M in the tree) and pick a folder from a list you can filter. Places you cannot move to are greyed with the reason.
  - In the shared database, moving an entry needs Edit on both folders, and moving a folder needs Manage on it and Edit on where it goes. A moved folder keeps its own permissions but now inherits from its new parent, so the tree reloads afterwards.
- Azure Web App entries (APP) for Web Apps and Function Apps. Opening one shows a tab like the portal's Overview page:
  - Status, default domain, App Service plan and tier, runtime stack, OS, region, HTTPS only, TLS, managed identity, outbound IPs and more.
  - Browse, Start, Stop and Restart (Stop and Restart ask first), Open in portal and Copy resource ID.
  - A slot picker for deployment slots. Everything in the tab applies to the slot shown.
  - Environment variables (app settings) and connection strings, with values hidden until you show them. You can add, edit and remove them, and set the deployment slot setting tick. Copy uses the self-clearing clipboard. Key Vault references are flagged and open the vault.
  - Save lists the changes by name, warns that it restarts the app, and checks that nobody changed the settings in Azure since you loaded them.
- Azure Storage account entries (STG) with a blob browser, in the spirit of Azure Storage Explorer:
  - Containers on the left; create one, or delete one by typing its name.
  - A folder style listing with a breadcrumb, Up (Backspace), a name filter and Load more for very large folders.
  - Properties and metadata of the selected blob.
  - Upload files or whole folders, from buttons or by dragging them from Explorer. If files already exist you choose to replace or skip them.
  - Download files or folders (folders keep their tree). Blob names Windows cannot use are cleaned, and names that would land outside the chosen folder are skipped.
  - New folder, Rename (F2) and Delete (Delete key, asks first and says whether soft delete can get the blob back).
  - Accounts with a hierarchical namespace (Data Lake Gen2) get real folders and one-step rename and delete. Elsewhere a rename copies on the server and then deletes the original, and a folder rename only deletes the originals if every copy worked.
  - Transfers run in a panel at the bottom with progress and Cancel, so you can keep browsing.
  - An Overview with replication, namespace, endpoints, soft delete, versioning, firewall and key access settings.
  - Signs in with Entra ID only, never account keys or SAS. Your account needs a Storage Blob Data role (Reader to browse and download, Contributor to change things); refusals say so.
- The Azure browser (Ctrl+Shift+K) now lists Web Apps and storage accounts next to Key Vaults, so you can open them or pin them to the tree.

## [0.3.0] - 2026-11-11

### Added
- Silent all users install for MDM tools such as Intune: `setup.exe /VERYSILENT /ALLUSERS /SUPPRESSMSGBOXES /NORESTART` installs to `C:\Program Files\RemoteConnectionManager`. The README lists the uninstall command and detection rule.
- Default settings for new users. A `default-settings.json` in `C:\ProgramData\RemoteConnectionManager` is copied to a user's settings the first time they run RCM, for example to point everyone at the shared SQL database.
  - The installer puts it there from a `default-settings.json` next to the setup exe, or from `/DEFAULTSETTINGS=<file>`, on all users installs.
- Environment variables such as `%OneDrive%` now work in the connections file path.

### Changed
- A silent install no longer asks about a missing .NET 10 Desktop Runtime. It installs anyway and notes it in the setup log.
- Setup run as SYSTEM without `/ALLUSERS` now stops with exit code 1, rather than installing into the SYSTEM profile where no one can use it.

## [0.2.0] - 2026-11-06

### Added
- Password generator. Open it from the command bar (key icon) or with Ctrl+Shift+G, and it copies the password to the clipboard.
  - Types: random, memorable (words) and PIN, with a length slider.
  - Random passwords can include numbers and symbols, and always have at least one of each type chosen.
  - Memorable passwords can use a separator, capitals and a number.
  - A bar shows how strong the password is.
  - Passwords come from the Windows crypto random number source.
  - The clipboard copy stays out of clipboard history and cloud clipboard, and is cleared after 30 seconds.
  - Your last choices are saved. Generated passwords are never saved.
- Generate button in the Key Vault item editor. It puts the password straight into the Value field.
- "Ignore certificate errors" RDP option. It connects without the "identity of the remote computer cannot be verified" prompt.
  - Set it on a connection, a folder or as a document default. Connections and subfolders inherit it.
  - It is shown on the dashboard with the other RDP settings.
  - The mRemoteNG import brings it across from `RDPAuthenticationLevel="NoAuth"`.

### Fixed
- Text boxes across the app had double padding, which pushed text off centre in search and filter boxes.
- The Key Vault tab no longer shows "Nothing matches the filter" over the list while items are loading or showing.

## [0.1.0] - 2026-11-06

The first release.

### Added
- **Connections**
  - Folders with settings inherited from parent folders and the document defaults.
  - A navigation tree with a filter, and inherited icon colours.
  - Quick connect from the status bar.
- **Import** from mRemoteNG (`confCons.xml`), Devolutions RDM (`.rdm` or RDP `.csv`) and Royal TS (`.rtsz`). Passwords are not imported.
- **Storage**
  - A local JSON file that reloads when it changes on disk.
  - Or a shared SQL Server or Azure SQL database, signed in with Windows or Microsoft Entra.
  - In the database, permissions are managed in RCM and enforced by the database. Preferences are kept per person.
  - Import and export between the two in JSON.
- **Remote Desktop**
  - Sessions in tabs that resize with the window, with keyboard pass through and clipboard.
  - Passwords from Azure Key Vault or 1Password, read when the session connects. They are never saved.
  - RD Gateway, Restricted Admin and Remote Credential Guard.
  - Move a session to its own window, or to full screen on any display.
- **Terminals**
  - PowerShell 7, Windows PowerShell and cmd tabs, with start scripts. Ctrl+T opens a quick shell.
  - SSH through Windows' `ssh.exe`, with an option for older algorithms.
  - A built in telnet client.
  - Send password and Send user name from Key Vault or 1Password.
- **Websites** open in the default browser or a WebView2 tab.
- **Session logs** for PowerShell, cmd, SSH and telnet tabs.
  - Plain text, on by default and kept for 90 days.
  - Passwords, secrets and keys that RCM recognises are masked.
- **Azure Key Vault browser**
  - Signs in through the Windows account manager.
  - Browse vaults or pin them to the tree.
  - Manage secrets, keys and certificates.
  - Copied values are cleared after 30 seconds.
- **Plugins**
  - Key Vault, 1Password and Server checks, each switched on or off in Settings.
  - Server checks show services and hardware stats for a host. They read only and never change the host.
- **Installer**
  - Installs for the current user or for all users.
  - Needs the .NET 10 Desktop Runtime (x64).

[Unreleased]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.7.0...HEAD
[0.7.0]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.6.0...v0.7.0
[0.6.0]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.5.0...v0.6.0
[0.5.0]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.4.1...v0.5.0
[0.4.1]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.4.0...v0.4.1
[0.4.0]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/jamtheradar/RemoteConnectionManager/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/jamtheradar/RemoteConnectionManager/releases/tag/v0.1.0
