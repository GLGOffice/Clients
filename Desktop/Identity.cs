using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly Panel identityEditor=new(){Height=166,Dock=DockStyle.Top,BackColor=Office.Wash,Padding=new Padding(1,1,1,4)};
    readonly Button editIdentity=Office.Button("შეცვლა","pencil",116);
    readonly IdentityStrip identity=new();
    Label recordTitle=null!;

    void Caption()
    {
        if(recordTitle==null)return;
        recordTitle.Text=current switch{
            null=>"",
            { Name.Length:0 }=>"ახალი კლიენტი",
            { Archived:true }=>current.Name+"  ·  არქივი",
            _=>current.Name
        };
    }

    void EditIdentity(bool editing,bool focus=true)
    {
        identityEditor.Visible=editing;
        identity.Visible=!editing;
        editIdentity.Text=editing?"დასრულება":"შეცვლა";
        editIdentity.AccessibleName=editIdentity.Text+" (F2)";
        if(!Equals(editIdentity.Tag,editing)){
            editIdentity.Tag=editing;
            editIdentity.Image?.Dispose();
            editIdentity.Image=Art.Icon(editing?"accept":"pencil");
        }
        if(current!=null&&!editing)identity.Bind(current,db);
        if(focus){
            if(editing){legal.Focus();legal.SelectAll();}
            else{tabs.Focus();Rebuild();}
        }
    }
}

// Static identity details use native labels so keyboard and accessibility tools
// can still read the fields while the record is in browse mode.
internal sealed class IdentityStrip : Panel
{
    readonly Label taxId=Field(), trader=Field(), payer=Field();
    readonly FlowLayoutPanel tags=new(){
        Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true,Margin=Padding.Empty
    };
    readonly ToolTip tips=new();
    internal event Action<Client>? ParentRequested;
    static Label Field()=>new(){AutoEllipsis=true,UseMnemonic=false,Dock=DockStyle.Fill,
        Font=Office.Bold,ForeColor=Office.Ink,TextAlign=ContentAlignment.MiddleLeft};

    internal IdentityStrip()
    {
        Dock=DockStyle.Top;Height=91;BackColor=Office.Paper;
        Padding=new Padding(11,5,9,3);
        var badge=new PictureBox{Image=Art.Large("building"),Width=47,Dock=DockStyle.Left,SizeMode=PictureBoxSizeMode.CenterImage};
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=3};
        foreach(int percent in new[]{25,35,40})body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,percent));
        foreach(int h in new[]{21,24})body.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        string[] titles=["ს/კ","ბრენდი","გადასახადის გადამხდელი"];
        Label[] values=[taxId,trader,payer];
        for(int i=0;i<3;i++){
            var label=new Label{Text=titles[i],Font=Office.Toolbar,ForeColor=Office.Subtle,AutoEllipsis=true,
                TextAlign=ContentAlignment.BottomLeft,Dock=DockStyle.Fill};
            values[i].AccessibleName=titles[i];
            body.Controls.Add(label,i,0);body.Controls.Add(values[i],i,1);
        }
        body.Controls.Add(tags,0,2);body.SetColumnSpan(tags,3);
        Controls.AddRange([body,badge]);
    }

    internal void Bind(Client c,DirectoryStore db)
    {
        taxId.Text=c.TaxId??"—";trader.Text=c.TradeName??"—";
        payer.Text=c.IsTaxPayer switch{true=>"დიახ",false=>"არა",_=>"უცნობია"};
        tips.SetToolTip(trader,trader.Text);
        tags.AutoScrollPosition=Point.Empty;
        tags.SuspendLayout();
        try{
            while(tags.Controls.Count>0)tags.Controls[0].Dispose();
            foreach(var category in db.Categories.Records.Where(x=>c.CategoryIds.Contains(x.Id)).OrderBy(x=>x.Label)){
                var color=Art.ColorOf(category);
                tags.Controls.Add(new Panel{BackColor=color,Size=new Size(11,11),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(4,6,1,0)});
                tags.Controls.Add(new Label{Text=category.Label,AutoSize=true,UseMnemonic=false,ForeColor=Office.Ink,Margin=new Padding(1,1,11,0)});
            }
            if(c.ParentId is Guid id && db.Clients.Records.Find(x=>x.Id==id) is Client parent)
            {
                var link=new LinkLabel{Text="მშობელი  ·  "+parent.Name,UseMnemonic=false,AutoSize=true,
                    LinkColor=Office.Contrast?SystemColors.HotTrack:Color.FromArgb(24,82,145),
                    LinkBehavior=LinkBehavior.HoverUnderline,Margin=new Padding(4,1,5,0),AccessibleName="მშობელი  "+parent.Name};
                link.LinkClicked+=(_,_)=>ParentRequested?.Invoke(parent);
                tags.Controls.Add(link);
            }
            if(tags.Controls.Count==0)tags.Controls.Add(new Label{Text="კატეგორია არ არის მითითებული",AutoSize=true,ForeColor=Office.Subtle,Margin=new Padding(3,1,0,0)});
        }finally{tags.ResumeLayout();}
    }
    protected override void Dispose(bool disposing){if(disposing)tips.Dispose();base.Dispose(disposing);}
}
