using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

// Only the editor buffer changes until the whole value passes validation.
// Address components and targets are intentionally edited together in their dialogs.
internal sealed record InlineField(string Title,string Original,Action<string> Apply)
{
    static string Required(string text)=>text.Length>0?text:throw new InvalidDataException("შეავსეთ ველი.");
    static string? Optional(string text)=>text.Length==0?null:text;
    internal static InlineField Name(Client c)=>new("დასახელება",c.Name,text=>c.Name=Required(text));
    internal static InlineField Brand(Client c)=>new("ბრენდი",c.TradeName??"",text=>c.TradeName=Optional(text));
    internal static InlineField Id(Client c,IEnumerable<Client> records)=>new("ს/კ",c.TaxId??"",text=>{
        if(records.Any(item=>item!=c&&string.Equals(item.TaxId?.Trim(),text,StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("ს/კ მეორდება.");
        c.TaxId=Required(text);
    });
    internal static bool CanEdit(object target,int column)=>target switch{
        Address or Relationship=>column==0,
        Contact=>column is 0 or 1 or 2,
        Fact=>column is 0 or 1,
        _=>false
    };
    internal static InlineField? From(Client client,object target,int column)
    {
        if(!CanEdit(target,column))return null;
        void Unique(string text,IEnumerable<string> others){
            Required(text);
            if(others.Any(s=>s.Trim().Equals(text,StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("ნიშნული მეორდება.");
        }
        if(target is Fact fact){
            if(column==0)return new("ველი",fact.Key,text=>{
                Unique(text,client.Metadata.Where(x=>x!=fact).Select(x=>x.Key));
                fact.Key=text;
            });
            if(column==1)return new("მნიშვნელობა",fact.Value,text=>fact.Value=Required(text));
        }
        if(target is Relationship link&&column==0)return new("კავშირი",link.Label,text=>{
            Unique(text,client.Links.Where(x=>x!=link&&x.TargetId==link.TargetId).Select(x=>x.Label));
            link.Label=text;
        });
        if(target is not Contact entry)return null;
        bool phone=client.Phones.Contains(entry);
        if(column==0)return new("ნიშნული",entry.Label,text=>{
            IEnumerable<Contact> group=entry is Address?client.Locations:phone?client.Phones:client.Emails;
            Unique(text,group.Where(x=>x!=entry).Select(x=>x.Label));
            entry.Label=text;
        });
        if(entry is Address)return null;
        if(column==2)return new("პირი",entry.Person??"",text=>entry.Person=Optional(text));
        if(column!=1)return null;
        if(phone)return new("ტელეფონი",DirectoryForm.PhoneText(entry.Value),text=>{
            entry.Value=DirectoryForm.Normalize(Required(text),DirectoryForm.PhoneCountry(entry.Value));
        });
        return new("ელფოსტა",entry.Value,text=>{
            if(!Client.ValidEmail(text))throw new InvalidDataException("არასწორი ელფოსტა.");
            entry.Value=text;
        });
    }
}
