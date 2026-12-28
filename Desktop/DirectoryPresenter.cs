using GLGOffice.Clients;
using System.Globalization;

// A row is a view of one client, never an extra record per phone, tag or address.
internal enum FindField { All, Name, TaxId, Phone, Email, Address, Person, Category, Metadata }
internal sealed record DirectoryRow(Client Client,Category[] Categories,string Parent,string Initial,
    Contact? Phone,Contact? Email,Location? Address,string Match="",FindField? MatchedField=null)
{
    internal string City=>Address?.City??Client.City??"";
    internal string Number=>Phone==null?"":DirectoryForm.PhoneText(Phone.Value);
    internal string[] Cells=>[string.IsNullOrWhiteSpace(Client.Name)?"ახალი კლიენტი":Client.Name,Client.TaxId??"",
        City,Number,Email?.Value??""];
}
internal sealed record DirectoryScope(string Key,string Label,string Icon,int Count,Category? Tag=null);
internal sealed record DirectoryResults(DirectoryRow[] Rows,string[] Initials,string Letter);

internal sealed class DirectoryPresenter
{
    static readonly StringComparer Georgian=StringComparer.Create(CultureInfo.GetCultureInfo("ka-GE"),true);
    readonly List<DirectoryRow> rows=[];
    readonly Dictionary<string,HashSet<Guid>> membership=new(StringComparer.OrdinalIgnoreCase);
    internal readonly List<DirectoryScope> Groups=[];
    internal static readonly string[] Headings=["კლიენტი","ს/კ","ქალაქი","ტელეფონი","ელფოსტა"];
    internal static readonly string[] Fields=["ყველა ველი","სახელი / ბრენდი","ს/კ","ტელეფონი","ელფოსტა","მისამართი","პირი","კატეგორია","მონაცემები"];
    internal static string Initial(string name)
    {
        name=name.TrimStart();
        if(name.Length==0||!char.IsLetter(name[0]))return "#";
        // Keep Georgian initials in Mkhedruli so they match the directory text.
        char c=char.ToLowerInvariant(name[0]);
        return (c is >= '\u10D0' and <= '\u10FF'?c:char.ToUpperInvariant(c)).ToString();
    }
    internal void Bind(DirectoryStore db)
    {
        rows.Clear();Groups.Clear();membership.Clear();
        var tags=db.Categories.Records.ToDictionary(t=>t.Id);
        var clients=db.Clients.Records.ToDictionary(c=>c.Id);
        var places=new SortedSet<string>(Georgian);
        void AddTo(string key,Guid id){
            if(!membership.TryGetValue(key,out var set))membership[key]=set=[];
            set.Add(id);
        }
        foreach(var client in clients.Values){
            var categories=client.CategoryIds.Where(tags.ContainsKey).Select(id=>tags[id]).OrderBy(t=>t.Label,Georgian).ToArray();
            string owner=client.ParentId is Guid id&&clients.TryGetValue(id,out var p)?p.Name:"";
            rows.Add(new(client,categories,owner,Initial(client.Name),client.Phones.Find(x=>x.IsPrimary),
                client.Emails.Find(x=>x.IsPrimary),client.Locations.Find(x=>x.IsPrimary)));
            AddTo("all",client.Id);
            AddTo(client.Archived?"archive":"active",client.Id);
            AddTo(client.ParentId.HasValue?"branch":"root",client.Id);
            if(client.Phones.Count==0&&client.Emails.Count==0)AddTo("missing",client.Id);
            if(categories.Length==0)AddTo("untagged",client.Id);
            else AddTo("tagged",client.Id);
            foreach(var tag in categories)AddTo("tag/"+tag.Id,client.Id);
            foreach(var place in client.Locations.Select(a=>a.City).Append(client.City)){
                if(string.IsNullOrWhiteSpace(place))continue;
                AddTo("located",client.Id);places.Add(place.Trim());AddTo("city/"+place.Trim(),client.Id);
            }
        }
        void Group(string key,string label,string icon,Category? tag=null)=>
            Groups.Add(new(key,label,icon,membership.GetValueOrDefault(key)?.Count??0,tag));
        Group("all","ყველა კლიენტი","group");
        Group("active","აქტიური","accept");
        Group("archive","არქივი","book_open");
        Group("root","მთავარი კლიენტები","building");
        Group("branch","ქვეკლიენტები","user");
        Group("missing","უკონტაქტო","bullet_error");
        Group("tagged","კატეგორიები","tag_red");
        Group("located","ქალაქები","map");
        foreach(var tag in tags.Values.OrderBy(t=>t.Label,Georgian))Group("tag/"+tag.Id,tag.Label,"tag_red",tag);
        Group("untagged","კატეგორიის გარეშე","tag");
        foreach(var city in places)Group("city/"+city,city,"map");
    }

