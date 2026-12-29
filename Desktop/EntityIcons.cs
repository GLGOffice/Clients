using GLGOffice.Clients;

internal static class EntityIcons
{
    // Metadata is part of Clients V1. An absent key always means automatic.
    const string Key="GLGOffice.Clients.Icon";
    internal static readonly string[] Keys=["","building","user","house","group"];
    static Fact? Setting(Client client)=>client.Metadata.Find(f=>f.Key.Trim().Equals(Key,StringComparison.OrdinalIgnoreCase));
    internal static string Choice(Client client)=>Setting(client)?.Value is {} value&&Keys.Contains(value)?value:"";
    internal static string For(Client client)
    {
        var choice=Choice(client);
        if(choice!="")return choice;
        if(client.TaxId?.Trim() is {Length:11} id&&id.All(char.IsAsciiDigit))return "user";
        return client.ParentId.HasValue?"house":"building";
    }
    internal static void Choose(Client client,string key)
    {
        if(Setting(client) is {} old)client.Metadata.Remove(old);
        if(key!="")client.Metadata.Add(new Fact{Key=Key,Value=key});
    }
}

internal sealed partial class DirectoryForm
{
    PictureBox entityIcon=null!;
    ToolStripMenuItem IconChoices()
    {
        var menu=new ToolStripMenuItem(L.English?"Entity icon":"სუბიექტის ხატულა",Art.Icon("building"));
        string[] titles=L.English?["Automatic","Organization","Person","Branch","Group"]:
            ["ავტომატური","ორგანიზაცია","ფიზიკური პირი","ფილიალი","ჯგუფი"];
        foreach(string key in EntityIcons.Keys){
            var item=new ToolStripMenuItem(titles[menu.DropDownItems.Count],Art.Icon(key==""?"arrow_refresh":key)){Tag=key};
            item.Click+=(_,_)=>Run(()=>{
                if(CommandClient is not {} target||EntityIcons.Choice(target)==key)return;
                EntityIcons.Choose(target,key);
                target.UpdatedUtc=DateTime.UtcNow;
                if(!drafts.Contains(target.Id)){changes=true;pendingClients.Add(target.Id);}
                if(current==target)SelectEntity(target);
                Rebuild();
                if(browser.Visible)browser.Bind(db,target.Id,false);
            });
            menu.DropDownItems.Add(item);
        }
        menu.DropDownOpening+=(_,_)=>{
            var target=CommandClient;
            foreach(ToolStripMenuItem item in menu.DropDownItems){
                item.Enabled=target!=null;
                item.Checked=target!=null&&Equals(item.Tag,EntityIcons.Choice(target));
            }
        };
        return menu;
    }
}
