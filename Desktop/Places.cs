using System.Text.Json;
using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

internal static class Places
{
    internal static string[] Parts(Address a)=>[a.Country??"",a.Region??"",a.City??"",a.District??"",a.Street??""];
    internal static string? Display(Address a,string? name=null)
    {
        string line=string.Join(", ",new[]{name,a.Street,a.Building,a.Unit,a.District,a.City,a.Region,a.PostalCode,a.Country}
            .Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase));
        if(line!="")return line;
        return a.Latitude!=null&&a.Longitude!=null?FormattableString.Invariant($"{a.Latitude:F6}, {a.Longitude:F6}"):null;
    }

    internal static List<Address> Parse(JsonElement response)
    {
        List<Address> items=[];
        foreach(var feature in response.GetProperty("features").EnumerateArray()){
            if(feature.ValueKind!=JsonValueKind.Object ||
               !feature.TryGetProperty("properties",out var p)||p.ValueKind!=JsonValueKind.Object||
               !feature.TryGetProperty("geometry",out var geometry)||geometry.ValueKind!=JsonValueKind.Object||
               !geometry.TryGetProperty("coordinates",out var xy)||xy.ValueKind!=JsonValueKind.Array||xy.GetArrayLength()<2||
               xy[0].ValueKind!=JsonValueKind.Number||xy[1].ValueKind!=JsonValueKind.Number||
               !xy[0].TryGetDecimal(out var x)||!xy[1].TryGetDecimal(out var y)||x is < -180 or > 180||y is < -90 or > 90)continue;
            string? Get(params string[] keys){
                foreach(string key in keys){
                    if(p.TryGetProperty(key,out var v)&&v.ValueKind is JsonValueKind.String or JsonValueKind.Number&&
                       v.ToString().Trim() is {Length:>0} s)return s;
                    if(p.TryGetProperty("extra",out var extra)&&extra.ValueKind==JsonValueKind.Object&&
                       extra.TryGetProperty(key,out v)&&v.ValueKind is JsonValueKind.String or JsonValueKind.Number&&
                       v.ToString().Trim() is {Length:>0} tag)return tag;
                }
                return null;
            }
            var name=Get("name");
            string? Named(params string[] types)=>types.Contains(Get("type"))||types.Contains(Get("osm_value"))?name:null;
            var a=new Address{
                Longitude=x,Latitude=y,
                Country=Get("country","addr:country")??Named("country"),
                Region=Get("state","region","province","addr:state","addr:province")??Named("state","region","province")??Get("county"),
                City=Get("village","hamlet","town","addr:village")??Named("village","hamlet","town")
                    ??Get("city","settlement","addr:city","addr:place")??Named("city","settlement")
                    ??Get("municipality","locality")??Named("locality","municipality"),
                District=Get("district","city_district","suburb","borough","quarter","neighbourhood","neighborhood","addr:district","addr:suburb")
                    ??Named("district","suburb","borough","quarter","neighbourhood","neighborhood")??Get("locality","county"),
                Street=Get("street","road","pedestrian","addr:street")??Named("street","road","pedestrian"),
                Building=Get("housenumber","house_number","addr:housenumber"),
                PostalCode=Get("postcode","postalcode","postal_code","addr:postcode"),
                Unit=Get("unit","flat","addr:unit")
            };
            if(a.District==a.Region||a.District==a.City)a.District=null;
            if(Display(a,name) is not {} line)continue;
            a.Value=line;
            items.Add(a);
        }
        return items;
    }

    internal static bool Pinned(Address a)=>a.Latitude!=null&&a.Longitude!=null;
    internal static double DistanceKm(Address a,Address b)
    {
        const double rad=Math.PI/180;
        double lat1=(double)a.Latitude!.Value*rad,lat2=(double)b.Latitude!.Value*rad;
        double dLon=(double)(b.Longitude!.Value-a.Longitude!.Value)*rad;
        double h=Math.Pow(Math.Sin((lat2-lat1)/2),2)+Math.Cos(lat1)*Math.Cos(lat2)*Math.Pow(Math.Sin(dLon/2),2);
        return 12742.0176*Math.Asin(Math.Sqrt(Math.Clamp(h,0,1)));
    }
    internal sealed record Hit(Client Client,Address Place,double Km);
    internal static Hit[] Near(IEnumerable<Client> clients,Guid source,Address anchor,double km)=>
        !Pinned(anchor)?[]:clients.Where(c=>c.Id!=source)
            .SelectMany(c=>c.Locations.Where(Pinned).Select(a=>new Hit(c,a,DistanceKm(anchor,a))))
            .Where(hit=>hit.Km<=km).OrderBy(hit=>hit.Km).ThenBy(hit=>hit.Client.Name).ThenBy(hit=>hit.Place.Label).ToArray();
}

// Build one path per address. Never combine components from separate sites.
// Keep unique members per branch so flattening cannot duplicate a client.
internal sealed class PlaceBranch(int depth=-1,string name="",string path="geo")
{
    internal int Depth=>depth;
    internal string Name=>name;
    internal string Key=>path;
    readonly Dictionary<(int,string),PlaceBranch> children=[];
    internal IEnumerable<PlaceBranch> Children=>children.Values.OrderBy(b=>b.Depth).ThenBy(b=>b.Name);
    internal readonly Dictionary<Client,Address> Members=[], Direct=[];
    static void Include(Dictionary<Client,Address> members,Client client,Address site){
        if(site.IsPrimary||!members.ContainsKey(client))members[client]=site;
    }
    internal static PlaceBranch Build(IEnumerable<Client> clients)
    {
        var root=new PlaceBranch();
        foreach(var c in clients){
            IEnumerable<Address> addresses=c.Locations.Count==0?[new Address{City=c.City}]:c.Locations;
            foreach(var address in addresses){
                var branch=root;
                var values=Places.Parts(address);
                for(int i=0;i<values.Length;i++){
                    var value=values[i].Trim();
                    if(value.Length>0)branch=branch.Child(i,value,c,address);
                }
                if(branch==root)branch=root.Child(5,"",c,address);
                Include(branch.Direct,c,address);
            }
        }
        return root;
    }
    PlaceBranch Child(int index,string value,Client member,Address site)
    {
        string normal=value.ToUpperInvariant();
        var key=(index,normal);
        if(!children.TryGetValue(key,out var child))
            children[key]=child=new PlaceBranch(index,value,$"{path}/{index}.{normal.Length}.{normal}");
        Include(child.Members,member,site);
        return child;
    }
}
