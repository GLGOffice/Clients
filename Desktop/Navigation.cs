using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;

internal sealed partial class DirectoryForm
{
    void Rebuild()
    {
        loading=true;tree.BeginUpdate();
        try{
            level.Visible=mode.SelectedIndex==2;
            tree.Nodes.Clear();
            string term=search.Text.Trim();
            var all=db.Clients.Records.OrderBy(x=>x.Name).ToList();
            var byId=all.ToDictionary(c=>c.Id);
            var visible=all.Where(c=>string.Join(" ",c.Name,c.TradeName,c.TaxId,c.Phone,c.City,
                string.Join(" ",c.Phones.Concat(c.Emails).Concat(c.Locations).Select(f=>f.Value)))
                .Contains(term,StringComparison.OrdinalIgnoreCase)).ToList();
            var groups=new Dictionary<string,TreeNode>();
            TreeNode? focus=null;
            TreeNode Group(string label,string icon){
                if(string.IsNullOrWhiteSpace(label))label="მითითებული არ არის";
                if(!groups.TryGetValue(label,out var g)){
                    g=new TreeNode(label){ImageKey=icon,SelectedImageKey=icon};groups.Add(label,g);tree.Nodes.Add(g);
                }
                return g;
            }
            TreeNode Node(Client c){
                string key=c.Archived?"book_open":c.ParentId==null?"group":"user";
                var node=new TreeNode(c.Name){Tag=c,ImageKey=key,SelectedImageKey=key,ForeColor=c.Archived?Color.Gray:Color.FromArgb(26,48,70)};
                if(current==c)focus??=node;
                return node;
            }
            if(mode.SelectedIndex==0){
                var include=visible.Select(x=>x.Id).ToHashSet();
                foreach(var c in visible)
                    for(var id=c.ParentId;id.HasValue&&include.Add(id.Value);id=byId[id.Value].ParentId){}
                var nodes=all.Where(x=>include.Contains(x.Id)).ToDictionary(x=>x.Id,Node);
                foreach(var c in all.Where(c=>nodes.ContainsKey(c.Id)))
                    (c.ParentId is Guid p?nodes[p].Nodes:tree.Nodes).Add(nodes[c.Id]);
            }
            else foreach(var c in visible){
                switch(mode.SelectedIndex){
                    case 1:
                        if(c.CategoryIds.Count==0)Group("","tag").Nodes.Add(Node(c));
                        foreach(var cat in db.Categories.Records.Where(x=>c.CategoryIds.Contains(x.Id))){
                            var group=Group(cat.Label,"tag");
                            group.BackColor=Art.ColorOf(cat);group.ForeColor=group.BackColor.GetBrightness()<.57?Color.White:Color.Black;
                            group.Nodes.Add(Node(c));
                        }
                        break;
                    case 2:
                        string? Part(Address a)=>level.SelectedIndex switch{0=>a.Country,1=>a.Region,2=>a.City,3=>a.District,_=>a.Street};
                        foreach(var place in c.Locations.Select(Part).Where(x=>x!=null).Distinct().DefaultIfEmpty(level.SelectedIndex==2?c.City:null))
                            Group(place??"","map").Nodes.Add(Node(c));
                        break;
                    case 3:case 4:
                        Group((mode.SelectedIndex==3?c.CreatedUtc:c.UpdatedUtc).ToLocalTime().ToString("dd.MM.yyyy"),"book_open").Nodes.Add(Node(c));
                        break;
                    case 6:
                        if(c.Links.Count==0)Group("კავშირის გარეშე","link").Nodes.Add(Node(c));
                        foreach(var link in c.Links){
                            var src=Node(c);Group(link.Label,"link").Nodes.Add(src);
                            src.Nodes.Add(Node(byId[link.TargetId]));
                        }
                        break;
                    default:tree.Nodes.Add(Node(c));break;
                }
            }
            foreach(TreeNode n in tree.Nodes)n.Expand();
            if(term!="")tree.ExpandAll();
            tree.SelectedNode=focus;focus?.EnsureVisible();
        }finally{tree.EndUpdate();loading=false;Info();}
    }
    void SelectEntity(Client? c)
    {
        request?.Cancel();loading=true;current=c;
        try{
            editor.Enabled=rs.Enabled=c!=null;
            title.Text=c?.Name??"კლიენტის დამატება   •   Ctrl+N";
            legal.Text=c?.Name;trade.Text=c?.TradeName;vat.Text=c?.TaxId;
            archived.Checked=c?.Archived==true;tax.CheckState=c?.IsTaxPayer switch{true=>CheckState.Checked,false=>CheckState.Unchecked,_=>CheckState.Indeterminate};
            dates.Text=c==null?"":$"დამატება  {c.CreatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}      •      ცვლილება  {c.UpdatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}";
            parent.Items.Clear();parent.Items.Add("—");categories.Items.Clear();
            if(c!=null){
                var children=db.Clients.Records.Where(x=>x.ParentId.HasValue).ToLookup(x=>x.ParentId!.Value);
                var skip=new HashSet<Guid>();var pending=new Stack<Guid>();pending.Push(c.Id);
                while(pending.TryPop(out var id))if(skip.Add(id))foreach(var child in children[id])pending.Push(child.Id);
                foreach(var x in db.Clients.Records.Where(x=>!skip.Contains(x.Id)).OrderBy(x=>x.Name))parent.Items.Add(x);
                parent.SelectedItem=(object?)db.Clients.Records.Find(x=>x.Id==c.ParentId)??"—";
                foreach(var cat in db.Categories.Records.OrderBy(x=>x.Label))categories.Items.Add(cat,c.CategoryIds.Contains(cat.Id));
            }
            FillLists();
        }finally{loading=false;Info();}
    }
    void EditCategory(Category? category)
    {
        if(folder==null)Open();if(folder==null)return;
        using var dialog=new EntryDialog("კატეგორია");
        var label=dialog.Field("სახელი",category?.Label);
        var color=new Button{Text="ფერი",BackColor=category==null?Color.SteelBlue:Art.ColorOf(category)};
        color.Click+=(_,_)=>{using var pick=new ColorDialog{Color=color.BackColor,FullOpen=true};if(pick.ShowDialog(dialog)==DialogResult.OK)color.BackColor=pick.Color;};
        dialog.Row("RGB",color);
        if(!dialog.Accept(this,()=>{
            if(string.IsNullOrWhiteSpace(label.Text)||db.Categories.Records.Any(x=>x!=category&&x.Label.Equals(label.Text.Trim(),StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("შეიყვანეთ უნიკალური სახელი.");
        }))return;
        if(category==null){category=new Category{Id=Guid.NewGuid()};db.Categories.Records.Add(category);}
        category.Label=label.Text.Trim();category.Color=$"{color.BackColor.R},{color.BackColor.G},{color.BackColor.B}";
        category.UpdatedUtc=DateTime.UtcNow;dirty=true;SelectEntity(current);Rebuild();
    }
    CancellationTokenSource? request;
    async void Lookup(object? sender,EventArgs e)
    {
        if(request!=null){request.Cancel();return;}
        var original=current;if(original==null)return;
        using var cancel=request=new();rs.Text="გაუქმება";
        string id=vat.Text,before=legal.Text;
        try{
            var name=await new TaxpayerLookup().NameAsync(id,cancel.Token);
            if(!IsDisposed&&!cancel.IsCancellationRequested&&current==original&&id==vat.Text&&before==legal.Text&&
                MessageBox.Show(this,name+"\nგამოვიყენოთ?",Text,MessageBoxButtons.YesNo)==DialogResult.Yes){legal.Text=name;Rebuild();}
        }catch(Exception ex){if(!IsDisposed&&!cancel.IsCancellationRequested)MessageBox.Show(this,ex.Message);}
        finally{request=null;if(!IsDisposed)rs.Text="RS.ge";}
    }
}
