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

### Earlier V1 files

The earlier defaults were City, Address and Phone. Older clients may contain repeated AddressPreset (Label, City, Address) followed by ContactPreset (Label, Person, Phone, optional Email). Labels are unique within each group. Presets merge together with their client by updatedUtc. Upgrade all readers before using presets as older strict validators reject unknown elements.

RS.ge sends only the selected tax identifier to the Revenue Service on request. Confirm the returned legal name before saving. This does not establish VAT registration.

### Desktop preview

[Browse the Windows screenshot gallery](Screens.md). The examples use fictional records.

Select a client in the left pane to browse its record. Click **შეცვლა** or press F2 to edit identity, parent, tax status or category membership. **დასრულება** or F2 returns to the overview with edits pending. Press Ctrl+S to write all changes. New clients open in edit mode. The contact tabs work in both modes.

In the tree, choose **დეტალები** to show the primary phone and city, email, address, creation and modification dates, or compact rows. Selecting a group shows a member table. Double-click a member to open it. **საერთო** combines contacts, metadata, links and direct branches. Double-click an entry to jump to its tab or open a branch.

Press F6 to move between navigation and the current page. Use Ctrl+C in a contact list to copy the selected value. New records with no dependents can be discarded individually until saved. Save changes with Ctrl+S.

Use Ctrl+O to open a directory, Ctrl+Shift+N to add a branch and Ctrl+H to reveal a client in the hierarchy. In search, Enter opens the first match and Escape clears the filter. Right-click a client for shortcuts. In a contact list use Insert, Enter or Delete.

![Client directory with sample addresses and contact counts](https://github.com/GLGOffice/Clients/releases/download/v1.0.0-beta.7/Clients.png)

## Organization directory · V1

Start with a dedicated folder or the active Invoices desktop mirror. Use Ctrl+N for a root, the child action for a branch, Ctrl+F to find an entity, and Ctrl+S to save. New and edited records require a name and tax ID. Pick a parent from outside the current subtree. The tree can show the hierarchy, categories, country/region/city/district/street, creation day, modification day, a flat directory or labeled links. Each relationship is directed and separate from ownership.

The [client schema](src/GLGOffice.Clients/Clients.v1.xsd) uses a flat set of GUID records with optional ParentId, allowing any depth without embedding or copying a subtree. Clients.Categories.xml uses [Categories.v1.xsd](src/GLGOffice.Clients/Categories.v1.xsd). Color is three decimal RGB channels from 0 through 255, for example 36,101,165. Clients store repeated CategoryId elements only. The library validates references, cycles, timestamps and one primary per nonempty contact type. A missing taxpayer flag means unknown. Dates are UTC, displayed in local time. Unknown original creation dates use the last recorded update.

Telephone, Email and Location use label, value, isPrimary and optional person. The editor uses libphonenumber with a selectable country (Georgia initially) and saves E.164 numbers. The earlier combined presets are converted in memory. Review before saving. Unparseable contact strings move to metadata for manual correction. The desktop app copies the previous pair into .clients-backup before saving. Upgrade all readers to Clients beta.4 and Invoices beta.5 or later before syncing. Invoices owns prices and handles Drive synchronization.

Open the address editor's map for suggestions. Typing in map search sends that query to Photon after a pause. Clicking a point sends coordinates to reverse geocode. The selected pin stays exact even if the nearest named feature is offset. Drag to pan or use arrow keys, plus/minus and Enter. Manually entered coordinates work offline. Public map and geocoder endpoints are for light interactive use. Configure GLGOFFICE_PHOTON and GLGOFFICE_TILES with trusted compatible base URLs for private deployments. Map data © OpenStreetMap contributors. See CREDITS.txt for attribution.

![Categories and addresses](https://github.com/GLGOffice/Clients/releases/download/v1.0.0-beta.7/Clients-Categories.png)
