using GLGOffice.Clients;
using PhoneNumbers;
using Address=GLGOffice.Clients.Location;

internal sealed partial class DirectoryForm
{
    static readonly PhoneNumberUtil PhoneUtil=PhoneNumberUtil.GetInstance();
    internal static string PhoneText(string raw){
        try{return PhoneUtil.Format(PhoneUtil.Parse(raw,"GE"),PhoneNumberFormat.INTERNATIONAL);}
        catch(NumberParseException){return raw;}
    }
    internal static string PhoneCountry(string value){
        try{return PhoneUtil.GetRegionCodeForNumber(PhoneUtil.Parse(value,"GE"))??"GE";}
        catch(NumberParseException){return "GE";}
    }
    internal static string Normalize(string text,string country){
        PhoneNumber n;
        try{n=PhoneUtil.Parse(text,country);}
        catch(NumberParseException){throw new InvalidDataException(L.CheckThePhoneNumberAndCountry);}
        if(!PhoneUtil.IsValidNumber(n)||n.HasExtension)throw new InvalidDataException(L.CheckThePhoneNumberAndCountry);
        return PhoneUtil.Format(n,PhoneNumberFormat.E164);
    }
    void Page(string name,string icon,params string[] headers){
        int index=lists.Count;
        var page=new TabPage(name){Tag=name,Padding=new Padding(4)};
        var list=new ListView{Dock=DockStyle.Fill,SmallImageList=Art.Icons,FullRowSelect=true,MultiSelect=false,View=View.Details,
            ShowItemToolTips=true,HideSelection=false,AccessibleName=name,HeaderStyle=ColumnHeaderStyle.Nonclickable};
        Office.Dress(list);
        foreach(var h in headers)list.Columns.Add(h,150);
        list.Resize+=(_,_)=>{
            int w=Math.Max(360,list.ClientSize.Width-5);
            list.Columns[0].Width=w/4;list.Columns[1].Width=headers.Length==3?w/2:w*3/4;
            if(headers.Length==3)list.Columns[2].Width=w/4;
        };
        lists.Add(list);recordTabs.Add(page);tabs.TabPages.Add(page);page.ImageKey=icon;
        var tools=Bar();tools.GripStyle=ToolStripGripStyle.Hidden;
        int Selected()=>list.SelectedIndices.Count>0?list.SelectedIndices[0]:-1;
        void Edit(){if(Selected()>=0)Change(index,Selected());}
        Tool(tools,L.Add,"add",()=>Change(index,-1));Tool(tools,L.Properties,"application_form_edit",Edit);
        Tool(tools,L.Delete,"delete",()=>{
            int i=Selected();if(i<0||current==null)return;
            using var prompt=new DecisionDialog(name,L.DeleteTheSelectedEntryLabel,current.Name+Environment.NewLine+
                list.Items[i].ToolTipText,L.Delete,"delete");
            if(prompt.ShowDialog(this)!=DialogResult.Yes)return;
            var records=RowsFor(current,index);records.RemoveAt(i);
            if(index<3&&records.Count>0&&!records.Cast<Contact>().Any(x=>x.IsPrimary))((Contact)records[0]!).IsPrimary=true;
            ChangedRows();
        });
        ToolStripButton? primary=null;
        if(index<3)primary=Tool(tools,L.Primary,"star",()=>{
            if(Selected()<0||current==null)return;
            var rows=RowsFor(current,index);
            foreach(Contact x in rows)x.IsPrimary=x==rows[Selected()];
            ChangedRows();
        });
        tools.Items.Add(new ToolStripSeparator());
        var copy=Tool(tools,L.Copy,"page_copy",()=>{
            if(Selected()>=0)Clipboard.SetText(list.Items[Selected()].SubItems[1].Text);
        });
        if(index==4)Tool(tools,L.GoTo,"link",()=>{
            int i=Selected();
            if(i<0||current==null)return;
            var target=db.Clients.Records.First(x=>x.Id==current.Links[i].TargetId);
            Reveal(target);
        });
        ToolStripButton? nearby=null;
        if(index==2){
            nearby=Tool(tools,L.NearbyShort,"map",()=>ExploreNearby(Selected()>=0?list.Items[Selected()].Tag as Address:null));
            nearby.ToolTipText=nearby.AccessibleName=L.Nearby;
        }
        void UpdateActions(){
            int i=Selected();
            for(int k=1;k<tools.Items.Count;k++)tools.Items[k].Enabled=i>=0;
            if(nearby!=null)nearby.Enabled=current!=null;
            if(primary!=null)primary.Enabled=i>=0&&list.Items[i].Tag is Contact{IsPrimary:false};
        }
        refreshActions.Add(UpdateActions);
        list.SelectedIndexChanged+=(_,_)=>UpdateActions();UpdateActions();
        var quick=Tool(tools,L.InlineEdit,"pencil",()=>StartRow(list));
        quick.ToolTipText=quick.AccessibleName=L.EditInPlaceF2;
        UpdateActions();
        list.KeyDown+=(_,e)=>{
            if(e.KeyData==(Keys.Control|Keys.C)){copy.PerformClick();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Insert){tools.Items[0].PerformClick();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Delete&&Selected()>=0){tools.Items[2].PerformClick();e.SuppressKeyPress=true;}
        };
        page.Controls.AddRange([list,tools]);
    }
    static System.Collections.IList RowsFor(Client c,int index)=>index switch{0=>c.Phones,1=>c.Emails,2=>c.Locations,3=>c.Metadata,_=>c.Links};
    void FillLists(){
        for(int i=0;i<lists.Count;i++){
            var list=lists[i];
            var tab=recordTabs[i];
            list.Items.Clear();
            refreshActions[i]();
            var caption=i switch{0=>L.PhoneTab,3=>L.Fields,_=>tab.Tag};
            tab.Text=$"{caption} ({(current==null?0:RowsFor(current,i).Count)})";
            if(current==null)continue;
            foreach(var item in RowsFor(current,i)){
                string[] cells=item switch{
                    Contact x=>[(x.IsPrimary?"★ ":"")+x.Label,i==0?PhoneText(x.Value):x.Value,x is Address a?a.City??"":x.Person??""],
                    Fact f=>[f.Key,f.Value],
                    Relationship l=>[l.Label,db.Clients.Records.First(x=>x.Id==l.TargetId).ToString()],
                    _=>[]};
                var row=new ListViewItem(cells){ImageKey=recordTabs[i].ImageKey,Tag=item,ToolTipText=string.Join("   •   ",cells.Where(x=>x.Length>0))};
                if(item is Contact{IsPrimary:true}){row.Font=Office.Bold;row.ForeColor=Office.Ink;}
                Office.Stripe(list,row);
            }
        }
        FillSummary();
        RefreshContactPane();
    }
    void ChangedRows(int? position=null){
        var view=lists[recordTabs.IndexOf(tabs.SelectedTab!)];
        int pos=position??(view.SelectedIndices.Count>0?view.SelectedIndices[0]:int.MaxValue);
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
        using var dialog=new EntryDialog((string)recordTabs[kind].Tag!+(index<0?L.AddEntrySuffix:L.EditEntrySuffix),recordTabs[kind].ImageKey!,c.ToString(),kind==2);
        var label=dialog.Field(kind==3?L.Field:L.Label,old switch{Contact x=>x.Label,Fact f=>f.Key,Relationship l=>l.Label,_=>null});
        void Unique(string text){
            if(string.IsNullOrWhiteSpace(text)){label.Focus();throw new InvalidDataException(L.MissingValue+label.AccessibleName);}
            if(kind!=4&&rows.Cast<object>().Any(r=>r!=old&&string.Equals(r is Fact f?f.Key:((Contact)r).Label,text.Trim(),StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException(L.ThisLabelIsAlreadyInUseLabel);
        }
        object? result=null;
        if(kind==3){
            var value=dialog.Field(L.Value,(old as Fact)?.Value);
            if(!dialog.Accept(this,()=>{Unique(label.Text);result=new Fact{Key=label.Text.Trim(),Value=Required(value)};}))return;
        }else if(kind==4){
            var target=MenuList(L.Client);
            foreach(var other in db.Clients.Records.Where(x=>x!=c).OrderBy(x=>x.Name))target.Items.Add(other);
            if(old is Relationship link)target.SelectedItem=db.Clients.Records.Find(x=>x.Id==link.TargetId);
            dialog.Row(L.Client,target);
            if(!dialog.Accept(this,()=>{
                Unique(label.Text);
                if(target.SelectedItem is not Client dest||c.Links.Any(x=>x!=old&&x.TargetId==dest.Id&&x.Label==label.Text.Trim()))throw new InvalidDataException(L.ChooseADifferentClient);
                result=new Relationship{Label=label.Text.Trim(),TargetId=dest.Id};
            }))return;
        }else{
            var before=old as Contact;
            using var primary=new CheckBox{Text=L.Primary,Checked=rows.Count==0||before?.IsPrimary==true,Enabled=rows.Count!=0&&before?.IsPrimary!=true};

            ComboBox? region=null;
            if(kind==0){
                region=MenuList(L.Country);
                string iso=before==null?"GE":PhoneCountry(before.Value);
                foreach(var k in PhoneUtil.GetSupportedRegions().Order()){
                    string country;try{country=new System.Globalization.RegionInfo(k).EnglishName;}catch(ArgumentException){country=k;}
                    int j=region.Items.Add($"{k}   +{PhoneUtil.GetCountryCodeForRegion(k)}   {country}");if(k==iso)region.SelectedIndex=j;
                }
                if(region.SelectedIndex<0)region.SelectedIndex=0;
                dialog.Row(L.Country,region);
            }
            var value=dialog.Field((string)recordTabs[kind].Tag!,kind==0&&before!=null?PhoneText(before.Value):before?.Value);
            var person=dialog.Field(L.Person,before?.Person);
            if(kind==0)value.Leave+=(_,_)=>{try{value.Text=PhoneText(Normalize(value.Text,region!.Text[..2]));}catch(Exception){}};
            dialog.Primary(primary);
            AddressFields? address=kind==2?new AddressFields(dialog,value,before as Address):null;
            if(!dialog.Accept(this,()=>{
                Unique(label.Text);
                Contact entry=address?.Build()??new Contact();
                entry.IsPrimary=primary.Checked;entry.Label=label.Text.Trim();entry.Person=Optional(person.Text);
                entry.Value=kind==0?Normalize(Required(value),region!.Text[..2]):
                    entry is Address site?Optional(value.Text)??Places.Display(site)??Required(value):Required(value);
                if(kind==1&&!Client.ValidEmail(entry.Value)){value.Focus();throw new InvalidDataException(L.InvalidEmail);}
                result=entry;
            }))return;
            if(primary.Checked)foreach(Contact x in rows)x.IsPrimary=false;
        }
        if(index<0)rows.Add(result);else rows[index]=result;
        ChangedRows(index<0?rows.Count-1:index);
    }
    static string Required(TextBox t)=>Optional(t.Text)??throw new InvalidDataException(L.MissingValue+t.AccessibleName);
}
