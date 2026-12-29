using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

internal sealed partial class DirectoryForm
{
    TreeNode? firstMatch;
    readonly Dictionary<(int,int),HashSet<string>> expanded=new();
    (int,int)? previous;
    static IEnumerable<TreeNode> Branches(TreeNodeCollection nodes){
        foreach(TreeNode node in nodes){
            if(node.Nodes.Count==0)continue;
            yield return node;
            foreach(var child in Branches(node.Nodes))yield return child;
        }
    }

    void Rebuild(bool filtering=false)
    {
        if(loading)return;
        loading=true;
        tree.BeginUpdate();
        try{
            int view=mode.SelectedIndex;
            level.Visible=view==2;
            if(previous is {} last)
                expanded[last]=Branches(tree.Nodes).Where(n=>n.IsExpanded).Select(n=>n.Name).ToHashSet();
            var old=tree.SelectedNode;
            string? selectedGroup=old?.Parent?.Name;
            string? selectedSection=(old as SectionNode)?.Name;
            firstMatch=null;
            tree.Nodes.Clear();
            string term=search.Text.Trim();
            string digits=term.All(x=>char.IsAsciiDigit(x)||"+-() ".Contains(x))?new string(term.Where(char.IsAsciiDigit).ToArray()):"";
            var all=db.Clients.Records.OrderBy(x=>x.Name).ToList();
            var byId=all.ToDictionary(c=>c.Id);
            var formatted=new Dictionary<string,string>();
            var tags=db.Categories.Records.ToDictionary(x=>x.Id);
            tree.SetTags(tags);
            DirectoryRow Row(Client c)=>new(c,c.CategoryIds.Where(tags.ContainsKey).Select(id=>tags[id]).ToArray(),
                "","",c.Phones.Find(p=>p.IsPrimary),c.Emails.Find(x=>x.IsPrimary),c.Locations.Find(x=>x.IsPrimary));
            Dictionary<Guid,DirectoryRow> results=term.Length==0?[]:all.Select(c=>DirectoryPresenter.Match(Row(c),FindField.All,term,digits))
                .OfType<DirectoryRow>().ToDictionary(row=>row.Client.Id);
            var visible=term.Length==0?all:all.Where(c=>results.ContainsKey(c.Id)).ToList();
            var matching=visible.Select(c=>c.Id).ToHashSet();
            // An edit can invalidate the current search. Keep the edited client on screen.
            if(!filtering&&current!=null&&term.Length>0&&!matching.Contains(current.Id)){
                search.Clear();term="";visible=all;matching=byId.Keys.ToHashSet();
            }
            tree.Filter(term.Length>0);
            resultOptions.Visible=tree.Filtering;
            matches=visible.Count;
            var keyMode=(view,view==2?level.SelectedIndex:0);
            previous=term.Length==0?keyMode:null;
            var groups=new Dictionary<string,SectionNode>();
            TreeNode? focus=null;
            SectionNode Group(string? value,string icon,Category? category=null){
                string key=$"{view}:"+(category?.Id.ToString()??value?.Trim()??"");
                if(!groups.TryGetValue(key,out var group)){
                    string label=string.IsNullOrWhiteSpace(value)?L.Unspecified:value;
                    group=new SectionNode(key,label,icon,category);
                    groups.Add(key,group);
                    if(selectedSection==key&&current==null&&!filtering)focus=group;
                }
                return group;
            }
            ClientNode Node(Client c,TreeNode? parentNode=null,bool related=false){
                var row=tree.Filtering&&results.TryGetValue(c.Id,out var result)?result:Row(c);
                var address=row.Address;
                var phone=row.Phone?.Value;
                if(phone!=null&&!formatted.ContainsKey(phone))formatted.Add(phone,PhoneText(phone));
                var node=new ClientNode(c,phone==null?"":formatted[phone],address?.City??c.City??"",
                    row.Email?.Value??"",address?.Value??c.Address??""){Match=row.MatchedField,MatchedText=row.Match};
                node.Badges=row.Categories;
                if(!tree.Filtering)node.ToolTipText=c.ToString()+(c.Archived?L.ArchiveSuffix:"");
                else if(node.Badges.Length>0)node.ToolTipText+=Environment.NewLine+string.Join(", ",node.Badges.Select(b=>b.Label));
                if(!related&&matching.Contains(c.Id)){
                    firstMatch??=node;
                    if(current==c&&(focus==null||selectedGroup==parentNode?.Name))focus=node;
                }
                parentNode?.Nodes.Add(node);
                return node;
            }
            if(view==0){
                var include=new HashSet<Guid>(matching);
                foreach(var c in visible)
                    for(var id=c.ParentId;id.HasValue&&include.Add(id.Value);id=byId[id.Value].ParentId){}
                var nodes=all.Where(x=>include.Contains(x.Id)).ToDictionary(x=>x.Id,c=>Node(c));
                foreach(var c in all.Where(c=>nodes.ContainsKey(c.Id)))
                    (c.ParentId is Guid p?nodes[p].Nodes:tree.Nodes).Add(nodes[c.Id]);
            }
            else {
                var categoriesById=tags;
                foreach(var c in visible){
                    switch(view){
                        case 1:
                            if(c.CategoryIds.Count==0)Node(c,Group(null,"tag"));
                            foreach(var id in c.CategoryIds){
                                var cat=categoriesById[id];
                                Node(c,Group(cat.Label,"tag",cat));
                            }
                            break;
                        case 2:
                            string? Part(Address a)=>level.SelectedIndex switch{0=>a.Country,1=>a.Region,2=>a.City,3=>a.District,_=>a.Street};
                            foreach(var place in c.Locations.Select(Part).Select(x=>x?.Trim()).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct().DefaultIfEmpty(level.SelectedIndex==2?c.City:null))
                                Node(c,Group(place,"map"));
                            break;
                        case 3:case 4:
                            var day=(view==3?c.CreatedUtc:c.UpdatedUtc).ToLocalTime();
                            Node(c,Group(day.ToString("dd.MM.yyyy"),view==3?"page_white_add":"pencil"));
                            break;
                        case 6:
                            if(c.Links.Count==0)Node(c,Group(null,"link"));
                            foreach(var links in c.Links.GroupBy(x=>x.Label)){
                                var source=Node(c,Group(links.Key,"link"));
                                foreach(var link in links)Node(byId[link.TargetId],source,true);
                            }
                            break;
                        default:tree.Nodes.Add(Node(c));break;
                    }
                }
                var ordered=view is 3 or 4
                    ? groups.Values.OrderByDescending(n=>DateTime.ParseExact(n.Label,"dd.MM.yyyy",System.Globalization.CultureInfo.InvariantCulture))
                    : groups.Values.OrderBy(n=>n.Name.EndsWith(':')).ThenBy(n=>n.Label);
                foreach(var n in ordered){
                    n.Text+=$"  ({n.Nodes.Count})";
                    tree.Nodes.Add(n);
                }
            }
            if(term!="")tree.ExpandAll();
            else if(expanded.TryGetValue(keyMode,out var open)){
                foreach(var n in Branches(tree.Nodes))if(open.Contains(n.Name))n.Expand();
            }else foreach(TreeNode n in tree.Nodes)n.Expand();
            // Enter should follow display order, including groups sorted after population.
            if(visible.Count>0) {
                TreeNode? cursor=tree.Nodes[0];
                while(cursor!=null){
                    if(cursor is ClientNode client&&matching.Contains(client.Record.Id)){firstMatch=client;break;}
                    if(cursor.FirstNode!=null){cursor=cursor.FirstNode;continue;}
                    while(cursor!=null&&cursor.NextNode==null)cursor=cursor.Parent;
                    cursor=cursor?.NextNode;
                }
            }
            focus??=firstMatch;
            tree.SelectedNode=focus;
            focus?.EnsureVisible();
            if(focus?.Parent is SectionNode group && tree.TopNode==focus && group.FirstNode==focus)
                tree.TopNode=group;
        }finally{tree.EndUpdate();loading=false;Info();}
        Visit(tree.SelectedNode);
        contactPane.Bind(tree.Filtering?current:null,current==null?0:db.Clients.Records.Count(x=>x.ParentId==current.Id));
    }
    void SelectEntity(Client? c)
    {
        bool sameRecord=current!=null&&c!=null&&current.Id==c.Id;
        request?.Cancel();loading=true;current=c;
        try{
            editor.Visible=c!=null;overview.Visible=empty.Visible=false;
            editor.Enabled=rs.Enabled=c!=null;
            Caption();
            legal.Text=c?.Name;trade.Text=c?.TradeName;vat.Text=c?.TaxId;
            archived.Checked=c?.Archived==true;tax.SelectedIndex=c?.IsTaxPayer switch{true=>1,false=>2,_=>0};
            goParent.Enabled=c?.ParentId!=null;
            parent.BeginUpdate();categories.BeginUpdate();
            parent.Items.Clear();parent.Items.Add("—");categories.Items.Clear();categories.SmallImageList!.Images.Clear();
            if(c!=null){
                var children=db.Clients.Records.Where(x=>x.ParentId.HasValue).ToLookup(x=>x.ParentId!.Value);
                var skip=new HashSet<Guid>();var pending=new Stack<Guid>();pending.Push(c.Id);
                while(pending.TryPop(out var id))if(skip.Add(id))foreach(var child in children[id])pending.Push(child.Id);
                foreach(var x in db.Clients.Records.Where(x=>!skip.Contains(x.Id)).OrderBy(x=>x.Name))parent.Items.Add(x);
                parent.SelectedItem=(object?)db.Clients.Records.Find(x=>x.Id==c.ParentId)??"—";
                foreach(var cat in db.Categories.Records.OrderBy(x=>x.Label))AddCategory(cat,c.CategoryIds.Contains(cat.Id));
            }
            FillLists();
            EditIdentity(c!=null&&(drafts.Contains(c.Id)||sameRecord&&identityEditor.Visible),false);
        }finally{parent.EndUpdate();categories.EndUpdate();loading=false;Info();}
    }
    void EditCategory(Category? category)
    {
        if(folder==null)Open();if(folder==null)return;
        using var dialog=new EntryDialog(category==null?L.NewCategoryLabel:L.EditCategory,"tag",L.SharedCategories);
        var label=dialog.Field(L.NameLabel,category?.Label);
        var color=new Button{Height=29,BackColor=category==null?Color.SteelBlue:Art.ColorOf(category)};
        void Swatch(){
            var c=color.BackColor;
            dialog.PreviewTag(c);
            color.ForeColor=(299*c.R+587*c.G+114*c.B)>140000?Color.Black:Color.White;
            color.Text=(L.English ? $"{c.R}, {c.G}, {c.B}     •     Choose color…" : $"{c.R}, {c.G}, {c.B}     •     ფერის არჩევა…");
        }
        Swatch();
        color.Click+=(_,_)=>{using var pick=new ColorDialog{Color=color.BackColor,FullOpen=true};if(pick.ShowDialog(dialog)==DialogResult.OK)color.BackColor=pick.Color;Swatch();};
        dialog.Row("RGB",color);
        if(!dialog.Accept(this,()=>{
            if(string.IsNullOrWhiteSpace(label.Text)||db.Categories.Records.Any(x=>x!=category&&x.Label.Equals(label.Text.Trim(),StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException(L.EnterAUniqueName);
        }))return;
        if(category==null){
            category=new Category{Id=Guid.NewGuid()};db.Categories.Records.Add(category);
        }
        category.Label=label.Text.Trim();category.Color=$"{color.BackColor.R},{color.BackColor.G},{color.BackColor.B}";
        category.UpdatedUtc=DateTime.UtcNow;changes=true;SelectEntity(current);Rebuild();
        if(browser.Visible)browser.Bind(db,browser.Selected?.Client.Id,false);
    }
    DecisionDialog PreviewName(string id,string original,string found)=>new("RS.ge",L.UseTheNameFoundOnRSGe,
        (L.English ? $"VAT ID   {id}" : $"ს/კ   {id}")+Environment.NewLine+L.CurrentPrefix+original+Environment.NewLine+"RS.ge   "+found,L.Apply,"magnifier");

    CancellationTokenSource? request;
    Func<string,CancellationToken,Task<string>> lookupName=new TaxpayerLookup().NameAsync;
    async void Lookup(object? sender,EventArgs e)
    {
        if(request!=null){request.Cancel();return;}
        var original=current;if(original==null)return;
        using var cancel=request=new();Luna.LookupState(rs,true,cancelIcon,lookupTips);
        string id=vat.Text,before=legal.Text;
        try{
            var name=await lookupName(id,cancel.Token);
            if(!IsDisposed&&!cancel.IsCancellationRequested&&current==original&&id==vat.Text&&before==legal.Text){
                using var preview=PreviewName(id,before,name);
                if(preview.ShowDialog(this)==DialogResult.Yes){legal.Text=name;Rebuild();}
            }
        }catch(Exception ex){if(!IsDisposed&&!cancel.IsCancellationRequested)MessageBox.Show(this,ex.Message);}
        finally{request=null;if(!IsDisposed)Luna.LookupState(rs,false,lookupIcon,lookupTips);}
    }
}
