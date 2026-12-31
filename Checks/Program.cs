using GLGOffice.Clients;
var root=Directory.CreateTempSubdirectory();
void Assert(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
void Reject(Action a,string text){try{a();}catch(Exception){Assert(true,text);return;}throw new Exception(text);}
try
{
    var db=new DirectoryStore();
    var now=DateTime.UtcNow;
    var id=Contract.InitialId(Contract.Identity("001234567","name"));
    db.Clients.Records.Add(new(){Id=id,Name="ტესტი",TaxId="001234567",UpdatedUtc=now});
    var unrelated=Path.Combine(root.FullName,"Prices.xml");File.WriteAllText(unrelated,"unrelated");
    db.Save(root.FullName);
    var other=DirectoryStore.Read(root.FullName);
    Assert(other.Clients.Records.Single().TaxId=="001234567","Preserve leading zero");
    Assert(!File.ReadAllText(Path.Combine(root.FullName,"Clients.xml")).Contains("Price"),"Prices isolated");
    Assert(File.ReadAllText(unrelated)=="unrelated","Unrelated files untouched");
    other.Clients.Records[0].Name="Updated";other.Clients.Records[0].UpdatedUtc=now.AddMinutes(1);
    db.Merge(other);Assert(db.Clients.Records.Single().Name=="Updated","Latest client");
    Reject(()=>DirectoryStore.Parse<ClientList>("<!DOCTYPE x><Clients/>"u8.ToArray()),"Reject DTD");
    db.Clients.Records.Add(db.Clients.Records[0]);Reject(()=>DirectoryStore.Encode(db.Clients),"Reject duplicate GUID");
}
finally{root.Delete(true);}

// Two open editors, followed by an explicit sync decision in favour of older data.
var parallel=Directory.CreateTempSubdirectory();
try
{
    var path=parallel.FullName;
    var now=DateTime.UtcNow;
    var id=Guid.NewGuid();
    var group=Guid.NewGuid();
    var saved=new DirectoryStore();
    saved.Clients.Records.Add(new(){Id=id,Name="Newer",CreatedUtc=now.AddDays(-3),UpdatedUtc=now});
    saved.Categories.Records.Add(new(){Id=group,Label="Newer",UpdatedUtc=now});
    saved.Save(path);
    var editor=DirectoryStore.Read(path);
    var accepted=DirectoryStore.Read(path);
    accepted.Clients.Records.Single().Name="Chosen";
    accepted.Clients.Records.Single().UpdatedUtc=now.AddDays(-1);
    accepted.Categories.Records.Single().Label="Chosen";
    accepted.Categories.Records.Single().UpdatedUtc=now.AddDays(-1);
    var file=Path.Combine(path,"Clients.xml");
    File.WriteAllBytes(file,DirectoryStore.Encode(accepted.Clients));
    File.WriteAllBytes(Path.Combine(path,DirectoryStore.CategoryFile),DirectoryStore.Encode(accepted.Categories));
    editor.Clients.Records.Add(new(){Id=Guid.NewGuid(),Name="Other",UpdatedUtc=now});
    editor.Save(path);
    var latest=DirectoryStore.Read(path);
    Assert(latest.Clients.Records.Count==2&&latest.Clients.Records.Single(c=>c.Id==id).Name=="Chosen"&&latest.Categories.Records.Single().Label=="Chosen",
        "An unrelated save preserves an older client and category chosen in sync");
    editor.Clients.Records.Single(c=>c.Id==id).Name="Draft";
    latest.Clients.Records.Single(c=>c.Id==id).Name="Concurrent";
    latest.Save(path);
    var before=File.ReadAllBytes(file);
    Reject(()=>editor.Save(path),"Reject conflicting changes even with identical timestamps");
    Assert(before.SequenceEqual(File.ReadAllBytes(file))&&editor.Clients.Records.Single(c=>c.Id==id).Name=="Draft",
        "Concurrent save keeps the file and the unsaved draft intact");
    editor=DirectoryStore.Read(path);
    latest.Categories.Records.Single().Label="Other category";
    latest.Save(path);
    editor.Categories.Records.Single().Label="My category";
    Reject(()=>editor.Save(path),"Two writers cannot silently replace a category");
    var stale=DirectoryStore.Read(path);
    latest.Clients.Records.RemoveAll(c=>c.Id==id);
    File.WriteAllBytes(file,DirectoryStore.Encode(latest.Clients));
    stale.Save(path);
    Assert(!DirectoryStore.Read(path).Clients.Records.Any(c=>c.Id==id),"An unchanged missing record stays removed");
}
finally{parallel.Delete(true);}

var sample=new ClientList{Records=[new Client{Id=Guid.NewGuid(),UpdatedUtc=DateTime.UtcNow,Name="Test",
    Addresses=[new(){Label="Office",City="A",Address="1"},new(){Label="Depot",City="B",Address="2"}],
    Contacts=[new(){Label="Sales",Person="A",Phone="01"},new(){Label="Shipping",Person="B",Phone="02"}]}]};
var parsed=DirectoryStore.Parse<ClientList>(DirectoryStore.Encode(sample)).Records.Single();
Assert(parsed.Contacts[1].Phone=="02"&&parsed.Addresses[1].Address=="2","V1 presets");
sample.Records[0].Contacts[1].Label=" sales ";
Reject(()=>DirectoryStore.Encode(sample),"Duplicate preset");
var catalog=new DirectoryStore();
var cat=new Category{Id=Guid.NewGuid(),Color="0,128,255",Label="Test",UpdatedUtc=DateTime.UtcNow};
catalog.Categories.Records.Add(cat);
Client? previous=null;
for(int i=0;i<100;i++){
    previous=new Client{Id=Guid.NewGuid(),Name="Branch "+i,TaxId=i.ToString("000000000"),UpdatedUtc=DateTime.UtcNow,ParentId=previous?.Id};
    catalog.Clients.Records.Add(previous);
}
var leaf=previous!;
leaf.IsTaxPayer=true;leaf.CategoryIds.Add(cat.Id);
leaf.Emails.Add(new(){IsPrimary=true,Value="office@example.org",Label="Work"});
leaf.Phones.Add(new(){IsPrimary=true,Value="+995555123456",Label="Office"});
leaf.Locations.Add(new(){IsPrimary=true,Value="Example",City="თბილისი",Label="Main",Latitude=41.7m,Longitude=44.8m});
leaf.Links.Add(new(){TargetId=catalog.Clients.Records[0].Id,Label="Supplier"});
leaf.Metadata.Add(new(){Key="code",Value="01"});
var folder=Directory.CreateTempSubdirectory();
try{
    catalog.Save(folder.FullName);
    var saved=DirectoryStore.Read(folder.FullName);
    var copy=saved.Clients.Records.Single(x=>x.Id==leaf.Id);
    Assert(copy.Locations.Single().Longitude==44.8m&&copy.CategoryIds.Single()==cat.Id&&saved.Clients.Records.Count==100&&copy.IsTaxPayer==true,"Hierarchy and contacts round trip");
    Assert(!File.ReadAllText(Path.Combine(folder.FullName,"Clients.xml")).Contains("0,128,255"),"Category file isolated");
    var first=catalog.Clients.Records.Single(x=>x.ParentId==null);
    first.ParentId=leaf.Id;Reject(catalog.Validate,"Cycle");first.ParentId=null;
    first.ParentId=Guid.NewGuid();Reject(catalog.Validate,"Orphan parent");first.ParentId=null;
    leaf.Links[0].TargetId=Guid.NewGuid();Reject(catalog.Validate,"Broken link");leaf.Links[0].TargetId=first.Id;
    leaf.CategoryIds.Add(Guid.NewGuid());Reject(catalog.Validate,"Missing category");leaf.CategoryIds.RemoveAt(1);
    cat.Color="0,256,1";Reject(catalog.Validate,"RGB out of range");cat.Color="0,0,0";
    leaf.Phones[0].Value="555 123";Reject(catalog.Validate,"Unnormalized phone");leaf.Phones[0].Value="+12025550123";
    leaf.Emails[0].Value="not-an-email";Reject(catalog.Validate,"Email");leaf.Emails[0].Value="a@example.org";
    leaf.Locations[0].Latitude=91;Reject(catalog.Validate,"Coordinate");leaf.Locations[0].Latitude=45;
    leaf.Phones.Add(new(){IsPrimary=true,Value="+12025550124",Label="Second"});Reject(catalog.Validate,"Multiple primaries");
    leaf.Phones[1].IsPrimary=false;catalog.Validate();
}
finally{folder.Delete(true);}
PlaceChecks.Run(Assert,Reject);
await TaxpayerChecks.Run(Assert);
using var http=new HttpClient(new Fixture());
var rs=new TaxpayerLookup(http);
Assert(await rs.NameAsync("001234567")=="Example","RS name");
Reject(()=>rs.NameAsync("123456789").GetAwaiter().GetResult(),"HTTP 200 error");
using var registry=new RegistrySearch(new RegistryFixture());
var firstPage=await registry.FindAsync("მაგალითი");
Assert(firstPage.Rows.Count==1&&firstPage.HasNext&&firstPage.Rows[0]==new RegistryEntity("001234567","A & B","შპს","აქტიური"),"Registry organization search and HTML decoding");
var secondPage=await registry.GoToAsync(2);
Assert(!secondPage.HasNext&&secondPage.Page==2&&secondPage.Rows.Single().TaxId=="00000000001","Registry paging and eleven-digit IDs");
Assert((await registry.FindAsync("206322102")).Total==0,"Registry no match");
Reject(()=>registry.FindAsync("12345678").GetAwaiter().GetResult(),"Registry incomplete ID");
Reject(()=>registry.FindAsync("broken").GetAwaiter().GetResult(),"Reject unexpected registry response");
using var cancelled=new CancellationTokenSource();
cancelled.Cancel();
try { await registry.FindAsync("example",cancelled.Token);throw new Exception("Cancellation ignored"); }
catch(OperationCanceledException){Assert(true,"Registry cancellation");}

sealed class RegistryFixture:HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string data=Uri.UnescapeDataString(await request.Content!.ReadAsStringAsync(token));
        if(request.Method!=HttpMethod.Post||request.RequestUri?.Host!="enreg.reestri.gov.ge"||
            !data.Contains("m=find_legal_persons"))throw new Exception("Registry form");
        if(data.Contains("s_legal_person_name=broken"))return new(){Content=new StringContent("<html>Unavailable</html>")};
        bool second=data.Contains("p=2"),empty=data.Contains("s_legal_person_idnumber=206322102");
        if(!second&&!empty&&!data.Contains("s_legal_person_name=მაგალითი"))throw new Exception("Expected name search");
        string row=empty?"<td colspan='6'>ჩანაწერები არ მოიძებნა</td>":
            $"<td></td><td><span>{(second?"":"001234567")}</span><br/></td><td>00000000001</td><td>A &amp; B</td><td>შპს</td><td><span>აქტიური</span></td>";
        var html=$"""
            <table class='main_tbl shadow'><thead><tr><th></th><th>საიდენტიფიკაციო კოდი</th><th>პირადი ნომერი</th>
            <th>დასახელება </th><th>სამართლებრივი ფორმა</th><th>სტატუსი</th></tr></thead>
            <tbody><tr>{row}</tr></tbody></table>
            <div><table><tr><td>სულ&nbsp;<strong>{(empty?0:2)}</strong><br/>გვერდი&nbsp;{(second?2:1)}</td></tr></table></div>
            <a onclick='legal_person_paginate(2)'></a>
            """;
        return new(){Content=new StringContent(html)};
    }
}

class Fixture:HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token)
    {
        var body=await req.Content!.ReadAsStringAsync(token);
        return new(){Content=new StringContent(body.Contains("\"IdentCode\":\"001234567\"")?
            """[{"FullName":"Example"}]""":"""{"Status":-1}""")};
    }
}
