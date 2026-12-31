using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

internal sealed partial class DirectoryForm
{
    // Earlier V1 files used scalar defaults and combined phone/email presets.
    // Keep unparseable values verbatim for review, never silently invent a phone.
    static bool Upgrade(Client c){
        bool changed=EntityIcons.Upgrade(c);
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
}
