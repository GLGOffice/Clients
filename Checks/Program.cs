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
