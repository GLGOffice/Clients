using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

internal sealed partial class DirectoryForm
{
    // Earlier V1 files used scalar defaults and combined phone/email presets.
    // Keep unparseable values verbatim for review, never silently invent a phone.
    static bool Upgrade(Client c){
        bool changed=false;
        string Label(IEnumerable<Contact> values,string label){
            var candidate=label;
            for(int i=2;values.Any(x=>x.Label.Equals(candidate,StringComparison.OrdinalIgnoreCase));i++)candidate=label+" "+i;
            return candidate;
        }
        void AddPhone(string label,string? person,string value){
            try{c.Phones.Add(new Contact{Label=Label(c.Phones,label),Person=person,Value=Normalize(value,"GE"),IsPrimary=c.Phones.Count==0});}
            catch(Exception){Retain(label+" phone",person,value);}
            changed=true;
        }
        void Retain(string label,string? person,string raw){
            string key=label;
            for(int i=2;c.Metadata.Any(x=>x.Key.Equals(key,StringComparison.OrdinalIgnoreCase));i++)key=label+" "+i;
            c.Metadata.Add(new Fact{Key=key,Value=(person+" "+raw).Trim()});
        }
        if(c.Phone!=null){AddPhone("ძირითადი",null,c.Phone);c.Phone=null;}
        foreach(var contact in c.Contacts){
            AddPhone(contact.Label,contact.Person,contact.Phone);
            if(contact.Email!=null){
                if(Client.ValidEmail(contact.Email))c.Emails.Add(new Contact{Label=Label(c.Emails,contact.Label),IsPrimary=c.Emails.Count==0,Person=contact.Person,Value=contact.Email});
                else Retain(contact.Label+" email",contact.Person,contact.Email);
            }
        }
        c.Contacts.Clear();
        if(c.Address!=null||c.City!=null){
            c.Locations.Add(new Address{Label=Label(c.Locations,"ძირითადი"),City=c.City,Value=c.Address??c.City!,IsPrimary=c.Locations.Count==0});
            c.Address=c.City=null;changed=true;
        }
        foreach(var a in c.Addresses){
            c.Locations.Add(new Address{Label=Label(c.Locations,a.Label),City=a.City,Value=a.Address,IsPrimary=c.Locations.Count==0});
            changed=true;
        }
        c.Addresses.Clear();
        return changed;
    }
    internal void Verify()
    {
        var now=new DateTime(2026,12,27,10,30,0,DateTimeKind.Utc);
        Client Demo(string name,string number,Client? owner=null){
            var row=new Client{Id=Guid.NewGuid(),Name=name,TaxId=number,CreatedUtc=now.AddDays(-42),UpdatedUtc=now,ParentId=owner?.Id,IsTaxPayer=true};
            db.Clients.Records.Add(row);return row;
        }
        foreach(var (label,color) in new[]{("საბითუმო","30,95,159"),("პარტნიორი","22,126,90"),("საცალო","190,92,20"),("ექსპორტი","125,77,168")})
            db.Categories.Records.Add(new(){Id=Guid.NewGuid(),Label=label,Color=color,UpdatedUtc=now});
        var root=Demo("Demo Supply","000000001");root.TradeName="Demo";
        var branch=Demo("თბილისის ფილიალი","000000002",root);
        Demo("საწყობი • თბილისი","000000003",branch);
        Demo("ბათუმის ფილიალი","000000004",root);
        var shop=Demo("Sample Market","000000005");
        Demo("ქუთაისის ფილიალი","000000006",shop);
        root.Links.Add(new Relationship{TargetId=shop.Id,Label="პარტნიორი"});
        root.CategoryIds.AddRange(db.Categories.Records.Take(2).Select(x=>x.Id));
        shop.CategoryIds.Add(db.Categories.Records[2].Id);
        root.Phones.Add(new Contact{Label="ოფისი",Value=Normalize("555123456","GE"),IsPrimary=true,Person="Demo"});
        root.Phones.Add(new Contact{Label="საწყობი",Value="+12025550123",Person="Example"});
        root.Emails.Add(new Contact{Label="ოფისი",Value="office@example.org",IsPrimary=true});
        root.Locations.Add(new Address{Label="ოფისი",Country="საქართველო",City="თბილისი",Value="მაგალითი 1",IsPrimary=true});
        root.Locations.Add(new Address{Label="საწყობი",City="ბათუმი",Country="საქართველო",Value="მაგალითი 2"});
        root.Metadata.Add(new Fact{Key="კოდი",Value="DEMO"});
        branch.Locations.Add(new Address{Label="ოფისი",City="თბილისი",Value="მაგალითი 3",IsPrimary=true});
        var legacy=new Client{Phone="555 12 34 56",City="Test",Address="First"};
        if(!Upgrade(legacy)||legacy.Phones.Single().Value!="+995555123456"||Upgrade(legacy))throw new Exception("Legacy conversion");
        db.Validate();Show();SelectEntity(root);
        for(int i=0;i<mode.Items.Count;i++){
            mode.SelectedIndex=i;Rebuild();tree.ExpandAll();Application.DoEvents();
            if(tree.Nodes.Count==0||tree.SelectedNode?.Tag!=root)throw new Exception("Tree mode "+i);
        }
        for(int i=0;i<level.Items.Count;i++){mode.SelectedIndex=2;level.SelectedIndex=i;Rebuild();}
        if(parent.Items.Contains(branch)||lists[0].Items.Count!=2)throw new Exception("Bad editor binding");
        void Capture(string file){
            tree.ExpandAll();tree.Focus();Application.DoEvents();
            using var image=new Bitmap(Width,Height);DrawToBitmap(image,new Rectangle(Point.Empty,Size));
            image.Save(file,System.Drawing.Imaging.ImageFormat.Png);
        }
        mode.SelectedIndex=0;tree.ExpandAll();Rebuild();
        if(!tree.Nodes[0].IsExpanded||categories.CheckedItems.Count!=2||!tabs.TabPages[0].Text.Contains("(2)"))throw new Exception("Classic bindings");
        search.Text="000000003";if(matches!=1||firstMatch?.Level!=2)throw new Exception("Nested search");
        search.Clear();SelectEntity(root);Locate();if(tree.SelectedNode?.Tag!=root)throw new Exception("Locate");
        mode.SelectedIndex=0;Capture("Clients.png");mode.SelectedIndex=1;tabs.SelectedIndex=2;Capture("Clients-Categories.png");
    }
}
