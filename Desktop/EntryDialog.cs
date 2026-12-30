internal sealed class EntryDialog : Form
{
    readonly TableLayoutPanel table=new(){Dock=DockStyle.Fill,ColumnCount=4,AutoScroll=true,Padding=new Padding(11,10,11,10)};
    readonly Button ok=Office.Button(L.Apply,"accept",134);
    readonly Label error=new(){
        Dock=DockStyle.Bottom,Height=29,Padding=new Padding(15,0,0,0),
        ForeColor=Office.Contrast?SystemColors.WindowText:Color.DarkRed,Visible=false,
        TextAlign=ContentAlignment.MiddleLeft,AccessibleName=L.Error
    };
    readonly PictureBox badge=new(){Dock=DockStyle.Left,Width=44,SizeMode=PictureBoxSizeMode.CenterImage,BackColor=Color.Transparent};
    internal void PreviewTag(Color c){
        badge.Image?.Dispose();badge.Image=TagArt.Paint(c,32);
    }
    protected override void Dispose(bool disposing){
        if(disposing)badge.Image?.Dispose();
        base.Dispose(disposing);
    }
    readonly int width;
    int height=56+52+20;
    internal EntryDialog(string title,string icon,string subtitle,bool wide=false)
    {
        Font=Office.Body;BackColor=Office.Paper;ForeColor=Office.Ink;
        Icon=Office.AppIcon;Text="GLGOffice  —  "+title;StartPosition=FormStartPosition.CenterParent;
        width=wide?648:500;
        FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=MaximizeBox=ShowInTaskbar=false;
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,wide?111:118));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,112));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        var banner=new PaneHeader(secondary:true){Height=56,Padding=new Padding(13,3,10,3)};
        badge.Image=Art.Large(icon);
        var heading=new Label{Text=title,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,
            Font=Office.Heading,Dock=DockStyle.Top,Height=28,BackColor=Color.Transparent,UseMnemonic=false};
        var subhead=new Label{Text=subtitle,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,
            Font=Office.Toolbar,Dock=DockStyle.Fill,BackColor=Color.Transparent,UseMnemonic=false,ForeColor=Office.Subtle};
        banner.Controls.AddRange([subhead,heading,badge]);
        var buttons=new FlowLayoutPanel{FlowDirection=FlowDirection.RightToLeft,Height=52,Dock=DockStyle.Bottom,
            BackColor=Office.PanelColor,Padding=new Padding(0,8,11,0)};
        var cancel=Office.Button(L.Cancel,"cancel",115);
        cancel.DialogResult=DialogResult.Cancel;
        buttons.Controls.AddRange([cancel,ok]);
        AcceptButton=ok;CancelButton=cancel;
        Controls.AddRange([table,error,buttons,banner]);
    }

    int NewRow(int pixels=35)
    {
        int row=table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute,pixels));
        height+=pixels;
        ClientSize=new Size(width,Math.Min(630,height));
        return row;
    }

    void Cell(int row,int col,int span,string name,Control field)
    {
        var label=new Label{Text=name,AutoSize=true,Anchor=AnchorStyles.Right,ForeColor=Office.Subtle,Margin=new Padding(2,0,8,0)};
        table.Controls.Add(label,col,row);
        field.AccessibleName=name;
        field.Anchor=AnchorStyles.Left|AnchorStyles.Right;field.Dock=DockStyle.None;
        table.Controls.Add(field,col+1,row);
        table.SetColumnSpan(field,span);
    }

    internal void Section(string text,Button? action=null)
    {
        int row=NewRow(39);
        var band=new Panel{Dock=DockStyle.Fill,BackColor=Office.Wash,Padding=new Padding(7,2,2,2)};
        band.Controls.Add(new Label{Text=text,Dock=DockStyle.Fill,Font=Office.Bold,TextAlign=ContentAlignment.MiddleLeft});
        if(action!=null){action.Dock=DockStyle.Right;band.Controls.Add(action);}
        table.Controls.Add(band,0,row);table.SetColumnSpan(band,4);
    }

    internal void Primary(CheckBox field)
    {
        int row=NewRow(29);
        if(field.Enabled){
            field.AccessibleName=L.Primary;
            field.AutoSize=true;
            field.Anchor=AnchorStyles.Left;
            table.Controls.Add(field,1,row);table.SetColumnSpan(field,3);
        }else{
            var status=new Label{Text=L.PrimaryCaption,Image=Art.Icon("star"),ImageAlign=ContentAlignment.MiddleLeft,
                TextAlign=ContentAlignment.MiddleLeft,ForeColor=Office.Ink,Font=Office.Toolbar,Dock=DockStyle.Fill};
            table.Controls.Add(status,1,row);table.SetColumnSpan(status,3);
        }
    }
    public void Row(string name, Control field)=>Cell(NewRow(),0,3,name,field);
    public (TextBox,TextBox) Pair(string left,string? first,string right,string? second)
    {
        int row=NewRow();
        var a=new TextBox{Text=first??""};
        var b=new TextBox{Text=second??""};
        Cell(row,0,1,left,a);Cell(row,2,1,right,b);
        return (a,b);
    }
    public TextBox Field(string name,string? text)
    {
        var field=new TextBox{Text=text??""};Row(name,field);return field;
    }
    public bool Accept(Form owner,Action validate)
    {
        ok.Click+=(_,_)=>{
            try{validate();DialogResult=DialogResult.OK;}
            catch(Exception e) when (e is InvalidDataException or ArgumentException){
                if(!error.Visible)ClientSize=new Size(ClientSize.Width,ClientSize.Height+error.Height);
                error.Text=e.Message;error.Visible=true;
                System.Media.SystemSounds.Exclamation.Play();
            }
        };
        return ShowDialog(owner)==DialogResult.OK;
    }
}

