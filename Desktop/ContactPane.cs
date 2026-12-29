using GLGOffice.Clients;

// Shortcuts stay beside the tree while users work on a different contact tab.
// The pane can be folded, and yields space automatically on short displays.
internal sealed class ContactPane : Panel
{
    readonly ToolStripLabel heading=new(L.Contacts,Art.Icon("book_open"));
    readonly ToolStripButton fold=new(){DisplayStyle=ToolStripItemDisplayStyle.Image};
    readonly ToolStrip title=new(){Dock=DockStyle.Top,GripStyle=ToolStripGripStyle.Hidden,Padding=new Padding(5,1,3,1),
        Renderer=Office.Renderer,Font=Office.Toolbar};
    readonly TableLayoutPanel body=new(){Dock=DockStyle.Fill,ColumnCount=2,RowCount=4,Padding=new Padding(5,2,5,3)};
    readonly RaisedButton[] lines=new RaisedButton[3],copies=new RaisedButton[3];
    readonly FlowLayoutPanel badges=new(){Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
    readonly ToolTip tips=new();
    readonly string[] raw=["","",""];
    readonly string[] captions=[L.Phone,L.Email,L.Address];
    bool collapsed;
    internal void CopyLayout(ContactPane old)=>collapsed=old.collapsed;
    internal event Action<int>? OpenContact;
    internal event Action<string>? CopyText;
    internal event Action<int>? Follow;
    internal ContactPane(){
        Visible=false;Dock=DockStyle.Bottom;BackColor=Office.Wash;
        fold.Alignment=ToolStripItemAlignment.Right;
        fold.Click+=(_,_)=>{collapsed=!collapsed;ArrangePane();};
        title.Items.AddRange(new ToolStripItem[]{heading,fold});
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,30));
        string[] icons=["telephone","email","house"];
        for(int i=0;i<3;i++){
            int index=i;
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
            var line=lines[i]=new RaisedButton{Dock=DockStyle.Fill,Quiet=true,Font=Office.Toolbar,
                Margin=Padding.Empty,Image=Art.Icon(icons[i]),BackColor=Office.Wash,
                TextImageRelation=TextImageRelation.ImageBeforeText,TextAlign=ContentAlignment.MiddleLeft};
            var copy=copies[i]=new RaisedButton{Dock=DockStyle.Fill,Quiet=true,Margin=Padding.Empty,
                Image=Art.Icon("page_copy"),BackColor=Office.Wash,AccessibleName=captions[i]+L.CopySuffix};
            line.Click+=(_,_)=>OpenContact?.Invoke(index);
            copy.Click+=(_,_)=>CopyText?.Invoke(raw[index]);
            tips.SetToolTip(copy,copy.AccessibleName);
            body.Controls.Add(line,0,i);body.Controls.Add(copy,1,i);
        }
        body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        body.Controls.Add(badges,0,3);body.SetColumnSpan(badges,2);
        Controls.AddRange([body,title]);
    }
    internal void ArrangePane(){
        if(Parent==null)return;
        bool shortWindow=Parent.ClientSize.Height<LogicalToDeviceUnits(500);
        bool open=!shortWindow&&!collapsed;
        body.Visible=open;
        fold.Enabled=!shortWindow;
        fold.Text=fold.AccessibleName=open?L.CollapseContacts:L.ExpandContacts;
        fold.ToolTipText=shortWindow?L.IncreaseTheWindowHeight:fold.Text;
        if(!Equals(fold.Tag,open)){
            fold.Tag=open;fold.Image?.Dispose();fold.Image=Art.Icon(open?"arrow_down":"arrow_up");
        }
        Height=title.Height+(open?LogicalToDeviceUnits(78+(badges.Controls.Count>0?30:0)):0);
    }
    internal Contact?[] Displayed {get;}=new Contact?[3];
    internal void Bind(Client? client,int branches,DirectoryRow? result)
    {
        Visible=client!=null&&(client.Phones.Count+client.Emails.Count+client.Locations.Count>0);
        Array.Clear(Displayed);
        if(client==null||!Visible)return;
        Displayed[0]=result?.Phone??client.Phones.Find(x=>x.IsPrimary);
        Displayed[1]=result?.Email??client.Emails.Find(x=>x.IsPrimary);
        Displayed[2]=result?.Address??client.Locations.Find(x=>x.IsPrimary);
        for(int i=0;i<3;i++){
            string value=Displayed[i]?.Value??"";
            raw[i]=value;
            var line=lines[i];
            line.Text=value==""?captions[i]+L.AddSuffix:i==0?DirectoryForm.PhoneText(value):value;
            line.AccessibleName=captions[i]+" • "+line.Text;
            tips.SetToolTip(line,line.AccessibleName);
            copies[i].Visible=value!="";
        }
        badges.SuspendLayout();
        try{
            while(badges.Controls.Count>0)badges.Controls[0].Dispose();
            void Badge(string text,Color color,int kind){
                var button=new RaisedButton{Text=text,ShowDot=true,Tint=color,Font=Office.Toolbar,
                    Height=LogicalToDeviceUnits(24),Width=TextRenderer.MeasureText(text,Office.Toolbar).Width+LogicalToDeviceUnits(26),
                    Margin=new Padding(1,3,4,0),AccessibleName=text};
                button.Click+=(_,_)=>Follow?.Invoke(kind);
                badges.Controls.Add(button);
            }
            if(branches>0)Badge(branches+(L.English&&branches==1?" subclient":L.BranchSuffix),Luna.Green,0);
            else if(client.ParentId!=null)Badge(L.Parent,Luna.Blue,1);
            if(client.Links.Count>0)Badge(client.Links.Count+(L.English&&client.Links.Count==1?" link":L.LinkSuffix),Luna.Blue,2);

        }finally{badges.ResumeLayout();}
        ArrangePane();
    }

    protected override void Dispose(bool disposing){
        if(disposing)tips.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed partial class DirectoryForm
{
    readonly ContactPane contactPane=new();
    void RefreshContactPane(){
        var selected=tree.Filtering?current:null;
        var result=(tree.SelectedNode as ClientNode)?.Result;
        contactPane.Bind(selected,selected==null?0:db.Clients.Records.Count(x=>x.ParentId==selected.Id),
            result?.Client==selected?result:null);
    }
    void SetupPane(Control parentBox){
        parentBox.SizeChanged+=(_,_)=>contactPane.ArrangePane();
        contactPane.CopyText+=text=>Run(()=>{
            Clipboard.SetText(text);status.Text=L.CopiedPrefix+text;
        });
        contactPane.OpenContact+=index=>Run(()=>{
            if(current==null)return;
            tabs.SelectedTab=recordTabs[index];
            var list=lists[index];
            var selected=list.Items.Cast<ListViewItem>().FirstOrDefault(row=>row.Tag==contactPane.Displayed[index]);
            if(selected==null)Change(index,-1);
            else {selected.Selected=selected.Focused=true;selected.EnsureVisible();list.Focus();}
        });
        contactPane.Follow+=kind=>Run(()=>{
            if(current==null)return;
            switch(kind){
                case 0:
                    Reveal(current);
                    tree.SelectedNode?.Expand();
                    if(tree.SelectedNode?.FirstNode is {} first)first.EnsureVisible();
                    break;
                case 1:Reveal(db.Clients.Records.Find(x=>x.Id==current.ParentId));break;
                case 2:tabs.SelectedTab=recordTabs[4];lists[4].Focus();break;

            }
        });
    }
}
