using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly ListView summary=new(){
        AccessibleName="მიმოხილვა",Dock=DockStyle.Fill,SmallImageList=Art.Icons,FullRowSelect=true,
        View=View.Details,MultiSelect=false,HideSelection=false,ShowItemToolTips=true,
        HeaderStyle=ColumnHeaderStyle.Nonclickable
    };
    readonly List<TabPage> recordTabs=[];
    readonly List<Action> refreshActions=[];
    ToolStripButton openSummary=null!,copySummary=null!;

    void BuildSummary()
    {
        Office.Dress(summary);
        var page=new TabPage("საერთო"){Padding=new Padding(4)};
        tabs.TabPages.Insert(0,page);
        page.ImageKey="book_open";
        tabs.SelectedTab=page;
        var tools=Bar();tools.GripStyle=ToolStripGripStyle.Hidden;
        var create=new ToolStripDropDownButton("დამატება",Art.Icon("add"));
        tools.Items.Add(create);
        foreach(var target in recordTabs){
            int index=recordTabs.IndexOf(target);
            create.DropDownItems.Add((string)target.Tag!,Art.Icon(target.ImageKey!),(_,_)=>Run(()=>{
                tabs.SelectedTab=target;
                Change(index,-1);
            }));
        }
        create.DropDownItems.Add(new ToolStripSeparator());
        create.DropDownItems.Add("ქვეკლიენტი",Art.Icon("user_add"),(_,_)=>Run(()=>{
            if(current!=null)Add(current.Id);
        }));
        openSummary=Tool(tools,"გახსნა","folder",OpenSummary);
        copySummary=Tool(tools,"კოპირება","page_white_add",()=>{
            if(summary.SelectedItems.Count>0&&summary.SelectedItems[0].SubItems[2].Text is {Length:>0} value)Clipboard.SetText(value);
        });
        foreach(var name in new[]{"ტიპი","ნიშნული","მნიშვნელობა","პირი / ქალაქი"})summary.Columns.Add(name);
        summary.Resize+=(_,_)=>{
            int w=Math.Max(490,summary.ClientSize.Width-18);
            summary.Columns[0].Width=w*21/100;
            summary.Columns[1].Width=w*20/100;
            summary.Columns[2].Width=w*41/100;
            summary.Columns[3].Width=w*18/100;
        };
        summary.SelectedIndexChanged+=(_,_)=>openSummary.Enabled=copySummary.Enabled=summary.SelectedItems.Count>0;
        summary.ItemActivate+=(_,_)=>Run(OpenSummary);
        summary.KeyDown+=(_,e)=>{
            if(e.KeyData==(Keys.Control|Keys.C)){copySummary.PerformClick();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Insert){create.ShowDropDown();e.SuppressKeyPress=true;}
        };
        page.Controls.AddRange([summary,tools]);
    }

    void OpenSummary()
    {
        if(summary.SelectedItems.Count==0)return;
        switch(summary.SelectedItems[0].Tag){
            case Client client:Reveal(client);break;
            case ListViewItem item:
                var list=item.ListView!;
                tabs.SelectedTab=(TabPage)list.Parent!;
                item.Selected=item.Focused=true;
                item.EnsureVisible();list.Focus();
                break;
        }
    }

    void FillSummary()
    {
        summary.BeginUpdate();
        try{
            summary.Items.Clear();
            openSummary.Enabled=copySummary.Enabled=false;
            if(current==null)return;
            string? previousType=null;
            void AddRow(string[] cells,string icon,object target){
                string tip=string.Join("   •   ",cells.Where(t=>t.Length>0));
                bool first=cells[0]!=previousType;
                previousType=cells[0];
                if(!first)cells[0]="";
                var row=new ListViewItem(cells){
                    Tag=target,ImageKey=first?icon:"",ToolTipText=tip,UseItemStyleForSubItems=false,
                    Font=Office.Bold,ForeColor=Office.Ink,BackColor=Office.Wash
                };
                row.SubItems[2].ForeColor=Office.Ink;
                row.SubItems[3].ForeColor=Office.Subtle;
                summary.Items.Add(row);
            }
            for(int i=0;i<lists.Count;i++){
                var tab=recordTabs[i];
                foreach(ListViewItem item in lists[i].Items){
                    string extra=item.SubItems.Count>2?item.SubItems[2].Text:"";
                    AddRow([(string)tab.Tag!,item.Text,item.SubItems[1].Text,extra],item.ImageKey!,item);
                }
            }
            foreach(var child in db.Clients.Records.Where(x=>x.ParentId==current.Id).OrderBy(x=>x.Name)){
                AddRow(["ქვეკლიენტი",child.TaxId??"",child.Name,child.Locations.Find(a=>a.IsPrimary)?.City??""],
                    child.Archived?"book_open":"user",child);
            }
        }finally{summary.EndUpdate();}
    }
}
