internal sealed partial class DirectoryForm
{
    readonly LanguageMenu language = new(Art.Icon("world"));
    internal static LanguageSession<DirectoryForm> Session(DirectoryForm first, string file) =>
        new(first, file, () => new DirectoryForm(), previous => previous.FinishField(true),
            (previous, next) => next.RestoreView(previous), _ => { });

    void RestoreView(DirectoryForm previousForm)
    {
        var old = previousForm;
        old.StopLookup();
        autoNames.Checked=old.autoNames.Checked;
        loading = true;
        try
        {
            db = old.db;
            folder = old.folder;
            changes = old.changes;
            drafts.UnionWith(old.drafts);
            pendingClients.UnionWith(old.pendingClients);
            foreach(var (name,png) in old.pendingLogos)pendingLogos[name]=png;
            previous = null;
            expanded.Clear();
            foreach (var pair in old.expanded) expanded[pair.Key] = pair.Value;
            if (old.previous is { } key)
                expanded[key] = Branches(old.tree.Nodes).Where(n => n.IsExpanded).Select(n => n.Name).ToHashSet();
            mode.SelectedIndex = old.mode.SelectedIndex;
            level.SelectedIndex = old.level.SelectedIndex;
            foreach(var (path,value) in old.flatPlaces)flatPlaces[path]=value;
            tree.Detail = old.tree.Detail;
            search.Text = old.search.Text;
            detailSplit.SplitterDistance = old.detailSplit.SplitterDistance;
            contactPane.CopyLayout(old.contactPane);
            resetDirectoryOnShow = old.resetDirectoryOnShow;
        }
        finally { loading = false; }
        SelectEntity(old.current);
        Rebuild();
        if (old.tree.SelectedNode is SectionNode group)
            tree.SelectedNode = tree.Nodes.Find(group.Name, true).FirstOrDefault() ?? tree.SelectedNode;
        tabs.SelectedIndex = old.tabs.SelectedIndex;
        if (current != null && old.identityEditor.Visible) EditIdentity(true, false);
        browser.RestoreLayout(old.browser);
        if (old.browser.Visible)
        {
            detailSplit.Visible = false;
            browser.Visible = true;
            browser.Bind(db, old.browser.Selected?.Client.Id, false);
            browser.FocusResults();
        }
        else if (old.search.Focused) search.Focus();
        else if (old.identityEditor.Visible) legal.Focus();
        else tree.Focus();
        Info();
    }
}
