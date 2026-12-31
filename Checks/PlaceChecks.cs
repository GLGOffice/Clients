using System.Text.Json;
using GLGOffice.Clients;

internal static class PlaceChecks
{
    internal static void Run(Action<bool,string> check,Action<Action,string> reject)
    {
        var c=new Client{Id=Guid.NewGuid(),Name="A",TaxId="001234567",UpdatedUtc=DateTime.UtcNow};
        check(c.EffectiveType()==EntityType.Company,"Nine-digit ID is a company");
        var b=new Client{Id=Guid.NewGuid(),Name="B",TaxId="00123456789",UpdatedUtc=c.UpdatedUtc,ParentId=c.Id};
        check(b.EffectiveType()==EntityType.Individual,"Eleven-digit ID is a person even in a branch");
        var list=new ClientList{Records=[c,b]};
        var legacy=DirectoryStore.Encode(list);
        check(!System.Text.Encoding.UTF8.GetString(legacy).Contains("entityType")&&!JsonSerializer.Serialize(c).Contains("Logo"),
            "Old V1 records omit optional profile fields");
        byte[] bytes=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        string key=ClientLogo.FileName(bytes);
        c.Logo=new(){Data=bytes};b.EntityType=EntityType.Warehouse;
        var copy=DirectoryStore.Parse<ClientList>(DirectoryStore.Encode(list)).Records;
        check(copy[1].Logo==null&&copy[1].LogoOwner(copy)?.Logo?.Data?.SequenceEqual(bytes)==true&&
            copy[1].EffectiveType()==EntityType.Warehouse,"Inline logo inheritance and enum override survive XML");
        b.Logo=new(){Href=key};
        copy=DirectoryStore.Parse<ClientList>(DirectoryStore.Encode(list)).Records;
        check(copy[1].LogoOwner(copy)==copy[1]&&copy[1].Logo?.Href==key,"Relative logo overrides inherited logo");
        b.Logo.Data=bytes;reject(()=>DirectoryStore.Encode(list),"Reject two logo sources");
        b.Logo=new(){Href="../"+key};reject(()=>DirectoryStore.Encode(list),"Reject traversal");
        b.Logo=new(){Data=new byte[100]};reject(()=>DirectoryStore.Encode(list),"Reject invalid image");
        b.Logo=null;
        using var json=JsonDocument.Parse("""
        {"features":[
          {"properties":{"name":"Ushguli","type":"village","country":"Georgia","state":"Samegrelo","county":"Mestia"},"geometry":{"coordinates":[43,42.9]}},
          {"properties":{"city":"Tbilisi","suburb":"Vake","road":"Example","house_number":3,"unit":"A","postcode":"0162"},"geometry":{"coordinates":[44.7,41.71]}},
          {"properties":{"name":"Invalid"},"geometry":{"coordinates":[999,0]}},
          {"properties":{"type":"street","name":"First","town":"Town","neighbourhood":"North"},"geometry":{"coordinates":[1,2]}},
          {"properties":{"type":"locality","name":"Hamlet"},"geometry":null},
          {"properties":{"type":"village","name":"Village","city":"County capital","extra":{"addr:postcode":"0001","addr:unit":"3"}},"geometry":{"coordinates":[1,2]}}
        ]}
        """);
        var places=Places.Parse(json.RootElement);
        check(places.Count==4&&places[0] is {City:"Ushguli",District:"Mestia",Street:null,PostalCode:null,Latitude:42.9m},
            "Village without street or postcode, invalid features skipped");
        check(places[1] is {PostalCode:"0162",Street:"Example",Building:"3",District:"Vake",Unit:"A"}&&
            places[2] is {City:"Town",District:"North",Street:"First"},"Resolve detailed and partial Photon features");
        check(places[3] is {City:"Village",PostalCode:"0001",Unit:"3",Street:null},"Specific village and extra OSM tags");
        check(Places.Display(new(){City="Village"})=="Village"&&Places.Display(new(){Latitude=0,Longitude=0})!=null,
            "Rural and coordinate-only display fallback");
        var a=new Location{Latitude=0,Longitude=179.999m,Country="GE",Region="R",City="A",District="D",Street="X"};
        c.Locations=[a];
        b.Locations=[new(){Latitude=0,Longitude=-179.999m,Country="ge",Region="R",City="A",District="D",Street="Y"},
            new(){Country="GE",Region="R",City="A",District="D",Street="X"},new(){Latitude=0,Longitude=179.999m}];
        var hits=Places.Near(list.Records,c.Id,a,0.23);
        check(hits.Length==2&&hits[0].Km==0&&hits[1].Km is >0.222 and <0.223&&hits.All(x=>x.Client==b),
            "Nearby sites sorted and origin excluded across antimeridian");
        check(Places.Near(list.Records,c.Id,a,0.2).Length==1&&Places.Near(list.Records,c.Id,new(),10).Length==0,
            "Distance boundary and unpinned sites");
        var country=PlaceBranch.Build(list.Records).Children.First();
        var district=country.Children.Single().Children.Single().Children.Single();
        check(country.Members.Count==2&&district.Depth==3&&district.Members.Count==2&&district.Children.Count()==2,
            "Flattening district deduplicates clients across streets");
        b.Locations=[places[0]];
        check(PlaceBranch.Build([b]).Children.Single().Children.Single().Children.Single().Children.Single().Direct.Single().Key==b,
            "Village terminates without made-up street");
    }
}
