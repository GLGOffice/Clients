# GLGOffice.Clients

Open Clients.slnx with .NET 10 or run the Windows x64 desktop build with the .NET 10 Desktop Runtime. Choose the same local invoice mirror used by Invoices. Edit contact fields, manage address and contact presets, or archive obsolete clients. Save before syncing the folder from Invoices. Reopen the folder to refresh changes from another workstation.

Use the globe menu or **Alt+L** to switch between **ქართული** and **English**. Georgian is the default. Each application remembers its own preference on this computer. Switching languages preserves the current draft, including unsaved fields. User data and XML values stay as entered. Windows supplies the language of system dialogs.

## Windows requirements

Install the **x64 [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)**. The ZIP is framework-dependent. Use a serviced Windows 11 release for new installations. For older PCs, [Microsoft lists](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md) Windows 10 Enterprise 1607, 1809 and 21H2. Check the exact edition and lifecycle. [2016 LTSB](https://learn.microsoft.com/lifecycle/products/windows-10-2016-ltsb) requires ESU after October 2026. [LTSC 2019](https://learn.microsoft.com/lifecycle/products/windows-10-enterprise-ltsc-2019) has extended support through 9 January 2029.

The SDK's Windows 7.0 API target does not certify Windows 7 or 8.1. CI tests the current Windows runner. Test printing, fonts, display scaling and online services on the actual deployment image before rollout.

## Finding an organization

**Ctrl+F** searches the local tree. Ordinary rows show an entity icon, name and gray tax ID. A search exposes matching contact details, category icons and the **Details** menu. Clear it with **Esc**. Use **Client → Entity type** or the tree context menu for a FatCow icon. **Automatic** interprets 11 digits as an individual and 9 as a company, including subclients. Other identifiers use a branch or group icon. An explicit choice is stored in the optional V1 `entityType` attribute. Recognized legacy icon metadata is converted on opening. **Client → Open GeoStat register** opens the public website without sending the selected client.

## Places and logos

- In the card tree, choose **Location**. **Group through** sets the depth for all addresses from country through state/region, city/village, district and street. Missing parts are skipped. Click **Flat** or press **Space** on a group to list its clients once. **Tree** restores the subgroups. Pick a different depth to reset branch overrides.
- An address can be a village or a pin without a street or postal code. Leave the address line empty to compose it from the available fields. Only returned fields are filled on a map lookup. Disable the address checkbox to move the pin alone.
- Choose **Client → Nearby clients** or **Nearby** on the Address tab. Pick a saved site or a temporary map point and change the radius in kilometres. Results are straight-line distances to other clients’ pinned sites. Archived clients are optional. **Show on map** displays the origin in red and numbered sites in distance order. Select a site to highlight it in green, or double-click its row to open that address. Distances are computed locally. The map requests tiles for the visible area.
- **Client → Client logo** accepts PNG or JPEG. The editor scales it to a PNG up to 224 px and embeds it as Base64 in `Logo/Data` or writes a linked PNG alongside the XML on save. `Logo/Href` stores its relative name. Children inherit the closest ancestor’s logo until they have their own. Use the parent option to restore inheritance. Links load in the background. Only content-addressed files inside the directory are supported. Keep those files with the XML when copying the directory.
- Upgrade all readers to Clients 1.0.0-beta.15 and Invoices 1.0.0-beta.11 or later before saving the new optional fields. Invoices syncs referenced logo files with Drive. Earlier strict V1 readers reject the added fields.


**Ctrl+N** starts with the tax ID. Tab moves directly to the name. With **Client → Auto-fill blank names from RS.ge** enabled, typing a complete 9- or 11-digit ID and pausing for 800 ms sends it to RS.ge if the name is blank. The command is enabled on startup. Turn it off for the current session to work manually. Check the suggested name before saving. Automatic lookup fills only the blank name. Editing either field or leaving the editor cancels pending work.

**Client → Check against RS.ge** (**Alt+R**) compares the current client with the Revenue Service. Press **Alt+R** again to cancel a pending request. Only the 9- or 11-digit ID is sent to RS.ge.

The comparison shows **Field**, **Current**, **Action** and **Registry**. From left to right, each row offers three actions.

| Action | Preview | Effect on confirmation |
| --- | --- | --- |
| Keep local | Current value in bold green, registry suggestion crossed out in red | Keep the client's value. The red icon never deletes anything. |
| No change | Both sides in blue | Skip the field, including an empty local field. |
| Use registry | Registry value in bold green, existing value crossed out in red | Fill the blank or replace the local value with the RS.ge value. |

- Matching or empty pairs disable all three actions. A local-only value allows **Keep local**. A registry-only value allows **No change** and **Use registry**.
- **Undo** reopens a row and restores keyboard focus. Its tooltip and accessible name include the pending action. A dash indicates a missing value and is never crossed out. **Tab** skips unavailable actions. **Space** activates the focused button. Use **Page Up**, **Page Down**, **Home** or **End** to scroll.
- **All fields** replaces pending choices with the requested action wherever it is available. Unavailable rows return to undecided. You can still undo individual rows.
- **Confirm** applies only pending registry values. You get an additional prompt before replacing existing data. Unchosen fields stay unchanged. **Esc** cancels the review. **Ctrl+S** saves applied changes from the client card.
- The registered name updates `Name`. The eight other values use optional V1 metadata keys with the prefix `RS.ge.` and the suffixes `RegisteredSubject`, `Status`, `VatPayer`, `StartDate`, `NonResident`, `Mortgage`, `Sequestration` and `AdditionalStatus`. The comparison shows dates in day/month/year order and retains the source text in XML.
- VAT registration, RS.ge status, the client’s taxpayer setting and the local archive flag are independent. A passive status can coexist with VAT registration. The RS.ge date never changes the date the client was added.

**Alt+G** opens the [Georgian public registry](https://enreg.reestri.gov.ge/main.php?m=new_index) from a client card. Enter at least two characters of the registered name or a full tax ID. Press **Enter** to send the query, check the legal form and status, and select a row with **Enter** or a double-click. Selection fills only the name and ID. A duplicate ID is rejected. Results come from the registry website and may differ from RS.ge. An unavailable registry never blocks manual entry.

## V1 contract

GLGOffice.Clients owns Clients.xml and its schema (urn:glgoffice:clients:v1). Client IDs are immutable lowercase UUIDs. Invoices owns all pricing. Prices.xml stays outside the directory application.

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

## Desktop commands

[Desktop design notes](Desktop/Design.md) explain the layout. The [Windows build](https://github.com/GLGOffice/Clients/actions/workflows/build.yml) retains **Clients-screens** for seven days with separate `ka` and `en` folders. The release contains the app, library and checksums.

**F8** opens **ცნობარი**, the contact directory. Select a category, city or branch filter on the left. Press **Ctrl+F** to search and use the adjacent list to restrict the search to one field. Press **Alt+P** to show or hide the reading pane. Click a letter to narrow the results by initial, or a column title to sort. The preview shows the matching phone, email or address even if it is secondary. Click a preview value to copy it or use **Ctrl+C** in the table to copy a tab-separated row. Select a preview tag to filter by it.

**F11**, **Enter** on a result or a double-click opens the selected client’s card. **F2** from the directory opens the full identity editor. **F8** returns to the same search and sort. **Alt+Left** leaves the directory without opening another client. Opening a different folder resets directory filters. In the search box, **Down** moves to the results and **Esc** clears all filters.

#### Editing the client card

Click the client name, VAT ID, brand or taxpayer value to edit it in place. Double-click an editable field in a table. **Enter** accepts the edit, **Esc** cancels it and **Ctrl+S** saves pending changes to disk. Moving to another field also accepts a valid edit. Use the address dialog for coordinates and structured fields.

- **F2** in the tree opens the full identity editor. In a list it edits the selected row’s main value or label. **Alt+F2** edits the client’s name.
- **F1** opens keyboard help. **F6** switches panes. Use **Enter** on an overview row to open its tab or follow a branch. **Ctrl+C** copies the full selected value.
- On the card, select a colored tag to toggle category membership. **+N** gives access to categories that did not fit. In the full editor, select several checkboxes or edit a shared category and preview its new color.
- During a tree search, **Details** switches between contact, email, address, date, compact and category views. The contact pane provides copy buttons and links to the selected record’s branches, parent and relationships. Searching for a secondary email or phone updates the corresponding shortcut.
- Use **შეცვლა** to edit the full identity, parent, tax status or category membership. **დასრულება** returns to browsing with changes pending. New clients open in edit mode. An unsaved record with no dependents can be discarded individually.

Use Ctrl+O to open a directory, Ctrl+Shift+N to add a branch and Ctrl+H to reveal a client in the hierarchy. In search, Enter opens the first match and Escape clears the filter. Right-click a client for shortcuts. In a contact list use Insert, Enter or Delete.

## Organization directory · V1

Start with a dedicated folder or the active Invoices desktop mirror. Use Ctrl+N for a root, the child action for a branch, Ctrl+F to find an entity, and Ctrl+S to save. New and edited records require a name and tax ID. Pick a parent from outside the current subtree. The tree can show the hierarchy, categories, country/region/city/district/street, creation day, modification day, a flat directory or labeled links. Each relationship is directed and separate from ownership.

The [client schema](src/GLGOffice.Clients/Clients.v1.xsd) uses a flat set of GUID records with optional ParentId, allowing any depth without embedding or copying a subtree. Clients.Categories.xml uses [Categories.v1.xsd](src/GLGOffice.Clients/Categories.v1.xsd). Color is three decimal RGB channels from 0 through 255, for example 36,101,165. Clients store repeated CategoryId elements only. The library validates references, cycles, timestamps and one primary per nonempty contact type. A missing taxpayer flag means unknown. Dates are UTC, displayed in local time. Unknown original creation dates use the last recorded update.

Telephone, Email and Location use label, value, isPrimary and optional person. The editor uses libphonenumber with a selectable country (Georgia initially) and saves E.164 numbers. The earlier combined presets are converted in memory. Review before saving. Unparseable contact strings move to metadata for manual correction. The desktop app copies the previous pair into .clients-backup before saving. Invoices owns prices and handles Drive synchronization.

Open the address editor's map for suggestions. Typing in map search sends that query to Photon after a pause. Clicking a point sends coordinates to reverse geocode. The selected pin stays exact even if the nearest named feature is offset. Drag to pan or use arrow keys, plus/minus and Enter. Manually entered coordinates work offline. Public map and geocoder endpoints are for light interactive use. Configure GLGOFFICE_PHOTON and GLGOFFICE_TILES with trusted compatible base URLs for private deployments. Map data © OpenStreetMap contributors. See CREDITS.txt for attribution.
