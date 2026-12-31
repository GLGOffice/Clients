using GLGOffice.Clients;

internal static class EntityIcons
{
    const string LegacyKey="GLGOffice.Clients.Icon";
    internal static readonly (EntityType Type,string Key,string English,string Georgian)[] Options=[
        (EntityType.Auto,"arrow_refresh","Automatic","ავტომატური"),
        (EntityType.Individual,"user","Private individual","ფიზიკური პირი"),
        (EntityType.Company,"building","Company","კომპანია"),
        (EntityType.SmallBusiness,"briefcase","Small business","მცირე ბიზნესი"),
        (EntityType.Government,"bank","Government","სახელმწიფო უწყება"),
        (EntityType.Market,"shop","Market / shop","მარკეტი / მაღაზია"),
        (EntityType.Warehouse,"box","Warehouse","საწყობი"),
        (EntityType.Workshop,"wrench","Workshop","სახელოსნო"),
        (EntityType.Factory,"factory","Factory","ქარხანა"),
        (EntityType.Branch,"house","Branch","ფილიალი"),
        (EntityType.Group,"group","Group","ჯგუფი"),
        (EntityType.Transport,"lorry","Transport","ტრანსპორტი")];
    internal static readonly string[] Keys=Options.Skip(1).Select(x=>x.Key).ToArray();
    internal static string For(Client client)=>Options.Single(x=>x.Type==client.EffectiveType()).Key;
    internal static bool Upgrade(Client client)
    {
        var old=client.Metadata.Find(f=>f.Key.Trim().Equals(LegacyKey,StringComparison.OrdinalIgnoreCase));
        if(old==null || old.Value is not ("building" or "user" or "house" or "group"))return false;
        if(client.EntityType==EntityType.Auto)client.EntityType=Options.Single(x=>x.Key==old.Value).Type;
        client.Metadata.Remove(old);
        return true;
    }
}

internal sealed partial class DirectoryForm
{
    PictureBox entityIcon=null!;
    void ProfileChanged(Client target)
    {
        target.UpdatedUtc=DateTime.UtcNow;
        if(!drafts.Contains(target.Id)){changes=true;pendingClients.Add(target.Id);}
        if(current==target)SelectEntity(target);
        Rebuild();
        if(browser.Visible)browser.Bind(db,target.Id,false);
    }
    ToolStripMenuItem IconChoices()
    {
        var menu=new ToolStripMenuItem(L.EntityKind,Art.Icon("building"));
        foreach(var option in EntityIcons.Options){
            var item=new ToolStripMenuItem(L.English?option.English:option.Georgian,Art.Icon(option.Key)){Tag=option.Type};
            item.Click+=(_,_)=>Run(()=>{
                if(CommandClient is not {} target||target.EntityType==option.Type)return;
                target.EntityType=option.Type;
                ProfileChanged(target);
            });
            menu.DropDownItems.Add(item);
        }
        menu.DropDownOpening+=(_,_)=>{
            var target=CommandClient;
            foreach(ToolStripMenuItem item in menu.DropDownItems){
                item.Enabled=target!=null;
                item.Checked=target!=null&&Equals(item.Tag,target.EntityType);
            }
        };
        return menu;
    }
    ToolStripItem[] ProfileCommands(ToolStripItemCollection items)
    {
        ToolStripItem[] commands=[
            IconChoices(),
            new ToolStripMenuItem(L.Logo+"…",Art.Icon("picture"),(_,_)=>Run(EditLogo)),
            new ToolStripMenuItem(L.Nearby+"…",Art.Icon("map"),(_,_)=>Run(()=>ExploreNearby(null)))
        ];
        items.AddRange(commands);
        return commands;
    }
}
