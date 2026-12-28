using GLGOffice.Clients;

// Native text and buttons keep the reading pane usable by keyboard and screen readers.
internal sealed class DirectoryPreview : Panel
{
    readonly Label name;
    readonly RecordState state=new();
    readonly Label context=new(){Dock=DockStyle.Right,Width=236,AutoEllipsis=true,UseMnemonic=false,BackColor=Color.Transparent,
        ForeColor=Office.Contrast?SystemColors.ActiveCaptionText:Color.White,Font=Office.Toolbar,TextAlign=ContentAlignment.MiddleRight};
    readonly ToolStrip categories=new(){Dock=DockStyle.Bottom,GripStyle=ToolStripGripStyle.Hidden,Renderer=Office.Renderer,
        Font=Office.Toolbar,AccessibleName="კატეგორიები",Padding=new Padding(5,2,4,2)};
    readonly ToolTip tips=new();
    readonly Button[] values=new Button[4];
    readonly Label[] labels=new Label[4];
    internal event Action<string>? CopyRequested;
    internal event Action<Guid>? TagRequested;

    internal DirectoryPreview()
    {
        Dock=DockStyle.Bottom;Height=164;BackColor=Office.Paper;
        AccessibleName="არჩეული კლიენტი";
        var (header,title)=Band.Caption("","building");
        name=title;
        header.Controls.AddRange([context,new Panel{Dock=DockStyle.Right,Width=8,BackColor=Color.Transparent},state]);
        title.BringToFront();
        var info=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=4,ColumnCount=3,Padding=new Padding(7,2,7,2)};
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,128));
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,59));
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,41));
        string[] titles=["ს/კ","ტელეფონი","ელფოსტა","მისამართი"];
        string[] icons=["key","telephone","email","house"];
        for(int i=0;i<4;i++){
            info.RowStyles.Add(new RowStyle(SizeType.Percent,25));
            var label=new Label{Dock=DockStyle.Fill,Padding=new Padding(25,0,0,0),
                TextAlign=ContentAlignment.MiddleLeft,ForeColor=Office.Subtle,Font=Office.Toolbar,Text=titles[i]};
            label.Controls.Add(new PictureBox{Image=Art.Icon(icons[i]),Location=new Point(1,3),Size=new Size(16,16),SizeMode=PictureBoxSizeMode.Zoom});
            var button=values[i]=new RaisedButton{Dock=DockStyle.Fill,Margin=Padding.Empty,Quiet=true,Image=Art.Icon("page_copy"),
                TextImageRelation=TextImageRelation.ImageBeforeText,TextAlign=ContentAlignment.MiddleLeft,
                BackColor=Office.Paper,Font=Office.Bold,AccessibleDescription=titles[i]+" • კოპირება"};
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
        if(draft)state.Display("ახალი",Luna.Blue);
        else if(client.Archived)state.Display("არქივი",Luna.Slate);
        else if(changed)state.Display("შეცვლილი",Luna.Amber);
        else state.Display("აქტიური",Luna.Green);

        void Set(int index,FindField field,string? raw,string? text,string detail){
            var button=(RaisedButton)values[index];
            bool matched=row.MatchedField==field;
            button.Tint=matched?Color.FromArgb(255,206,95):null;
            button.Invalidate();
            button.AccessibleName=(matched?"ნაპოვნია • ":"")+(text??"—");
            button.Enabled=!string.IsNullOrWhiteSpace(raw);button.Tag=raw;
            button.Text=button.Enabled?text:"—";
            labels[index].Text=detail;
            tips.SetToolTip(button,button.Enabled?"კოპირება  •  "+raw:"");
        }
        static string Details(Contact? c)=>c==null?"":string.Join("  ·  ",
            new[]{c.Label,c.Person,c.IsPrimary?"მთავარი":null}.Where(x=>!string.IsNullOrWhiteSpace(x)));
        Set(0,FindField.TaxId,client.TaxId,client.TaxId,client.IsTaxPayer switch{true=>"გადასახადის გადამხდელი",false=>"არ არის გადამხდელი",_=>""});
        Set(1,FindField.Phone,row.Phone?.Value,row.Number,Details(row.Phone));
        Set(2,FindField.Email,row.Email?.Value,row.Email?.Value,Details(row.Email));
        string? address=row.Address?.Value??client.Address??client.City;
        Set(3,FindField.Address,address,address,Details(row.Address));

        categories.SuspendLayout();
        ClearTags();
        categories.Items.Add(new ToolStripLabel(row.Categories.Length>0?"კატეგორიები":"კატეგორიის გარეშე"){ForeColor=Office.Ink});
        foreach(var tag in row.Categories){
            var item=new ToolStripButton(tag.Label.Replace("&","&&"),TagArt.Paint(Art.ColorOf(tag))){
                AccessibleName=tag.Label,ToolTipText="ფილტრი  •  "+tag.Label,Padding=new Padding(5,1,5,1),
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
