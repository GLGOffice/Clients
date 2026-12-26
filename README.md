# GLGOffice.Clients

Open Clients.slnx with .NET 10 or run the Windows x64 desktop build with the .NET 10 Desktop Runtime. Choose the same local invoice mirror used by Invoices. Select a client to see their latest prices. Edit contact fields, archive obsolete clients or add a SKU price, then save. Use Invoices to sync that folder. Close and reopen the directory to refresh another application's changes.

## V1 contract

The independent GLGOffice.Clients assembly owns two UTF-8 XML documents and their embedded XSDs. Neither depends on an invoice type.

| Document | Namespace | Identity |
|---|---|---|
| Clients.xml | urn:glgoffice:clients:v1 | Immutable lowercase UUID |
| Prices.xml | urn:glgoffice:clients:prices:v1 | Client UUID, product key, GEL |

Tax IDs remain strings. For invoice matching, use trimmed uppercase tax ID when supplied, otherwise a normalized legal name. Ambiguous duplicate identities fail validation. Offline imports derive the initial ID deterministically. The desktop app assigns a GUID once. Editing a name or tax ID preserves it. Archive instead of deleting so historical prices remain referentially valid.

Use sku: followed by the trimmed uppercase article including leading zeros. For unnumbered products use name: followed by uppercase name, a vertical bar and uppercase unit. Each price is nonnegative, with at most two decimal places, including zero. Timestamps are UTC. Client and price records merge separately by latest update. Equal timestamps use ordinal serialized client order and the higher price. A save re-reads on-disk records under a local writer lock. Individual files are atomically replaced, with clients saved first. Both files must be backed up together.

## Build

    dotnet build Clients.slnx -c Release
    dotnet run --project Checks -c Release
    dotnet publish Desktop -c Release -r win-x64 --self-contained false
    dotnet pack src/GLGOffice.Clients -c Release

Use Conventional Commits. Set Version in Directory.Build.props and add a matching changelog heading. A new prerelease version on main publishes once after checks pass. For a stable release push a matching vX.Y.Z tag. The workflow ships the Windows app, NuGet library and SHA-256 manifest to GitHub Releases.

### Optional V1 presets

City, Address and Phone remain the defaults. Each Client can additionally contain repeated AddressPreset (Label, City, Address) followed by ContactPreset (Label, Person, Phone, optional Email). Labels are unique within each group. Presets merge together with their client by updatedUtc. Upgrade all readers before using presets as older strict validators reject unknown elements.

RS.ge sends only the selected tax identifier to the Revenue Service on request. Confirm the returned legal name before saving. This does not establish VAT registration.