internal sealed class DecisionDialog:Form
{
    internal DecisionDialog(string heading,string prompt,string detail,string action,string icon,bool offerDiscard=false)
    {
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        Text=heading;Icon=Office.AppIcon;Font=Office.Body;
        BackColor=Office.Paper;ForeColor=Office.Ink;
        StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MinimizeBox=MaximizeBox=ShowInTaskbar=false;
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=52,FlowDirection=FlowDirection.RightToLeft,
            BackColor=Office.PanelColor,Padding=new Padding(0,8,10,0)};
        var row=new Panel{Dock=DockStyle.Top,Height=42,Padding=new Padding(16,8,4,0)};
        var badge=new PictureBox{Image=Art.Large(icon),Width=34,Dock=DockStyle.Left,SizeMode=PictureBoxSizeMode.CenterImage};
        var message=new Label{Text=prompt,Font=Office.Bold,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,
            Dock=DockStyle.Fill,Padding=new Padding(12,0,0,0)};
        row.Controls.AddRange([message,badge]);
        int needed=TextRenderer.MeasureText(detail,Font,new Size(424,800),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+9;
        int boxHeight=Math.Clamp(needed,30,146);
        var value=new TextBox{Text=detail,Multiline=true,ReadOnly=true,TabStop=false,ScrollBars=needed>boxHeight?ScrollBars.Vertical:ScrollBars.None,
            BorderStyle=BorderStyle.None,BackColor=Office.Paper,ForeColor=Office.Subtle,AccessibleName=heading,Location=new Point(65,42),Size=new Size(424,boxHeight)};
        ClientSize=new(510,42+boxHeight+14+buttons.Height);
        Button Choice(string text,DialogResult answer){
            string symbol=answer switch{
                DialogResult.Cancel=>"cancel",DialogResult.No=>"delete",_ when icon=="magnifier"=>"accept",_=>icon
            };
            var button=new RaisedButton{Text=text,AccessibleName=text,DialogResult=answer,Height=30,Width=152,
                Image=Art.Icon(symbol),TextImageRelation=TextImageRelation.ImageBeforeText,
                UseVisualStyleBackColor=true,ForeColor=SystemColors.ControlText};
            buttons.Controls.Add(button);return button;
        }
        var cancel=Choice(L.Cancel,DialogResult.Cancel);
        CancelButton=cancel;
        if(offerDiscard)Choice(L.DonTSave,DialogResult.No);
        var confirm=Choice(action,DialogResult.Yes);
        AcceptButton=offerDiscard?confirm:cancel;
        Controls.AddRange([row,value,buttons]);
        Disposed+=(_,_)=>badge.Image?.Dispose();
        Shown+=(_,_)=>{value.Select(0,0);cancel.Focus();};
    }
}
