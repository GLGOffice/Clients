# GLGOffice.Clients

Open Clients.slnx with .NET 10 or run the Windows x64 desktop build with the .NET 10 Desktop Runtime. Choose the same local invoice mirror used by Invoices. Edit contact fields, manage address and contact presets, or archive obsolete clients. Save before syncing the folder from Invoices. Reopen the folder to refresh changes from another workstation.

## V1 contract

GLGOffice.Clients owns Clients.xml and its schema (urn:glgoffice:clients:v1). Client IDs are immutable lowercase UUIDs. Invoices owns all pricing. The directory application does not open or change Prices.xml.

Tax IDs remain strings. For invoice matching, use trimmed uppercase tax ID when supplied, otherwise a normalized legal name. Ambiguous duplicate identities fail validation. Offline imports derive the initial ID deterministically. The desktop app assigns a GUID once. Editing a name or tax ID preserves it. Archive instead of deleting so historical prices remain referentially valid.

Timestamps are UTC. The latest edit wins per client. A save re-reads on-disk records under a local writer lock and atomically replaces Clients.xml.

## Build

    dotnet build Clients.slnx -c Release
    dotnet run --project Checks -c Release
    dotnet publish Desktop -c Release -r win-x64 --self-contained false
    dotnet pack src/GLGOffice.Clients -c Release

Use Conventional Commits. Set Version in Directory.Build.props and add a matching changelog heading. A new prerelease version on main publishes once after checks pass. For a stable release push a matching vX.Y.Z tag. The workflow ships the Windows app, NuGet library and SHA-256 manifest to GitHub Releases.

### Optional V1 presets

City, Address and Phone remain the defaults. Each Client can additionally contain repeated AddressPreset (Label, City, Address) followed by ContactPreset (Label, Person, Phone, optional Email). Labels are unique within each group. Presets merge together with their client by updatedUtc. Upgrade all readers before using presets as older strict validators reject unknown elements.

RS.ge sends only the selected tax identifier to the Revenue Service on request. Confirm the returned legal name before saving. This does not establish VAT registration.

### Desktop preview

![Client directory with sample addresses and contact counts](https://github.com/GLGOffice/Clients/releases/download/v1.0.0-beta.3/Clients.png)
