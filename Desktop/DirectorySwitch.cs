using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly DirectoryBrowser browser=new();
    SplitContainer detailSplit=null!;
    ToolStripButton showList=null!,showCard=null!;
    bool resetDirectoryOnShow;
    Client? CommandClient=>browser.Visible?browser.Selected?.Client:current;

    void DisplayDirectory()
    {
        if(browser.Visible){browser.FocusResults();return;}
        if(folder==null)Open();
        if(folder==null)return;
        request?.Cancel();
        detailSplit.Visible=false;browser.Visible=true;
        browser.Bind(db,current?.Id,resetDirectoryOnShow);
        resetDirectoryOnShow=false;
        browser.FocusResults();
    }

    void HideDirectory()
    {
        if(!browser.Visible)return;
        browser.Visible=false;detailSplit.Visible=true;
        Info();
    }

    void DisplayCard(bool edit=false)
    {
        if(browser.Visible){
            if(browser.Selected is not {} row){browser.FocusSearch();return;}
            HideDirectory();
            Reveal(row.Client);
            tabs.SelectedIndex=0;
        }
        if(edit&&current!=null)EditIdentity(true);
        else if(editor.Visible)tabs.Focus();
        else tree.Focus();
    }

    void FocusFind(){
        if(browser.Visible)browser.FocusSearch();
        else{search.Focus();search.SelectAll();}
    }
}
