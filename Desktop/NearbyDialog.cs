using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

internal sealed partial class DirectoryForm
{
    void ExploreNearby(Address? preferred)
    {
        if(CommandClient is not {} client)return;
        using var form=new NearbyDialog(client,preferred,db.Clients.Records.Where(c=>!drafts.Contains(c.Id)).ToArray());
        if(form.ShowDialog(this)==DialogResult.OK&&form.Selection is {} hit){
            HideDirectory();
            Reveal(hit.Client);
            tabs.SelectedTab=recordTabs[2];
            int index=hit.Client.Locations.IndexOf(hit.Place);
            if(index>=0){
                lists[2].SelectedItems.Clear();
                lists[2].Items[index].Selected=true;
                lists[2].Items[index].EnsureVisible();
                lists[2].Focus();
            }
        }
    }
}

internal sealed class NearbyDialog : Form
{
    sealed record Source(Address Site){
        public override string ToString()=>Site.Label+"  •  "+Site.Value;
    }
    readonly Client client;
    readonly Client[] candidates;
    readonly Address? preferred;
    internal readonly ComboBox Origin=new(){DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,AccessibleName=L.Address,DropDownWidth=570};
    internal readonly NumericUpDown Radius=new(){DecimalPlaces=2,Increment=0.25m,Minimum=0.01m,Maximum=20050,Value=5,
        Width=92,TextAlign=HorizontalAlignment.Right,AccessibleName=L.English?"Radius in km":"რადიუსი კმ-ში"};
    internal readonly TileMap Map=new();
    internal readonly ListView Results=new(){MultiSelect=false,View=View.Details,FullRowSelect=true,HideSelection=false,
        HeaderStyle=ColumnHeaderStyle.Nonclickable,AccessibleName=L.Nearby,Dock=DockStyle.Fill};
    readonly Button open=Office.Button(L.Open,"book_open",115);
    internal readonly Button ShowMap=Office.Button(L.ShowMap,"map",161);
    readonly Label status=new(){AutoEllipsis=true,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
    readonly Label siteInfo=new(){Dock=DockStyle.Bottom,AutoEllipsis=true,UseMnemonic=false,BackColor=Office.Wash,
        Padding=new Padding(7,4,3,3),Height=53,TextAlign=ContentAlignment.MiddleLeft,AccessibleName=L.Address};
    bool opened;
    readonly CheckBox archived=new(){Text=L.Archived,AutoSize=true,Margin=new Padding(10,5,0,0)};
    readonly SplitContainer split=new(){Dock=DockStyle.Fill,Width=960,Panel2Collapsed=true,SplitterDistance=470,Panel1MinSize=342,Panel2MinSize=320};
    Places.Hit[] hits=[];
    Address? Center=>(Origin.SelectedItem as Source)?.Site;
    int Index=>Results.SelectedIndices.Count>0?Results.SelectedIndices[0]:-1;
    internal Places.Hit? Selection=>Index>=0&&Index<hits.Length?hits[Index]:null;

    void FitColumns(){
        int width=Results.ClientSize.Width-LogicalToDeviceUnits(6);
        if(width<LogicalToDeviceUnits(260))return;
        int first=LogicalToDeviceUnits(hits.Length>=100?61:48);
        int last=LogicalToDeviceUnits(98);
        int middle=width-first-last;
        int address=middle<LogicalToDeviceUnits(312)?0:middle*46/100;
        Results.BeginUpdate();
        Results.Columns[0].Width=first;
        Results.Columns[2].Width=address;
        Results.Columns[1].Width=middle-address;
        Results.Columns[3].Width=last;
        Results.EndUpdate();
    }

    void Preview(){
        open.Enabled=Selection!=null;
        Map.Highlight(Index);
        siteInfo.Text=Selection is {} hit ? hit.Client+Environment.NewLine+hit.Place.Label+"   •   "+hit.Place.Value :
            Center==null?(L.English?"Choose a saved address with coordinates or pick a map pin.":"აირჩიეთ მისამართი კოორდინატებით ან მიუთითეთ ადგილი რუკაზე.") :
            (L.English?"No pinned addresses in range. Increase the distance to search farther.":"ამ რადიუსში მისამართები ვერ მოიძებნა. გაზარდეთ მანძილი.");
    }

    internal NearbyDialog(Client owner,Address? selected,Client[] clients)
    {
        client=owner;candidates=clients;preferred=selected;
        Text=L.Nearby+"   —   "+owner.Name;Icon=Office.AppIcon;Font=Office.Body;AutoScaleMode=AutoScaleMode.Dpi;
        StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(960,525);MinimumSize=new Size(842,409);
        Padding=new Padding(8);BackColor=Office.PanelColor;
        var from=new Panel{Dock=DockStyle.Top,Height=34,Padding=new Padding(0,2,0,3)};
        var choose=Office.Button(L.PickOnMap,"map",174);choose.Dock=DockStyle.Right;
        choose.Click+=(_,_)=>Pick();
        from.Controls.AddRange([Origin,new Panel{Dock=DockStyle.Right,Width=6},choose,
            new Label{Text=L.English?"From":"საწყისი",Dock=DockStyle.Left,Width=77,TextAlign=ContentAlignment.MiddleLeft}]);
        var options=new FlowLayoutPanel{Dock=DockStyle.Top,Height=36,WrapContents=false};
        options.Controls.AddRange([new Label{Text=L.English?"Within":"რადიუსი",Width=74,Height=28,Margin=Padding.Empty,TextAlign=ContentAlignment.MiddleLeft},
            Radius,new Label{Text=L.English?"km":"კმ",AutoSize=true,Margin=new Padding(1,6,3,0)},archived]);
        Office.Dress(Results);
        Results.Columns.Add("#",51);Results.Columns.Add(L.Client,172);Results.Columns.Add(L.Address,156);
        Results.Columns.Add(L.English?"Distance":"მანძილი",83,HorizontalAlignment.Right);
        Results.SizeChanged+=(_,_)=>FitColumns();
        split.Panel1.Controls.AddRange([Results,siteInfo]);
        var legend=new Panel{Dock=DockStyle.Bottom,Height=30,BackColor=Office.Wash};
        var credit=new LinkLabel{Text="© OpenStreetMap contributors",Font=Office.Toolbar,AutoSize=true,Dock=DockStyle.Right,Padding=new Padding(2,7,4,0)};
        credit.LinkClicked+=(_,_)=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://www.openstreetmap.org/copyright"){UseShellExecute=true});
        legend.Controls.AddRange([new Label{Text=L.English?"Red pin • origin":"წითელი • საწყისი",Dock=DockStyle.Fill,
            Font=Office.Toolbar,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},credit]);
        var zoom=new FlowLayoutPanel{Dock=DockStyle.Top,Height=34,WrapContents=false};
        foreach(var (label,key,by) in new[]{(L.ZoomOut,"zoom_out",-1),(L.ZoomIn,"zoom_in",1),(L.English?"Fit all":"ყველა","world",0)}){
            var button=Office.Button(by==0?label:"",key,by==0?108:38);
            button.AccessibleName=label;button.Margin=new Padding(1,1,3,1);
            button.Click+=(_,_)=>{if(by==0)Fit();else Map.Zoom(by);};
            zoom.Controls.Add(button);
        }
        split.Panel2.Controls.AddRange([Map,legend,zoom]);
        var buttons=new Panel{Dock=DockStyle.Bottom,Height=39,Padding=new Padding(0,7,0,0)};
        var close=Office.Button(L.Close,"cancel");close.DialogResult=DialogResult.Cancel;CancelButton=close;
        foreach(var button in new[]{ShowMap,open,close})button.Dock=DockStyle.Right;
        buttons.Controls.AddRange([status,ShowMap,new Panel{Dock=DockStyle.Right,Width=7},open,new Panel{Dock=DockStyle.Right,Width=7},close]);
        Controls.AddRange([split,options,from,buttons]);
        foreach(var site in owner.Locations.Where(Places.Pinned).OrderByDescending(s=>s==selected).ThenByDescending(s=>s.IsPrimary))
            Origin.Items.Add(new Source(site));
        if(Origin.Items.Count>0&&(selected==null||Places.Pinned(selected)))Origin.SelectedIndex=0;
        Origin.SelectedIndexChanged+=(_,_)=>RefreshHits();
        Radius.ValueChanged+=(_,_)=>RefreshHits();
        archived.CheckedChanged+=(_,_)=>RefreshHits();
        Results.SelectedIndexChanged+=(_,_)=>Preview();
        Map.MarkerPicked+=i=>{if(i>=Results.Items.Count)return;Results.Items[i].Selected=true;Results.Items[i].EnsureVisible();};
        ShowMap.Click+=(_,_)=>{
            split.Panel2Collapsed=!split.Panel2Collapsed;
            if(!opened&&!split.Panel2Collapsed){
                split.SplitterDistance=(split.Width-split.SplitterWidth)/2;
                opened=true;
            }
            FitColumns();
            ShowMap.Text=ShowMap.AccessibleName=split.Panel2Collapsed?L.ShowMap:(L.English?"Hide map":"რუკის დამალვა");
            Fit();
        };
        open.Click+=(_,_)=>{if(Selection!=null)DialogResult=DialogResult.OK;};
        Results.ItemActivate+=(_,_)=>open.PerformClick();
        Shown+=(_,_)=>{RefreshHits();if(Center==null||selected!=null&&!Places.Pinned(selected))choose.Focus();};
    }

    void Pick(){
        var a=Center;
        using var picker=new MapDialog(a==null?preferred?.Value??"":"",a==null?null:((double)a.Latitude!.Value,(double)a.Longitude!.Value));
        if(picker.ShowDialog(this)!=DialogResult.OK)return;
        var point=new Address{Label=L.English?"Map pin":"ნიშნული",Value=picker.Selected?.Value??$"{picker.Map.Lat:F6}, {picker.Map.Lon:F6}",
            Latitude=(decimal)picker.Map.Lat,Longitude=(decimal)picker.Map.Lon};
        Origin.SelectedIndex=Origin.Items.Add(new Source(point));
    }
    void Fit(){
        if(!split.Panel2Collapsed&&Center is {} site)Map.ShowSites(site,hits,Index);
    }
    void RefreshHits(){
        hits=Center is {} a?Places.Near(candidates.Where(c=>archived.Checked||!c.Archived),client.Id,a,(double)Radius.Value):[];
        Results.BeginUpdate();
        Results.Items.Clear();
        foreach(var h in hits){
            string distance=h.Km<1?$"{h.Km*1000:F0} "+(L.English?"m":"მ"):$"{h.Km:F2} "+(L.English?"km":"კმ");
            var label=h.Client.Name+(h.Client.Archived?L.ArchiveSuffix:"");
            string address=h.Place.Label+" • "+h.Place.Value;
            Office.Stripe(Results,new ListViewItem([(Results.Items.Count+1).ToString(),label,address,distance]){
                ImageKey=EntityIcons.For(h.Client),ToolTipText=h.Client+Environment.NewLine+address+"  •  "+distance});
        }
        Results.EndUpdate();
        if(hits.Length>0)Results.Items[0].Selected=true;
        FitColumns();Preview();ShowMap.Enabled=Center!=null;
        int count=hits.Select(x=>x.Client.Id).Distinct().Count();
        status.Text=Center==null?(L.English?"Pick a starting point on the map.":"აირჩიეთ საწყისი წერტილი რუკაზე.") :
            L.English?$"Clients {count}  •  Sites {hits.Length}  •  Straight-line distance":$"კლიენტი {count}  •  მისამართი {hits.Length}  •  პირდაპირი მანძილი";
        Fit();
    }
}
