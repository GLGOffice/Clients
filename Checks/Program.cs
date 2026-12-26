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
    db.Prices.Records.Add(new(){ClientId=id,ProductKey="sku:001",Amount=3.20m,UpdatedUtc=now});
    db.Save(root.FullName);
    var other=DirectoryStore.Read(root.FullName);
    Assert(other.Clients.Records.Single().TaxId=="001234567","Preserve leading zero");
    Assert(!File.ReadAllText(Path.Combine(root.FullName,"Clients.xml")).Contains("Price"),"Prices isolated");
    other.Prices.Records[0].Amount=0;other.Prices.Records[0].UpdatedUtc=now.AddMinutes(1);
    db.Merge(other);Assert(db.Prices.Records.Single().Amount==0,"Newest price wins");
    db.Prices.Records.Add(db.Prices.Records[0]);Reject(db.Validate,"Duplicate price");db.Prices.Records.RemoveAt(1);
    db.Prices.Records[0].Amount=1.111m;Reject(db.Validate,"Reject excess precision");
    db.Prices.Records[0].Amount=-1;Reject(db.Validate,"Reject negative");
    db.Prices.Records[0].Amount=2;db.Prices.Records[0].ClientId=Guid.NewGuid();Reject(db.Validate,"Reject orphan");
    Reject(()=>DirectoryStore.Parse<ClientList>("<!DOCTYPE x><Clients/>"u8.ToArray()),"Reject DTD");
    db.Clients.Records.Add(db.Clients.Records[0]);Reject(()=>DirectoryStore.Encode(db.Clients),"Reject duplicate GUID");
}
finally{root.Delete(true);}

var sample=new ClientList{Records=[new Client{Id=Guid.NewGuid(),UpdatedUtc=DateTime.UtcNow,Name="Test",
    Addresses=[new(){Label="Office",City="A",Address="1"},new(){Label="Depot",City="B",Address="2"}],
    Contacts=[new(){Label="Sales",Person="A",Phone="01"},new(){Label="Shipping",Person="B",Phone="02"}]}]};
var parsed=DirectoryStore.Parse<ClientList>(DirectoryStore.Encode(sample)).Records.Single();
Assert(parsed.Contacts[1].Phone=="02"&&parsed.Addresses[1].Address=="2","V1 presets");
sample.Records[0].Contacts[1].Label=" sales ";
Reject(()=>DirectoryStore.Encode(sample),"Duplicate preset");
using var http=new HttpClient(new Fixture());
var rs=new TaxpayerLookup(http);
Assert(await rs.NameAsync("001234567")=="Example","RS name");
Reject(()=>rs.NameAsync("123456789").GetAwaiter().GetResult(),"HTTP 200 error");
class Fixture:HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token)
    {
        var body=await req.Content!.ReadAsStringAsync(token);
        return new(){Content=new StringContent(body.Contains("\"IdentCode\":\"001234567\"")?
            """[{"FullName":"Example"}]""":"""{"Status":-1}""")};
    }
}