    internal DirectoryResults Find(string group,FindField field,string text,string letter,int sort,bool reverse)
    {
        string term=text.Trim();
        string digits=term.All(c=>char.IsAsciiDigit(c)||char.IsWhiteSpace(c)||"+-().".Contains(c))?
            string.Concat(term.Where(char.IsAsciiDigit)):"";
        var found=new List<DirectoryRow>();
        if(membership.TryGetValue(group,out var ids)){
            foreach(var row in rows){
                if(!ids.Contains(row.Client.Id))continue;
                var selected=row;
                if(group.StartsWith("city/",StringComparison.Ordinal)){
                    var location=row.Client.Locations.FirstOrDefault(x=>string.Equals(x.City?.Trim(),group[5..],StringComparison.OrdinalIgnoreCase));
                    if(location!=null)selected=row with{Address=location};
                }
                if(term=="")found.Add(selected);
                else if(Match(selected,field,term,digits) is {} match)found.Add(match);
            }
        }
        string[] initials=found.Select(x=>x.Initial).Distinct().OrderBy(x=>x,Georgian).ToArray();
        var subset=found.Where(x=>letter==""||x.Initial==letter);
        string Value(DirectoryRow item)=>sort switch{
            1=>item.Client.TaxId??"",2=>item.City,3=>item.Phone?.Value??"",4=>item.Email?.Value??"",_=>item.Client.Name
        };
        var sorted=subset.OrderBy(x=>Value(x).Length==0);
        var ordered=reverse?sorted.ThenByDescending(Value,Georgian):sorted.ThenBy(Value,Georgian);
        return new(ordered.ThenBy(x=>x.Client.Name,Georgian).ThenBy(x=>x.Client.Id).ToArray(),initials,letter);
    }

    // Show the actual match even when it is a non-primary contact.
    static DirectoryRow? Match(DirectoryRow row,FindField field,string term,string digits)
    {
        var c=row.Client;
        bool Has(string? value)=>value?.Contains(term,StringComparison.OrdinalIgnoreCase)==true;
        bool Look(FindField f)=>field==FindField.All||field==f;
        if(Look(FindField.Name)&&(Has(c.Name)||Has(c.TradeName)))return row;
        if(Look(FindField.TaxId)&&Has(c.TaxId))return row with{MatchedField=FindField.TaxId};
        if(Look(FindField.Phone)&&c.Phones.Find(p=>Has(p.Value)||(digits.Length>0&&p.Value.Contains(digits,StringComparison.Ordinal))) is {} phone)
            return row with{Phone=phone,MatchedField=FindField.Phone,Match="ტელეფონი · "+phone.Label};
        if(Look(FindField.Email)&&c.Emails.Find(p=>Has(p.Value)) is {} email)
            return row with{Email=email,MatchedField=FindField.Email,Match="ელფოსტა · "+email.Label};
        if(Look(FindField.Address)){
            if(c.Locations.Find(x=>Has(x.Value)||Has(x.City)||Has(x.Street)||Has(x.Region)||Has(x.District)||
                Has(x.Country)||Has(x.PostalCode)||Has(x.Building)||Has(x.Unit)) is {} address)
                return row with{Address=address,MatchedField=FindField.Address,Match="მისამართი · "+address.Label};
            if(Has(c.City)||Has(c.Address))return row;
        }
        if(Look(FindField.Person)){
            var person=c.Phones.Concat(c.Emails).Concat(c.Locations).FirstOrDefault(x=>Has(x.Person));
            if(person!=null){
                string match="პირი · "+person.Person;
                if(person is Location location)return row with{Address=location,MatchedField=FindField.Address,Match=match};
                return c.Phones.Contains(person)?row with{Phone=person,MatchedField=FindField.Phone,Match=match}:row with{Email=person,MatchedField=FindField.Email,Match=match};
            }
        }
        if(Look(FindField.Category)&&row.Categories.Any(t=>Has(t.Label)))return row;
        if(Look(FindField.Metadata)&&c.Metadata.Find(x=>Has(x.Key)||Has(x.Value)) is {} fact)
            return row with{Match=fact.Key+" · "+fact.Value};
        return null;
    }
}
