using GLGOffice.Clients;

// Native text and buttons keep the reading pane usable by keyboard and screen readers.
internal sealed class DirectoryPreview : Panel
{
    readonly Label name;
    readonly RecordState state=new();
    readonly Label context=new(){Dock=DockStyle.Right,Width=236,AutoEllipsis=true,UseMnemonic=false,BackColor=Color.Transparent,
        ForeColor=Office.Ink,Font=Office.Toolbar,TextAlign=ContentAlignment.MiddleRight};
    readonly ToolStrip categories=new(){Dock=DockStyle.Bottom,GripStyle=ToolStripGripStyle.Hidden,Renderer=Office.Renderer,
        Font=Office.Toolbar,AccessibleName=L.Categories,Padding=new Padding(5,2,4,2)};
    readonly ToolTip tips=new();
    readonly Button[] values=new Button[4];
    readonly Label[] labels=new Label[4];
    internal event Action<string>? CopyRequested;
    internal event Action<Guid>? TagRequested;

    internal DirectoryPreview()
    {
        Dock=DockStyle.Bottom;Height=164;BackColor=Office.Paper;
        AccessibleName=L.SelectedClient;
        var (header,title)=Office.Caption("","building",secondary:true);
        name=title;
        header.Controls.AddRange([context,new Panel{Dock=DockStyle.Right,Width=8,BackColor=Color.Transparent},state]);
        title.BringToFront();
        var info=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=4,ColumnCount=3,Padding=new Padding(7,2,7,2)};
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,128));
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,59));
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,41));
        string[] titles=[L.VATID,L.Phone,L.Email,L.Address];
        string[] icons=["key","telephone","email","house"];
        for(int i=0;i<4;i++){
            info.RowStyles.Add(new RowStyle(SizeType.Percent,25));
            var label=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
            label.Controls.AddRange([new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,
                ForeColor=Office.Subtle,Font=Office.Toolbar,Text=titles[i]},
                new PictureBox{Image=Art.Icon(icons[i]),Dock=DockStyle.Left,Width=26,SizeMode=PictureBoxSizeMode.CenterImage}]);
            var button=values[i]=new RaisedButton{Dock=DockStyle.Fill,Margin=Padding.Empty,Quiet=true,Image=Art.Icon("page_copy"),
                TextImageRelation=TextImageRelation.ImageBeforeText,TextAlign=ContentAlignment.MiddleLeft,
                BackColor=Office.Paper,Font=Office.Bold,AccessibleDescription=titles[i]+L.CopySuffix};
            button.Click+=(_,_)=>{if(button.Tag is string value)CopyRequested?.Invoke(value);};
            var extra=labels[i]=new Label{AutoEllipsis=true,UseMnemonic=false,ForeColor=Office.Subtle,Font=Office.Toolbar,
                TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Fill};
            info.Controls.Add(label,0,i);info.Controls.Add(button,1,i);info.Controls.Add(extra,2,i);
        }
        Controls.AddRange([info,categories,header]);
    }

    internal void ShowRow(DirectoryRow? row,bool draft,bool changed)
    {
        Visible=row!=null;
        if(row==null)return;
        var client=row.Client;
        name.Text=row.Cells[0];
        context.Text=row.Match!=""?row.Match:row.Parent!=""?row.Parent:client.TradeName??"";
        if(draft)state.Display(L.New,Luna.Blue);
        else if(client.Archived)state.Display(L.Archived,Luna.Slate);
        else if(changed)state.Display(L.Modified,Luna.Amber);
        else state.Display(L.Active,Luna.Green);

        void Set(int index,FindField field,string? raw,string? text,string detail){
            var button=(RaisedButton)values[index];
            bool matched=row.MatchedField==field;
            button.Tint=matched?Color.FromArgb(255,206,95):null;
            button.Invalidate();
            button.AccessibleName=(matched?L.MatchPrefix:"")+(text??"—");
            button.Enabled=!string.IsNullOrWhiteSpace(raw);button.Tag=raw;
            button.Text=button.Enabled?text:"—";
            labels[index].Text=detail;
            tips.SetToolTip(button,button.Enabled?L.CopyPrefix+raw:"");
        }
        static string Details(Contact? c)=>c==null?"":string.Join("  ·  ",
            new[]{c.Label,c.Person,c.IsPrimary?L.Primary:null}.Where(x=>!string.IsNullOrWhiteSpace(x)));
        Set(0,FindField.TaxId,client.TaxId,client.TaxId,client.IsTaxPayer switch{true=>L.Taxpayer,false=>L.NotATaxpayer,_=>""});
        Set(1,FindField.Phone,row.Phone?.Value,row.Number,Details(row.Phone));
        Set(2,FindField.Email,row.Email?.Value,row.Email?.Value,Details(row.Email));
        string? address=row.Address?.Value??client.Address??client.City;
        Set(3,FindField.Address,address,address,Details(row.Address));

        categories.SuspendLayout();
        ClearTags();
        categories.Items.Add(new ToolStripLabel(row.Categories.Length>0?L.Categories:L.Uncategorized){ForeColor=Office.Ink});
        foreach(var tag in row.Categories){
            var item=new ToolStripButton(tag.Label.Replace("&","&&"),TagArt.Paint(Art.ColorOf(tag))){
                AccessibleName=tag.Label,ToolTipText=L.FilterPrefix+tag.Label,Padding=new Padding(5,1,5,1),
                ForeColor=Office.Ink,Margin=new Padding(3,1,1,1)};
            item.Click+=(_,_)=>TagRequested?.Invoke(tag.Id);
            categories.Items.Add(item);
        }
        categories.ResumeLayout();
    }

    void ClearTags(){
        while(categories.Items.Count>0){
            var item=categories.Items[0];categories.Items.RemoveAt(0);
            item.Image?.Dispose();item.Dispose();
        }
    }
    protected override void Dispose(bool disposing){
        if(disposing){tips.Dispose();ClearTags();}
        base.Dispose(disposing);
    }
}
