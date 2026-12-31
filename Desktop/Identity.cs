using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly Panel identityEditor=new(){Height=166,Dock=DockStyle.Top,BackColor=Office.Wash,Padding=new Padding(1,1,1,4)};
    readonly Button editIdentity=Office.Button(L.Edit,"pencil",116);
    readonly IdentityStrip identity=new();
    Label recordTitle=null!;
    readonly RecordState recordState=new();
    readonly HashSet<Guid> pendingClients=[];
    ContextMenuStrip? categoryMenu;
    void ChooseTags(Control origin){
        if(current is not {} client||!FinishField(true))return;
        var menu=categoryMenu=new ContextMenuStrip{ShowCheckMargin=true,ShowImageMargin=true,Font=Office.Body,Renderer=Office.Renderer};
        foreach(var category in db.Categories.Records.OrderBy(x=>x.Label)){
            var tag=new ToolStripMenuItem(category.Label.Replace("&","&&"),TagArt.Paint(Art.ColorOf(category))){
                Checked=client.CategoryIds.Contains(category.Id),AccessibleName=category.Label
            };
            tag.Click+=(_,_)=>{
                if(current!=client)return;
                if(!client.CategoryIds.Remove(category.Id))client.CategoryIds.Add(category.Id);
                Touch();SelectEntity(client);Rebuild();
            };
            menu.Items.Add(tag);
        }
        if(menu.Items.Count>0)menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.NewCategory,Art.Icon("add"),(_,_)=>Run(()=>EditCategory(null)));
        menu.Closed+=(_,_)=>{
            categoryMenu=null;
            BeginInvoke(new Action(menu.Dispose));
        };
        menu.Show(origin,0,origin.Height);
    }


    void Caption()
    {
        if(recordTitle==null)return;
        recordTitle.Text=current switch{
            null=>"",
            { Name.Length:0 }=>L.NewClient,

            _=>current.Name
        };
        if(current==null)return;
        string key=EntityIcons.For(current);
        if(!Equals(entityIcon.Tag,key)){
            entityIcon.Tag=key;
            entityIcon.Image?.Dispose();
            entityIcon.Image=Art.Icon(key);
        }
        if(drafts.Contains(current.Id))recordState.Display(L.New,Luna.Blue);
        else if(current.Archived)recordState.Display(L.Archived,Luna.Slate);
        else if(pendingClients.Contains(current.Id))recordState.Display(L.Modified,Luna.Amber);
        else recordState.Display(L.Active,Luna.Green);
    }

    void EditIdentity(bool editing,bool focus=true)
    {
        if(!editing)StopLookup();
        identityEditor.Visible=editing;
        identity.Visible=!editing;
        editIdentity.Text=editing?L.Done:L.Edit;
        editIdentity.AccessibleName=editIdentity.Text+" (F2)";
        if(!Equals(editIdentity.Tag,editing)){
            editIdentity.Tag=editing;
            editIdentity.Image?.Dispose();
            editIdentity.Image=Art.Icon(editing?"accept":"pencil");
        }
        if(current!=null&&!editing)identity.Bind(current,db);
        ShowLogo(editing?null:current);
        if(focus){
            if(editing){vat.Focus();vat.SelectAll();}
            else{tabs.Focus();Rebuild();}
        }
    }
}

// Native button roles keep all the value and category commands keyboard accessible.
internal sealed class IdentityStrip : Panel
{
    internal readonly RaisedButton TaxId=Field(),Trader=Field(),Payer=Field();
    readonly FlowLayoutPanel tags=new(){
        Dock=DockStyle.Fill,WrapContents=false,AutoScroll=false,Margin=Padding.Empty
    };
    readonly RaisedButton more=new(){AccessibleName=L.AllCategories,Font=Office.Toolbar,Margin=new Padding(2,2,3,0)};
    internal int OverflowCount {get;private set;}
    internal event Action<Client>? ParentRequested;
    internal event Action<Control>? CategoriesRequested;
    static RaisedButton Field()=>new(){Quiet=true,UseMnemonic=false,Dock=DockStyle.Fill,Margin=new Padding(0),
        Font=Office.Bold,ForeColor=Office.Ink,BackColor=Office.Paper,TextAlign=ContentAlignment.MiddleLeft};

