using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly ListView summary=new(){
        AccessibleName="მიმოხილვა",Dock=DockStyle.Fill,SmallImageList=Art.Icons,FullRowSelect=true,
        View=View.Details,MultiSelect=false,HideSelection=false,ShowItemToolTips=true,
        HeaderStyle=ColumnHeaderStyle.Nonclickable
    };
    readonly Panel firstContact=new(){Dock=DockStyle.Fill,BackColor=Office.Paper,BorderStyle=BorderStyle.Fixed3D};
    readonly List<TabPage> recordTabs=[];
    readonly List<Action> refreshActions=[];
    ToolStripButton openSummary=null!,copySummary=null!,editSummary=null!;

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
        var choices=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false};
        var prompt=new Label{Text="დაამატეთ პირველი კონტაქტი",Font=Office.Bold,ForeColor=Office.Ink,
            TextAlign=ContentAlignment.MiddleCenter,Height=30};
        firstContact.Controls.AddRange([prompt,choices]);
        void PlaceChoices(){
            var area=firstContact.ClientSize;
            int y=Math.Max(1,(area.Height-choices.Height-prompt.Height)/2);
            prompt.SetBounds(0,y,area.Width,prompt.Height);
            choices.Location=new Point(Math.Max(0,(area.Width-choices.Width)/2),y+prompt.Height);
        }
        firstContact.Resize+=(_,_)=>PlaceChoices();
        choices.SizeChanged+=(_,_)=>PlaceChoices();
        foreach(var target in recordTabs){
            int index=recordTabs.IndexOf(target);
            void Add(){
                tabs.SelectedTab=target;
                Change(index,-1);
            }
            create.DropDownItems.Add((string)target.Tag!,Art.Icon(target.ImageKey!),(_,_)=>Run(Add));
            if(index<3){
                var button=Office.Button((string)target.Tag!,target.ImageKey!,138);
                button.Click+=(_,_)=>Run(Add);
                choices.Controls.Add(button);
            }
        }
        create.DropDownItems.Add(new ToolStripSeparator());
        create.DropDownItems.Add("ქვეკლიენტი",Art.Icon("user_add"),(_,_)=>Run(()=>{
            if(current!=null)Add(current.Id);
        }));
        editSummary=Tool(tools,"შეცვლა (F2)","pencil",()=>StartRow(summary));
        editSummary.ToolTipText="ადგილზე შეცვლა (F2)";
        openSummary=Tool(tools,"გახსნა","folder",OpenSummary);
        copySummary=Tool(tools,"კოპირება","page_copy",()=>{
            if(summary.SelectedItems.Count==0)return;
            var row=summary.SelectedItems[0];
            string value=row.Tag is ListViewItem original?original.SubItems[1].Text:row.SubItems[2].Text;
            if(value.Length>0)Clipboard.SetText(value);
        });
        foreach(var name in new[]{"ტიპი","ნიშნული","მნიშვნელობა","პირი / ქალაქი"})summary.Columns.Add(name);
        summary.Resize+=(_,_)=>{
            int w=Math.Max(490,summary.ClientSize.Width-4);
            summary.Columns[0].Width=w*21/100;
            summary.Columns[1].Width=w*23/100;
            summary.Columns[2].Width=w*38/100;
            summary.Columns[3].Width=w-summary.Columns[0].Width-summary.Columns[1].Width-summary.Columns[2].Width;
        };
        summary.SelectedIndexChanged+=(_,_)=>{
            openSummary.Enabled=copySummary.Enabled=summary.SelectedItems.Count>0;
            editSummary.Enabled=summary.SelectedItems.Count>0&&summary.SelectedItems[0].Tag is ListViewItem;
        };
        summary.KeyDown+=(_,e)=>{
            if(e.KeyData==(Keys.Control|Keys.C)){copySummary.PerformClick();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Insert){create.ShowDropDown();e.SuppressKeyPress=true;}
        };
        page.Controls.AddRange([firstContact,summary,tools]);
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
            openSummary.Enabled=copySummary.Enabled=editSummary.Enabled=false;
            if(current==null)return;
            string? previousType=null;
            bool tinted=true;
            void AddRow(string[] cells,string icon,object target){
                string tip=string.Join("   •   ",cells.Where(t=>t.Length>0));
                bool first=cells[0]!=previousType;
                previousType=cells[0];
                if(first)tinted=!tinted;else cells[0]="";
                var row=new ListViewItem(cells){
                    Tag=target,ImageKey=first?icon:"",ToolTipText=tip,UseItemStyleForSubItems=false,
                    Font=Office.Bold,ForeColor=Office.Ink
                };
                if(tinted)foreach(ListViewItem.ListViewSubItem cell in row.SubItems)cell.BackColor=Office.Wash;
                row.SubItems[2].ForeColor=Office.Ink;
                row.SubItems[3].ForeColor=Office.Subtle;
                summary.Items.Add(row);
            }
            for(int i=0;i<lists.Count;i++){
                var tab=recordTabs[i];
                foreach(ListViewItem item in lists[i].Items){
                    string extra=item.SubItems.Count>2?item.SubItems[2].Text:"";
                    // The city already has a column. Keep the exact source in the
                    // address tab and use it for copying, even when the summary is short.
                    string value=item.SubItems[1].Text;
                    string suffix=", "+extra;
                    if(item.Tag is GLGOffice.Clients.Location && extra.Length>0 && value.Length>suffix.Length &&
                        value.EndsWith(suffix,StringComparison.OrdinalIgnoreCase))value=value[..^suffix.Length];
                    AddRow([(string)tab.Tag!,item.Text,value,extra],item.ImageKey!,item);
                }
            }
            foreach(var child in db.Clients.Records.Where(x=>x.ParentId==current.Id).OrderBy(x=>x.Name)){
                AddRow(["ქვეკლიენტი",child.TaxId??"",child.Name,child.Locations.Find(a=>a.IsPrimary)?.City??""],
                    child.Archived?"book_open":"user",child);
            }
        }finally{
            summary.EndUpdate();
            firstContact.Visible=summary.Items.Count==0;
            summary.Visible=summary.Items.Count>0;
        }
    }
}
