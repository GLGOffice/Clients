using GLGOffice.Clients;
using PhoneNumbers;
using Address=GLGOffice.Clients.Location;

internal sealed class EntryDialog:Form
{
    readonly TableLayoutPanel table=new(){Dock=DockStyle.Fill,ColumnCount=2,AutoScroll=true,Padding=new Padding(8)};
    readonly Button ok=new(){Text="გამოყენება",Width=130,Height=32,Image=Art.Icon("disk"),TextImageRelation=TextImageRelation.ImageBeforeText};
    public EntryDialog(string title)
    {
        Text=title;StartPosition=FormStartPosition.CenterParent;ClientSize=new(555,230);
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        var buttons=new FlowLayoutPanel{FlowDirection=FlowDirection.RightToLeft,Height=44,Dock=DockStyle.Bottom};
        var cancel=new Button{Text="გაუქმება",DialogResult=DialogResult.Cancel,Width=108,Height=32};
        buttons.Controls.AddRange([cancel,ok]);AcceptButton=ok;CancelButton=cancel;Controls.AddRange([table,buttons]);
    }
    public void Row(string name,Control field)
    {
        int i=table.RowCount++;table.RowStyles.Add(new RowStyle(SizeType.Absolute,36));
        table.Controls.Add(new Label{Text=name,AutoSize=true,Anchor=AnchorStyles.Left},0,i);
        field.AccessibleName=name;field.Dock=DockStyle.Fill;table.Controls.Add(field,1,i);
        ClientSize=new Size(555,Math.Min(620,100+table.RowCount*36));
    }
    public TextBox Field(string name,string? text){
        var field=new TextBox{Text=text??""};Row(name,field);return field;
    }
    public bool Accept(Form owner,Action validate){
        ok.Click+=(_,_)=>{try{validate();DialogResult=DialogResult.OK;}catch(Exception e){MessageBox.Show(this,e.Message,Text);}};
        return ShowDialog(owner)==DialogResult.OK;
    }
}
internal sealed partial class DirectoryForm
{
    static readonly PhoneNumberUtil PhoneUtil=PhoneNumberUtil.GetInstance();
    static string PhoneText(string raw){
        try{return PhoneUtil.Format(PhoneUtil.Parse(raw,"GE"),PhoneNumberFormat.INTERNATIONAL);}
        catch(NumberParseException){return raw;}
    }
    static string Normalize(string text,string country){
        var n=PhoneUtil.Parse(text,country);
        if(!PhoneUtil.IsValidNumber(n)||n.HasExtension)throw new InvalidDataException("შეამოწმეთ ნომერი და ქვეყანა.");
        return PhoneUtil.Format(n,PhoneNumberFormat.E164);
    }
    void Page(string name,string icon,params string[] headers){
        int index=lists.Count;
        var page=new TabPage(name){Tag=name,Padding=new Padding(4)};
        var list=new ListView{Dock=DockStyle.Fill,SmallImageList=Art.Icons,FullRowSelect=true,MultiSelect=false,View=View.Details,
            HideSelection=false,AccessibleName=name,HeaderStyle=ColumnHeaderStyle.Nonclickable};
        foreach(var h in headers)list.Columns.Add(h,150);
        list.Resize+=(_,_)=>{
            int w=Math.Max(360,list.ClientSize.Width-24);
            list.Columns[0].Width=w/4;list.Columns[1].Width=headers.Length==3?w/2:w*3/4;
            if(headers.Length==3)list.Columns[2].Width=w/4;
        };
        lists.Add(list);tabs.TabPages.Add(page);page.ImageKey=icon;
        var tools=Bar();tools.GripStyle=ToolStripGripStyle.Hidden;
        int Selected()=>list.SelectedIndices.Count>0?list.SelectedIndices[0]:-1;
        void Edit(){if(Selected()>=0)Change(index,Selected());}
        Tool(tools,"დამატება","add",()=>Change(index,-1));Tool(tools,"შეცვლა","pencil",Edit);
        Tool(tools,"წაშლა","delete",()=>{
            int i=Selected();if(i<0||current==null||MessageBox.Show(this,"წაიშალოს ჩანაწერი?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            var records=RowsFor(current,index);records.RemoveAt(i);
            if(index<3&&records.Count>0&&!records.Cast<Contact>().Any(x=>x.IsPrimary))((Contact)records[0]!).IsPrimary=true;
            ChangedRows();
        });
        if(index<3)Tool(tools,"ძირითადი","tag",()=>{
            if(Selected()<0||current==null)return;
            var rows=RowsFor(current,index);
            foreach(Contact x in rows)x.IsPrimary=x==rows[Selected()];
            ChangedRows();
        });
        void UpdateActions(){
            for(int k=1;k<tools.Items.Count;k++)tools.Items[k].Enabled=Selected()>=0;
        }
        list.SelectedIndexChanged+=(_,_)=>UpdateActions();UpdateActions();
        list.ItemActivate+=(_,_)=>Run(Edit);
        list.KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Insert){tools.Items[0].PerformClick();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Delete&&Selected()>=0){tools.Items[2].PerformClick();e.SuppressKeyPress=true;}
        };
        page.Controls.AddRange([list,tools]);
    }
    static System.Collections.IList RowsFor(Client c,int index)=>index switch{0=>c.Phones,1=>c.Emails,2=>c.Locations,3=>c.Metadata,_=>c.Links};
    void FillLists(){
        foreach(var view in lists){
            view.Items.Clear();
            var tab=tabs.TabPages[lists.IndexOf(view)];
            tab.Text=$"{tab.Tag} ({view.Items.Count})";
        }
        if(current==null)return;
        for(int i=0;i<lists.Count;i++){
            var list=lists[i];
            var tab=tabs.TabPages[i];
            tab.Text=$"{tab.Tag} ({RowsFor(current,i).Count})";
            foreach(var item in RowsFor(current,i)){
                string[] cells=item switch{
                    Contact x=>[(x.IsPrimary?"★ ":"")+x.Label,i==0?PhoneText(x.Value):x.Value,x is Address a?a.City??"":x.Person??""],
                    Fact f=>[f.Key,f.Value],
                    Relationship l=>[l.Label,db.Clients.Records.First(x=>x.Id==l.TargetId).ToString()],
                    _=>[]};
                var row=new ListViewItem(cells){ImageKey=tabs.TabPages[i].ImageKey};
                if(item is Contact{IsPrimary:true}){row.BackColor=SystemColors.Info;row.ForeColor=SystemColors.InfoText;}
                list.Items.Add(row);
            }
        }
    }
    void ChangedRows(){
        var view=lists[tabs.SelectedIndex];
        int pos=view.SelectedIndices.Count>0?view.SelectedIndices[0]:int.MaxValue;
        Touch();FillLists();Rebuild();
        if(view.Items.Count>0){
            var row=view.Items[Math.Min(pos,view.Items.Count-1)];
            row.Selected=row.Focused=true;row.EnsureVisible();
        }
        view.Focus();
    }
    void Change(int kind,int index)
    {
        var c=current;if(c==null)return;
        var rows=RowsFor(c,kind);
        object? old=index<0?null:rows[index];
        using var dialog=new EntryDialog((string)tabs.TabPages[kind].Tag!);
        var label=dialog.Field(kind==3?"ველი":"ნიშნული",old switch{Contact x=>x.Label,Fact f=>f.Key,Relationship l=>l.Label,_=>null});
        void Unique(string text){
            if(string.IsNullOrWhiteSpace(text))throw new InvalidDataException("შეავსეთ ველი");
            if(kind!=4&&rows.Cast<object>().Any(r=>r!=old&&string.Equals(r is Fact f?f.Key:((Contact)r).Label,text.Trim(),StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("ნიშნული მეორდება");
        }
        object? result=null;
        if(kind==3){
            var value=dialog.Field("მნიშვნელობა",(old as Fact)?.Value);
            if(!dialog.Accept(this,()=>{Unique(label.Text);result=new Fact{Key=label.Text.Trim(),Value=Required(value)};}))return;
        }else if(kind==4){
            var target=MenuList("კლიენტი");
            foreach(var other in db.Clients.Records.Where(x=>x!=c).OrderBy(x=>x.Name))target.Items.Add(other);
            if(old is Relationship link)target.SelectedItem=db.Clients.Records.Find(x=>x.Id==link.TargetId);
            dialog.Row("კლიენტი",target);
            if(!dialog.Accept(this,()=>{
                Unique(label.Text);
                if(target.SelectedItem is not Client dest||c.Links.Any(x=>x!=old&&x.TargetId==dest.Id&&x.Label==label.Text.Trim()))throw new InvalidDataException("აირჩიეთ სხვა კლიენტი");
                result=new Relationship{Label=label.Text.Trim(),TargetId=dest.Id};
            }))return;
        }else{
            var before=old as Contact;
            var primary=new CheckBox{Checked=rows.Count==0||before?.IsPrimary==true,Enabled=rows.Count!=0&&before?.IsPrimary!=true};
            dialog.Row("ძირითადი",primary);
            var region=MenuList("ქვეყანა");
            if(kind==0){
                string iso="GE";
                if(before!=null)try{iso=PhoneUtil.GetRegionCodeForNumber(PhoneUtil.Parse(before.Value,"GE"))??"GE";}catch(NumberParseException){}
                foreach(var k in PhoneUtil.GetSupportedRegions().Order()){
                    string country;try{country=new System.Globalization.RegionInfo(k).EnglishName;}catch(ArgumentException){country=k;}
                    int j=region.Items.Add($"{k}   +{PhoneUtil.GetCountryCodeForRegion(k)}   {country}");if(k==iso)region.SelectedIndex=j;
                }
                if(region.SelectedIndex<0)region.SelectedIndex=0;
                dialog.Row("ქვეყანა",region);
            }
            var value=dialog.Field((string)tabs.TabPages[kind].Tag!,before?.Value);
            var person=dialog.Field("პირი",before?.Person);
            if(kind==0)value.Leave+=(_,_)=>{try{value.Text=PhoneText(Normalize(value.Text,region.Text[..2]));}catch(Exception){}};
            AddressFields? address=kind==2?new AddressFields(dialog,value,before as Address):null;
            if(!dialog.Accept(this,()=>{
                Unique(label.Text);
                Contact entry=address?.Build()??new Contact();
                entry.IsPrimary=primary.Checked;entry.Label=label.Text.Trim();entry.Person=Optional(person.Text);
                entry.Value=kind==0?Normalize(Required(value),region.Text[..2]):Required(value);
                if(kind==1&&!Client.ValidEmail(entry.Value))throw new InvalidDataException("არასწორი ელფოსტა");
                result=entry;
            }))return;
            if(primary.Checked)foreach(Contact x in rows)x.IsPrimary=false;
        }
        if(index<0)rows.Add(result);else rows[index]=result;
        ChangedRows();
    }
    static string Required(TextBox t)=>Optional(t.Text)??throw new InvalidDataException("შეავსეთ ველი • "+t.AccessibleName);
}
