using System.Globalization;
using System.Text.Json;
using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

internal sealed class AddressFields
{
    readonly TextBox text,country,region,city,district,street,building,unit,postal,lat,lon;
    static readonly CultureInfo Numbers=CultureInfo.InvariantCulture;
    public AddressFields(EntryDialog dlg,TextBox value,Address? a)
    {
        text=value;
        var map=Office.Button(L.PickOnMap,"map",159);
        dlg.Section(L.Location,map);
        (country,region)=dlg.Pair(L.Country,a?.Country,L.Region,a?.Region);
        (city,district)=dlg.Pair(L.City,a?.City,L.District,a?.District);
        street=dlg.Field(L.Street,a?.Street);
        (building,unit)=dlg.Pair(L.Building,a?.Building,L.AptOffice,a?.Unit);
        postal=dlg.Field(L.PostalCode,a?.PostalCode);
        (lat,lon)=dlg.Pair(L.Latitude,a?.Latitude?.ToString(Numbers),L.Longitude,a?.Longitude?.ToString(Numbers));
        map.Click+=(_,_)=>{
            using var picker=new MapDialog(text.Text,decimal.TryParse(lat.Text,NumberStyles.Float,Numbers,out var y)&&decimal.TryParse(lon.Text,NumberStyles.Float,Numbers,out var x)&&y is >=-85 and <=85&&x is >=-180 and <=180
                ? ((double)y,(double)x):null);
            if(picker.ShowDialog(dlg)!=DialogResult.OK)return;
            lat.Text=picker.Map.Lat.ToString("F7",Numbers);
            lon.Text=picker.Map.Lon.ToString("F7",Numbers);
            if(picker.UseAddress && picker.Selected is Address found){
                text.Text=found.Value;country.Text=found.Country;city.Text=found.City;region.Text=found.Region;
                district.Text=found.District;street.Text=found.Street;building.Text=found.Building;postal.Text=found.PostalCode;
            }
        };
    }
    public Address Build(){
        static string? Read(TextBox t)=>string.IsNullOrWhiteSpace(t.Text)?null:t.Text.Trim();
        decimal? y=null,x=null;
        if(Read(lat)!=null||Read(lon)!=null){
            if(!decimal.TryParse(lat.Text,NumberStyles.Float,Numbers,out var a)||!decimal.TryParse(lon.Text,NumberStyles.Float,Numbers,out var b)
                ||a is < -90 or > 90||b is < -180 or > 180)throw new InvalidDataException(L.CheckTheCoordinates);
            y=a;x=b;
        }
        return new Address{Country=Read(country),Region=Read(region),City=Read(city),District=Read(district),Street=Read(street),
            Building=Read(building),Unit=Read(unit),PostalCode=Read(postal),Latitude=y,Longitude=x};
    }
}
internal static class Geography
{
    public static readonly HttpClient Http=Create();
    static HttpClient Create(){
        var client=new HttpClient{Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=2048000};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("GLGOffice-Clients/1.0 (+https://github.com/GLGOffice/Clients)");
        return client;
    }
    public static async Task<List<Address>> Find(string query,CancellationToken token)
    {
        string host=Environment.GetEnvironmentVariable("GLGOFFICE_PHOTON")??"https://photon.komoot.io";
        using var doc=JsonDocument.Parse(await Http.GetByteArrayAsync(host.TrimEnd('/')+"/"+query,token));
        List<Address> items=[];
        foreach(var feature in doc.RootElement.GetProperty("features").EnumerateArray()){
            var p=feature.GetProperty("properties");
            var xy=feature.GetProperty("geometry").GetProperty("coordinates");
            string? Get(string key)=>p.TryGetProperty(key,out var v)?v.ToString():null;
            string? street=Get("street")??(Get("type")=="street"?Get("name"):null);
            string? city=Get("city")??(Get("type")=="city"?Get("name"):null);
            string line=string.Join(", ",new[]{Get("name"),street,Get("housenumber"),city,Get("country")}.Where(v=>!string.IsNullOrWhiteSpace(v)).Distinct());
            if(line!="")items.Add(new Address{Value=line,Latitude=xy[1].GetDecimal(),Longitude=xy[0].GetDecimal(),Country=Get("country"),
                Region=Get("state")??Get("county"),City=city,District=Get("district")??Get("locality"),Street=street,
                Building=Get("housenumber"),PostalCode=Get("postcode")});
        }
        return items;
    }
}
internal sealed class MapDialog:Form
{
    internal readonly TileMap Map=new();
    internal Address? Selected;
    readonly CheckBox replace=new(){Text=L.UseTheAddressFoundOnTheMap,AutoSize=true,Checked=true,Enabled=false};
    internal bool UseAddress=>replace.Checked;
    readonly TextBox search=new(){Dock=DockStyle.Fill,AccessibleName=L.FindAddress,PlaceholderText=L.EnterAtLeast3Characters};
    readonly ListBox matches=new(){Dock=DockStyle.Top,Visible=false,Height=91,DisplayMember="Value",HorizontalScrollbar=true,AccessibleName=L.Results};
    readonly Label info=new(){Dock=DockStyle.Bottom,Height=29,AutoEllipsis=true,BorderStyle=BorderStyle.Fixed3D,TextAlign=ContentAlignment.MiddleLeft};
    readonly Button ok=new(){Text=L.UsePoint,Width=165,Height=32};
    CancellationTokenSource? lookup;
    public MapDialog(string value,(double lat,double lon)? point){
        Text=L.ChooseAnAddressOpenStreetMap;Icon=Office.AppIcon;Font=Office.Body;
        BackColor=Office.PanelColor;AutoScaleMode=AutoScaleMode.Dpi;
        Padding=new Padding(9);ClientSize=new(784,590);MinimumSize=new(660,485);StartPosition=FormStartPosition.CenterParent;
        info.BackColor=Office.Wash;info.ForeColor=Office.Ink;
        info.Padding=new Padding(4,0,0,0);
        search.Text=value;
        var queryBar=new Panel{Dock=DockStyle.Top,Height=31,Padding=new Padding(0,2,0,2)};
        var find=Office.Button(L.MapSearch,"magnifier",100);find.Dock=DockStyle.Right;
        find.Click+=(_,_)=>Find(false);
        queryBar.Controls.AddRange([search,find]);
        var tools=new Panel{Dock=DockStyle.Bottom,Height=38,Padding=new Padding(0,5,0,2)};
        var zoom=new FlowLayoutPanel{Dock=DockStyle.Left,Width=250,WrapContents=false};
        tools.Controls.Add(zoom);
        Button Btn(string name,int width,Action click){
            var b=new Button{Text=name,Height=30,Width=width,AccessibleName=name,UseVisualStyleBackColor=true,Margin=new Padding(0,0,5,0)};
            b.Click+=(_,_)=>click();zoom.Controls.Add(b);return b;
        }
        var zoomOut=Btn("",40,()=>Map.Zoom(-1));
        zoomOut.Image=Art.Icon("zoom_out");zoomOut.AccessibleName=L.ZoomOut;
        var zoomIn=Btn("",40,()=>Map.Zoom(1));
        zoomIn.Image=Art.Icon("zoom_in");zoomIn.AccessibleName=L.ZoomIn;
        Btn(L.Center,94,()=>Map.PinCenter());
        ok.Image=Art.Icon("map");ok.TextImageRelation=TextImageRelation.ImageBeforeText;
        var cancel=Office.Button(L.Cancel,"cancel",114);
        cancel.DialogResult=DialogResult.Cancel;CancelButton=cancel;
        ok.UseVisualStyleBackColor=true;
        ok.Dock=cancel.Dock=DockStyle.Right;
        tools.Controls.AddRange([ok,new Panel{Dock=DockStyle.Right,Width=7},cancel]);
        ok.Click+=(_,_)=>DialogResult=DialogResult.OK;
        var credit=new LinkLabel{Font=Office.Toolbar,Text="© OpenStreetMap contributors  •  Photon",AutoSize=true,Padding=new Padding(5),Dock=DockStyle.Bottom};
        credit.LinkClicked+=(_,_)=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://www.openstreetmap.org/copyright"){UseShellExecute=true});
        var options=new Panel{Dock=DockStyle.Bottom,Height=29};
        replace.Dock=DockStyle.Left;credit.Dock=DockStyle.Right;
        options.Controls.AddRange([replace,credit]);
        var notice=new Label{ForeColor=Office.Subtle,Font=Office.Toolbar,Text=L.PhotonReceivesTheSearchTextAndThe,Dock=DockStyle.Top,Height=23};
        Controls.AddRange([Map,matches,notice,queryBar,info,options,tools]);
        ok.Enabled=point.HasValue;
        if(point.HasValue)Map.SetPin(point.Value.lat,point.Value.lon);
        info.Text=(point.HasValue?$"{Map.Lat:F6}, {Map.Lon:F6}   •   ":"")+L.ClickTheMapOrSelectTheCenter;
        search.TextChanged+=(_,_)=>Find(false);
        search.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){Find(false);e.SuppressKeyPress=true;}if(e.KeyCode==Keys.Down&&matches.Items.Count>0){matches.Focus();matches.SelectedIndex=0;e.SuppressKeyPress=true;}};
        matches.SelectedIndexChanged+=(_,_)=>{
            if(matches.SelectedItem is not Address place)return;
            lookup?.Cancel();Selected=place;Map.SetPin((double)place.Latitude!.Value,(double)place.Longitude!.Value);
            info.Text=$"{Map.Lat:F6}, {Map.Lon:F6}   •   "+place.Value;ok.Enabled=replace.Enabled=true;
        };
        Map.Picked+=()=>Find(true);
        FormClosed+=(_,_)=>lookup?.Cancel();
    }
    async void Find(bool reverse){
        lookup?.Cancel();Selected=null;matches.Items.Clear();ok.Enabled=reverse;replace.Enabled=matches.Visible=false;
        if(!reverse&&search.Text.Trim().Length<3){info.Text=L.EnterAtLeast3Characters;return;}
        using var pending=lookup=new CancellationTokenSource();
        string query=reverse?FormattableString.Invariant($"reverse?lat={Map.Lat:F7}&lon={Map.Lon:F7}&limit=1"):
            "api/?limit=6&q="+Uri.EscapeDataString(search.Text.Trim());
        info.Text=L.Searching;
        try{
            await Task.Delay(600,pending.Token);
            var result=await Geography.Find(query,pending.Token);
            if(pending.IsCancellationRequested||IsDisposed)return;
            if(reverse){
                Selected=result.FirstOrDefault();replace.Enabled=Selected!=null;
                info.Text=$"{Map.Lat:F6}, {Map.Lon:F6}   •   "+(Selected?.Value??L.NoAddressFound);
            }else{
                foreach(var item in result)matches.Items.Add(item);
                matches.Visible=result.Count>0;
                info.Text=result.Count==0?L.NoMatches:L.ChooseAResult;
            }
        }catch(Exception ex){if(!pending.IsCancellationRequested&&!IsDisposed)info.Text="Photon • "+ex.Message;}
        finally{if(lookup==pending)lookup=null;}
    }
}
