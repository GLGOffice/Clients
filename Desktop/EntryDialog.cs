internal sealed class EntryDialog:Form
{
    readonly TableLayoutPanel table=new(){Dock=DockStyle.Fill,ColumnCount=4,AutoScroll=true,Padding=new Padding(8)};
    readonly Button ok=new(){Text="გამოყენება",Width=132,Height=31,Image=Art.Icon("disk"),TextImageRelation=TextImageRelation.ImageBeforeText};
    readonly Label error=new(){Dock=DockStyle.Bottom,Height=26,Padding=new Padding(10,0,0,0),ForeColor=SystemColors.HotTrack,TextAlign=ContentAlignment.MiddleLeft,AccessibleName="შეცდომა"};
    public EntryDialog(string title, bool wide=false)
    {
        Text=title;StartPosition=FormStartPosition.CenterParent;ClientSize=new(wide?640:505,230);
        FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=MaximizeBox=ShowInTaskbar=false;
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,120));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,105));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        var buttons=new FlowLayoutPanel{FlowDirection=FlowDirection.RightToLeft,Height=44,Dock=DockStyle.Bottom,Padding=new Padding(0,0,8,0)};
        var cancel=new Button{Text="გაუქმება",DialogResult=DialogResult.Cancel,Width=108,Height=31};
        buttons.Controls.AddRange([cancel,ok]);AcceptButton=ok;CancelButton=cancel;Controls.AddRange([table,error,buttons]);
    }

    int NewRow()
    {
        int row=table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
        ClientSize=new Size(ClientSize.Width,Math.Min(616,90+table.RowCount*34));
        return row;
    }

    void Cell(int row,int col,int span,string name,Control field)
    {
        table.Controls.Add(new Label{Text=name,AutoSize=true,Anchor=AnchorStyles.Left},col,row);
        field.AccessibleName=name;
        field.Dock=DockStyle.Fill;
        table.Controls.Add(field,col+1,row);
        table.SetColumnSpan(field,span);
    }
    public void Row(string name, Control field)=>Cell(NewRow(),0,3,name,field);
    public (TextBox,TextBox) Pair(string left,string? first,string right,string? second)
    {
        int row=NewRow();
        var a=new TextBox{Text=first??""};
        var b=new TextBox{Text=second??""};
        Cell(row,0,1,left,a);
        Cell(row,2,1,right,b);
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
                error.Text=e.Message;
                System.Media.SystemSounds.Exclamation.Play();
            }
        };
        return ShowDialog(owner)==DialogResult.OK;
    }
}

internal sealed class DecisionDialog:Form
{
    readonly FlowLayoutPanel buttons=new(){Dock=DockStyle.Bottom,Height=44,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,0,8,0)};
    internal DecisionDialog(string heading,string prompt,string detail,string action,string icon,bool offerDiscard=false)
    {
        Text=heading;
        StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MinimizeBox=MaximizeBox=ShowInTaskbar=false;
        ClientSize=new(516,174);
        var message=new Label{Text=prompt,Image=Art.Icon(icon),ImageAlign=ContentAlignment.MiddleLeft,TextAlign=ContentAlignment.MiddleLeft,
            Dock=DockStyle.Top,Height=42,Padding=new Padding(10,0,5,0)};
        message.Text="       "+prompt;
        var value=new TextBox{Text=detail,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,AccessibleName=heading,Dock=DockStyle.Fill};
        var box=new Panel{Padding=new Padding(10,0,10,9),Dock=DockStyle.Fill};
        box.Controls.Add(value);
        Button Choice(string text,DialogResult answer){
            var button=new Button{Text=text,DialogResult=answer,Height=32,Width=138};
            buttons.Controls.Add(button);
            return button;
        }
        var cancel=Choice("გაუქმება",DialogResult.Cancel);
        CancelButton=cancel;
        if(offerDiscard)Choice("არ შეინახო",DialogResult.No);
        var confirm=Choice(action,DialogResult.Yes);
        AcceptButton=offerDiscard?confirm:cancel;
        Controls.AddRange([box,message,buttons]);
        Shown+=(_,_)=>{value.Select(0,0);cancel.Focus();};
    }
}
