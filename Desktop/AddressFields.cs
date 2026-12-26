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
        var map=new Button{Text="რუკა და მისამართის ძებნა",Image=Art.Icon("map"),TextImageRelation=TextImageRelation.ImageBeforeText};
        dlg.Row("OpenStreetMap",map);
        country=dlg.Field("ქვეყანა",a?.Country);
        region=dlg.Field("რეგიონი",a?.Region);
        city=dlg.Field("ქალაქი",a?.City);
        district=dlg.Field("რაიონი",a?.District);
        street=dlg.Field("ქუჩა",a?.Street);
        building=dlg.Field("შენობა",a?.Building);
        unit=dlg.Field("ბინა / ოფისი",a?.Unit);
        postal=dlg.Field("ინდექსი",a?.PostalCode);
        lat=dlg.Field("განედი",a?.Latitude?.ToString(Numbers));
        lon=dlg.Field("გრძედი",a?.Longitude?.ToString(Numbers));
        map.Click+=(_,_)=>{
            using var picker=new MapDialog(text.Text,decimal.TryParse(lat.Text,out var y)&&decimal.TryParse(lon.Text,out var x)&&y is >=-85 and <=85&&x is >=-180 and <=180
                ? ((double)y,(double)x):null);
            if(picker.ShowDialog(dlg)!=DialogResult.OK)return;
            lat.Text=picker.Map.Lat.ToString("F7",Numbers);
            lon.Text=picker.Map.Lon.ToString("F7",Numbers);
            if(picker.Selected is Address found){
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
                ||a is < -90 or > 90||b is < -180 or > 180)throw new InvalidDataException("შეამოწმეთ კოორდინატები.");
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
    readonly TextBox search=new(){Dock=DockStyle.Top,AccessibleName="მისამართის ძებნა",PlaceholderText="მინიმუმ 3 სიმბოლო"};
    readonly ListBox matches=new(){Dock=DockStyle.Top,Height=94,DisplayMember="Value",HorizontalScrollbar=true,AccessibleName="შედეგები"};
    readonly Label info=new(){Dock=DockStyle.Bottom,Height=30,TextAlign=ContentAlignment.MiddleLeft};
    readonly Button ok=new(){Text="წერტილის არჩევა",Width=165,Height=32};
    CancellationTokenSource? lookup;
    public MapDialog(string value,(double lat,double lon)? point){
        Text="OpenStreetMap  •  Photon";ClientSize=new(800,635);MinimumSize=new(590,500);StartPosition=FormStartPosition.CenterParent;
        search.Text=value;
        var tools=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=43};
        Button Btn(string name,int width,Action click){
            var b=new Button{Text=name,Height=32,Width=width,AccessibleName=name};
            b.Click+=(_,_)=>click();tools.Controls.Add(b);return b;
        }
        Btn("−",40,()=>Map.Zoom(-1));Btn("+",40,()=>Map.Zoom(1));
        Btn("ცენტრი",94,()=>Map.PinCenter());
        Btn("ძიება",90,()=>Find(false));
        tools.Controls.Add(ok);ok.Click+=(_,_)=>DialogResult=DialogResult.OK;
        CancelButton=Btn("გაუქმება",105,()=>DialogResult=DialogResult.Cancel);
        var credit=new LinkLabel{Text="© OpenStreetMap contributors  •  Photon",AutoSize=true,Padding=new Padding(5),Dock=DockStyle.Bottom};
        credit.LinkClicked+=(_,_)=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://www.openstreetmap.org/copyright"){UseShellExecute=true});
        Controls.AddRange([Map,matches,search,info,tools,credit]);
        ok.Enabled=point.HasValue;
        if(point.HasValue)Map.SetPin(point.Value.lat,point.Value.lon);
        info.Text="ძიება იგზავნება Photon-ში. დააწკაპუნეთ რუკაზე მისამართის მისაღებად.";
        search.TextChanged+=(_,_)=>Find(false);
        search.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Down&&matches.Items.Count>0){matches.Focus();matches.SelectedIndex=0;e.SuppressKeyPress=true;}};
        matches.SelectedIndexChanged+=(_,_)=>{
            if(matches.SelectedItem is not Address place)return;
            lookup?.Cancel();Selected=place;Map.SetPin((double)place.Latitude!.Value,(double)place.Longitude!.Value);
            info.Text=place.Value;ok.Enabled=true;
        };
        Map.Picked+=()=>Find(true);
        FormClosed+=(_,_)=>lookup?.Cancel();
    }
    async void Find(bool reverse){
        lookup?.Cancel();Selected=null;matches.Items.Clear();ok.Enabled=reverse;
        if(!reverse&&search.Text.Trim().Length<3){info.Text="მინიმუმ 3 სიმბოლო";return;}
        using var pending=lookup=new CancellationTokenSource();
        string query=reverse?FormattableString.Invariant($"reverse?lat={Map.Lat:F7}&lon={Map.Lon:F7}&limit=1"):
            "api/?limit=6&q="+Uri.EscapeDataString(search.Text.Trim());
        info.Text="ძიება…";
        try{
            await Task.Delay(600,pending.Token);
            var result=await Geography.Find(query,pending.Token);
            if(pending.IsCancellationRequested||IsDisposed)return;
            if(reverse){
                Selected=result.FirstOrDefault();
                info.Text=$"{Map.Lat:F6}, {Map.Lon:F6}   •   "+(Selected?.Value??"მისამართი ვერ მოიძებნა");
            }else{
                foreach(var item in result)matches.Items.Add(item);
                info.Text=result.Count==0?"ვერ მოიძებნა":"აირჩიეთ შედეგი";
            }
        }catch(Exception ex){if(!pending.IsCancellationRequested&&!IsDisposed)info.Text="Photon • "+ex.Message;}
        finally{if(lookup==pending)lookup=null;}
    }
}
