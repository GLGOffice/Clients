# Finding and editing clients

Finding a phone number and editing an organization have different space requirements. When comparing branches, the operator needs aligned columns and a stable selection. When changing a contact, the operator needs the organization tree, the complete set of presets and the parent relationship.

The default client card keeps the hierarchy and inline editing. **F8** switches to the directory. **F11** opens the selected card. Returning to the directory retains the active search, filter and sort. Both views use the same in-memory records. Viewing a secondary email never promotes it to the primary contact.

## Toolbar height and focus

The main commands fit in one toolbar. Moving the globe to the menu bar leaves the frequent editing commands visible in Georgian and English. On narrow windows, less frequent commands retain their icons, shortcuts and accessible names. Windows users can still navigate the menus with the keyboard.

[Microsoft’s ribbon guidelines](https://learn.microsoft.com/en-us/windows/win32/uxguide/cmd-ribbons) weigh command count against lost workspace. A tabbed ribbon would take space away from the document or directory here. Reconsider a ribbon if the app grows several distinct editing modes with their own command sets.

## Pane headers

[Windows XP Explorer](https://flylib.com/books/2/936/1/html/2/images/0321369890/graphics/03fig03.jpg) gives the window title and the task groups different visual weights. [Outlook 2007](https://unconfusing.com/assets/images/tutorial/outlook_email_setup_2007/outlook12.png) uses dark lettering on soft blue pane titles. [Outlook 2010](https://www.computerworld.com/article/1529290/outlook-2010-cheat-sheet.html) uses quieter backgrounds around the reading pane.

Both apps use 32-pixel pane headings at 96 DPI, with 11.25-point bold text, a white top highlight and a thin blue-gray rule. The client preview has a lighter background than the main heading. The gradient runs smoothly behind text. Gold highlights actionable controls and Windows supplies the high contrast colors.

Keep [SuiteControls.cs](SuiteControls.cs) in sync with [Invoices](https://github.com/GLGOffice/Invoices/blob/main/Invoices/GLGOffice.Invoices/Forms/SuiteControls.cs) so each app can build independently. Compare long names, highlighted rows, edit buttons and status text in the minimum-size and full-size captures.

## Desktop references

The comparisons below use contemporary user guides and screenshots.

| Reference | Interaction worth keeping | How Clients uses it |
| --- | --- | --- |
| [Windows XP Address Book, Outlook Express 6](https://albertpeia.com/philosophy/Windows-XP-Bible.pdf#page=151) | Several addresses can belong to one entry, with one default. A double-click opens the record. | One row per entity. Show the default contact until the operator searches for a specific one. |
| [Thunderbird 3.1, figure 4](https://www.jimspapers.ca/tamingyouremail/docs/Taming_Your_Email_With_Thunderbird_3.1_rev1.1.pdf#page=10) | A left address-book pane, contact list and selected record share the window. | Keep counts, results and contact details visible together. Hide the preview with Alt+P for a longer list. |
| [EssentialPIM, Contacts, pp. 34–35](https://unser-quartier.de/kali50plus/files/2016/03/EssentialPIM.pdf#page=35) | A contact group narrows the list. Details sit below the selected row. | Filter by shared category or any recorded city. Opening a category leaves the client’s memberships intact. |
| [Outlook 2010, Contacts](https://www.adelieinstitute.fr/extranet/logiciels/36-3-210/Outlook_2010.pdf#page=193) | Letter tabs provide direct access to names. | Build the index from the names in the result set. Selecting a letter filters the rows, so it also works when sorting by city. |
| [GoldMine Premium 9, Contact Search Center](https://1stdirect.com/wp-content/uploads/Docs/9.0/GM_Users_Guide.pdf#page=194) | A field selector sits directly above a results grid. | Searching email for a billing address displays that exact address, its label and its contact person. The primary email remains intact. |
| [Act! quick reference, p. 1](https://www.act.com/uploads/docs/en/actqrc.pdf#page=1) | F8 and F11 switch between list and detail. | Use the same keys, with labeled toolbar buttons and a View menu for discovery. |

## Checks for future changes

- Search for a formatted phone number or a secondary email. Verify that the displayed and copied contact refer to the same preset.
- Find an organization by its second city. Verify it appears once even with several locations there.
- Open a branch, return to the list and check the selected ID, active filter and sort direction. Then type a query with no results. A new child must never attach to the previous selection.
- At the minimum window size, keep search, menu, toolbar, selected row and preview reachable. Test the complete Georgian alphabet alongside Latin initials.
- Check the category labels and archive text without relying on color. Keep keyboard shortcuts in F1 help.
