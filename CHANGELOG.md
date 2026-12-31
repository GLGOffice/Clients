# Changelog

## 1.0.0-beta.16

- Preserve changes other editors or sync made to unrelated clients and categories, including an older version chosen during review.
- Stop a conflicting save before writing either XML file. Keep the draft available so its edits can be copied before reopening the directory.

## 1.0.0-beta.15

- Pick an exact map pin, keep incomplete rural addresses and fill more address components from Photon.
- Explore nested locations down to the street. Flatten a branch, search nearby sites by radius and open a pinned address directly from the results.
- Choose a FatCow entity type or detect companies and individuals from their IDs. Open GeoStat for manual checks.
- Inherit logos across branches and save a PNG inline or by relative link. Upgrade Invoices to 1.0.0-beta.11 before syncing these optional V1 fields.

## 1.0.0-beta.14

- Show the accepted RS.ge comparison value in bold green and the discarded value in red with a strikethrough. Keep missing values neutral and skipped rows blue.
- Replace each pending action with a single Undo button. Keep the field and original choice in its tooltip and accessible name.

## 1.0.0-beta.13

- Choose Keep local, No change or Use registry on each RS.ge row or across all eligible fields. Each choice shows a color preview and a single undo button.
- Disable unavailable actions, preserve missing values and stage changes until confirmation. Keep the separate prompt for overwrites.
- Test the five possible pairs of local and registry values, bulk choices, undo, keyboard focus and both interface languages.

## 1.0.0-beta.12

- Place each RS.ge action between the current and registry values. Use compact FatCow table icons and labels for Add, Replace, Same and No data in both languages.
- Highlight the old and proposed values when selected. Keep every change opt-in, confirm replacements and leave missing registry data untouched.
- Check action widths, keyboard scrolling and bulk selection in the Windows UI tests.

## 1.0.0-beta.11

- Compare all nine RS.ge fields in English or Georgian with **Alt+R**. Choose individual changes, select only blank destinations or cancel without modifying the client.
- Confirm replacements and save with **Ctrl+S**. Preserve missing values, manual names and the existing V1 taxpayer and archive settings. Automatic lookup still fills only a blank name.
- Align toolbars, tabs, tree icons, contact shortcuts and status indicators vertically. Keep the first line of search results aligned with the entity icon.

## 1.0.0-beta.10

- Switch between ქართული and English with the globe menu or **Alt+L**. Keep the active client, edits and directory filters.
- Use the compact single-row toolbar and pale blue pane headings. Ordinary tree rows show an automatic or configurable entity icon, the name and a gray tax ID. Searching reveals contact details, tags and shortcuts for the match.
- Start at the tax ID, then Tab to the name. After an 800 ms pause, RS.ge can fill a blank name. Turn this off in the Client menu. Press **Alt+R** to preview a manual lookup or cancel a request.
- Search Georgia’s public registry by name or ID with **Alt+G**. Review the status and legal form before choosing an entry.
- Keep client XML at V1 and store an optional icon choice as metadata. Keep screenshots in separate seven-day Actions artifacts.

## 1.0.0-beta.9

- Press F8 for the sortable directory and F11 to open a client card. Return to the same search and sorting with F8.
- Narrow the list by category, city, client type, archive status or initial. The alphabet includes Georgian and Latin initials from the current results.
- Search a single field or all fields. The reading pane shows the matching secondary phone, email or address. Copy individual values or a full row.
- Test directory navigation, empty results, secondary contact matches and the minimum window size on Windows.
- Keep the V1 XML contracts and invoice-owned prices unchanged.

## 1.0.0-beta.8

- Add a classic blue WinForms command bar, raised controls, gold selection, grouped column headers and larger FatCow icons.
- Edit client identity and individual contact fields in place. F2, Enter and Esc work alongside the full dialogs. Invalid edits stay visible for correction.
- Render shared category colors on shaded 16 and 32 px tag icons. Assign categories from the record, preview colors and show named tags in tree details.
- Show text and status dots for client and taxpayer state. Add a collapsible contact pane with copy actions and contextual navigation badges.
- Add F1 keyboard help and Windows checks covering tag rendering, overflow, keyboard editing, validation, cancelling and persistence.
- Keep the V1 XML contracts and invoice-owned prices unchanged.

## 1.0.0-beta.7

- Give the directory and selected client separate pane headers. Browse the client name, tax ID, brand, taxpayer status and categories before opening the editor with F2.
- Simplify tree rows and group related contacts in the overview. Keep detail choices, contact tabs and keyboard navigation.
- Add shortcuts for the first phone, email or address on a new record. Clarify how to open a directory and recover from a search with no matches.
- Reorganize contact, map and confirmation dialogs with aligned labels, larger FatCow icons and the affected client’s name where relevant.
- Extend the Windows checks to cover F2, new client actions and the minimum window layout. The V1 XML contract is unchanged.

## 1.0.0-beta.6

- Show VAT IDs and switchable details in the native client tree. Compare group members, search formatted numbers and open parents or linked clients.
- Add an overview with all contacts, fields, links and direct branches. Improve keyboard actions, inline validation, address layout and map selection.
- Protect pending edits with save, discard and cancel options. Support cancelling unreferenced drafts and prevent stale actions after filtering or changing clients.
- Include Windows screenshots of all views and app dialogs in the release. The V1 XML contract is unchanged.

## 1.0.0-beta.5

- Restore classic Windows menus, system toolbars, framed record fields, category swatches and full-width contact tabs with counts.
- Keep tree expansion per view and add search shortcuts, group counts, context actions and keyboard contact editing.

## 1.0.0-beta.4

- Add recursive client relationships, shared RGB categories and validated contacts within V1.
- Introduce a Georgian tree navigator, address map, Photon suggestions, reverse geocoding and international phone formatting.
- Convert legacy presets on open and keep a backup on save. Upgrade Invoices to beta.5 before sync.

## 1.0.0-beta.3

- Move the price contract and management to Invoices. Clients now reads and writes only Clients.xml. Update Invoices before syncing.
- Show contact counts and publish a sample directory screenshot with each build.

## 1.0.0-beta.2

- Add optional address and contact presets to Clients V1 and edit them in the directory.
- Preview a name from the Georgian Revenue Service before applying it.

## 1.0.0-beta.1

- Introduce independent V1 client and price schemas and the GLGOffice.Clients .NET library.
- Add client and last-price management in a Georgian Windows Forms desktop app.
- Validate identifiers, UTC timestamps and price references before saving.