    internal IdentityStrip()
    {
        Dock=DockStyle.Top;Height=89;BackColor=Office.Paper;
        Padding=new Padding(9,2,6,1);
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=3};
        foreach(int percent in new[]{25,35,40})body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,percent));
        foreach(int h in new[]{20,26})body.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        string[] titles=[L.VATID,L.Brand,L.Taxpayer];
        RaisedButton[] values=[TaxId,Trader,Payer];
        for(int i=0;i<3;i++){
            var label=new Label{Text=titles[i],Font=Office.Toolbar,ForeColor=Office.Subtle,AutoEllipsis=true,
                TextAlign=ContentAlignment.BottomLeft,Dock=DockStyle.Fill,Margin=Padding.Empty};
            values[i].AccessibleDescription=titles[i]+L.EditSuffix;
            body.Controls.Add(label,i,0);body.Controls.Add(values[i],i,1);
        }
        body.Controls.Add(tags,0,2);body.SetColumnSpan(tags,3);
        Controls.Add(body);
        tags.SizeChanged+=(_,_)=>FitTags();
        more.Click+=(_,_)=>CategoriesRequested?.Invoke(more);
    }
    void FitTags(){
        if(tags.Controls.Count==0||!tags.Controls.Contains(more))return;
        var buttons=tags.Controls.OfType<RaisedButton>().Where(x=>x!=more).ToArray();
        int width=tags.ClientSize.Width-LogicalToDeviceUnits(5);
        var link=tags.Controls.OfType<LinkLabel>().FirstOrDefault();
        int linkWidth=link==null?0:Math.Min(link.PreferredWidth+link.Margin.Horizontal,width/2);
        width-=linkWidth;
        int room=width;
        if(buttons.Sum(x=>x.Width+x.Margin.Horizontal)>width)room-=more.Width+more.Margin.Horizontal;
        OverflowCount=0;
        foreach(var button in buttons){
            room-=button.Width+button.Margin.Horizontal;
            button.Visible=room>=0;
            if(room<0)OverflowCount++;
        }
        more.Visible=OverflowCount>0;
        more.Text="+"+OverflowCount;
        more.AccessibleName=L.MoreCategories+OverflowCount;
        if(link!=null){
            link.AutoEllipsis=true;
            link.Width=Math.Max(1,linkWidth-link.Margin.Horizontal);
        }
    }
    internal void Bind(Client c,DirectoryStore db)
    {
        TaxId.Text=c.TaxId??"—";Trader.Text=c.TradeName??"—";
        Payer.Text=c.IsTaxPayer switch{true=>L.Yes,false=>L.No,_=>L.Unknown};
        Payer.ShowDot=true;
        Payer.Dock=DockStyle.None;
        Payer.Anchor=AnchorStyles.Left;
        Payer.Size=new Size(TextRenderer.MeasureText(Payer.Text,Payer.Font).Width+LogicalToDeviceUnits(31),LogicalToDeviceUnits(24));
        Payer.Tint=c.IsTaxPayer switch{true=>Luna.Green,false=>Luna.Red,_=>Luna.Slate};
        Payer.Invalidate();
        foreach(var button in new[]{TaxId,Trader,Payer})button.AccessibleName=button.AccessibleDescription+"  "+button.Text;
        tags.Controls.Remove(more);
        tags.SuspendLayout();
        try{
            while(tags.Controls.Count>0){
                if(tags.Controls[0] is Button old)old.Image?.Dispose();
                tags.Controls[0].Dispose();
            }
            void TagButton(string text,Color? color,Image image){
                int width=Math.Min(LogicalToDeviceUnits(218),TextRenderer.MeasureText(text,Office.Toolbar).Width+LogicalToDeviceUnits(37));
                var tag=new RaisedButton{Text=text,Tint=color,Image=image,Width=width,Height=LogicalToDeviceUnits(24),
                    Font=Office.Toolbar,AccessibleName=L.CategoriesPrefix+text,Margin=new Padding(2,2,3,0),
                    TextImageRelation=TextImageRelation.ImageBeforeText};
                tag.Click+=(_,_)=>CategoriesRequested?.Invoke(tag);
                tags.Controls.Add(tag);
            }
            foreach(var category in db.Categories.Records.Where(x=>c.CategoryIds.Contains(x.Id)).OrderBy(x=>x.Label)){
                var color=Art.ColorOf(category);
                TagButton(category.Label,color,TagArt.Paint(color));
            }
            if(tags.Controls.Count==0)TagButton(L.ChooseCategory,null,Art.Icon("tag_red"));
            more.Size=new Size(LogicalToDeviceUnits(56),LogicalToDeviceUnits(24));
            tags.Controls.Add(more);
            if(c.ParentId is Guid id && db.Clients.Records.Find(x=>x.Id==id) is Client parent){
                var link=new LinkLabel{Text=L.ParentPrefix+parent.Name,UseMnemonic=false,Height=LogicalToDeviceUnits(21),
                    LinkColor=Office.Contrast?SystemColors.HotTrack:Color.FromArgb(24,82,145),
                    LinkBehavior=LinkBehavior.AlwaysUnderline,Margin=new Padding(6,5,5,0),AccessibleName=L.ParentAccessible+parent.Name};
                link.LinkClicked+=(_,_)=>ParentRequested?.Invoke(parent);
                tags.Controls.Add(link);
            }
        }finally{tags.ResumeLayout();}
        FitTags();
    }
}
