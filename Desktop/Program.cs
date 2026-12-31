using GLGOffice.Clients;
using System.Globalization;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        if(args.Contains("--ui-smoke"))Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var preference = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GLGOffice", "Clients", "language.txt");
        LanguageMenu.Initialize(preference, args);
        using var app=new DirectoryForm();
        if(args.Contains("--ui-smoke")){try{app.Verify();DirectoryForm.VerifyLanguageSwitch();}catch(Exception ex){File.WriteAllText("ui-error.txt",ex.ToString());Environment.ExitCode=1;}return;}
        using var session = DirectoryForm.Session(app, preference);
        Application.Run(session);
    }
}
internal static class Art
{
    public static readonly ImageList Icons=Load("icons.txt",16);
    static readonly ImageList Big=Load("large.txt",32);
    public static readonly ImageList Rows=Padded();
    static ImageList Padded(){
        var list=new ImageList{ColorDepth=ColorDepth.Depth32Bit,ImageSize=new Size(20,25)};
        _=list.Handle;
        foreach(string key in Icons.Images.Keys.OfType<string>()){
            using var bitmap=new Bitmap(20,25);
            using(var g=Graphics.FromImage(bitmap))Icons.Draw(g,2,Luna.CenterY(new Rectangle(Point.Empty,bitmap.Size),Icons.ImageSize.Height),Icons.Images.IndexOfKey(key));
            list.Images.Add(key,bitmap);
        }
        return list;
    }
    public static Image Large(string key)=>Big.Images[key]!;
    static ImageList Load(string file,int size)
    {
        var icons=new ImageList{ColorDepth=ColorDepth.Depth32Bit,ImageSize=new Size(size,size)};
        using var input=new StreamReader(typeof(Art).Assembly.GetManifestResourceStream(file)!);
        while(input.ReadLine() is string line){
            var pair=line.Split(' ');
            using var bytes=new MemoryStream(Convert.FromBase64String(pair[1]));
            using var image=Image.FromStream(bytes);
            icons.Images.Add(pair[0],new Bitmap(image));
        }
        return icons;
    }
    public static Image Icon(string key)=>Icons.Images[key]!;
    public static Color ColorOf(Category c){
        var rgb=c.Color.Split(',').Select(int.Parse).ToArray();
        return Color.FromArgb(rgb[0],rgb[1],rgb[2]);
    }
}
internal sealed partial class DirectoryForm : Form
{
    DirectoryStore db=new();
    Client? current;
    string? folder;
    bool loading,changes;
    readonly HashSet<Guid> drafts=[];
    bool dirty=>changes||drafts.Count>0;
    readonly DirectoryTree tree=new();
    readonly ComboBox mode=MenuList(L.GroupBy),level=MenuList(L.LocationLevel),parent=MenuList(L.Parent);
    readonly TextBox search=Input(L.FindByNameOrVATID),legal=Input(L.LegalName),vat=Input(L.VATID),trade=Input(L.Brand);
    readonly ComboBox tax=MenuList(L.Taxpayer);
    readonly CheckBox archived=new(){Text=L.IsArchived,AutoSize=true};
    readonly Button goParent=new RaisedButton{Dock=DockStyle.Right,Width=32,Image=Art.Icon("group"),AccessibleName=L.OpenParentClient};
    readonly ToolStripStatusLabel status=new(){Spring=true,TextAlign=ContentAlignment.MiddleLeft};
    readonly Panel title=new(){Dock=DockStyle.Fill,Padding=new Padding(7,4,7,4),BackColor=Office.Wash};
    readonly Label dates=new(){Dock=DockStyle.Bottom,Height=26,Font=Office.Toolbar,BackColor=Office.PanelColor,ForeColor=Office.Ink,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
    readonly Panel editor=new(){Dock=DockStyle.Fill,Padding=new Padding(0,3,5,5)};
    readonly ListView categories=new(){Dock=DockStyle.Fill,CheckBoxes=true,View=View.Details,HeaderStyle=ColumnHeaderStyle.None,
        MultiSelect=false,FullRowSelect=true,HideSelection=false,AccessibleName=L.Categories,SmallImageList=new ImageList{ColorDepth=ColorDepth.Depth32Bit}};
    readonly TabControl tabs=new(){Dock=DockStyle.Fill,ImageList=Art.Icons,Padding=new Point(4,5),Font=Office.Toolbar};
    readonly List<ListView> lists=[];
    readonly Button rs=new RaisedButton{Font=Office.Toolbar,Width=200,TextImageRelation=TextImageRelation.ImageBeforeText};
    readonly ToolTip lookupTips=new();
    readonly Image lookupIcon=Art.Icon("magnifier"),cancelIcon=Art.Icon("cancel");
    static ComboBox MenuList(string name)=>new(){DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=name,Dock=DockStyle.Top,DropDownWidth=340};
    static TextBox Input(string name)=>new(){PlaceholderText=name,AccessibleName=name,Dock=DockStyle.Top};
    static ToolStrip Bar()=>new(){Renderer=Office.Renderer,Font=Office.Toolbar,Padding=new Padding(3,3,3,3),ForeColor=Office.Ink,ImageScalingSize=new Size(16,16)};
    void Run(Action a){try{if(FinishField(true))a();}catch(Exception e){MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
    ToolStripButton Tool(ToolStrip b,string label,string icon,Action act){
        var button=new ToolStripButton(label,Art.Icon(icon),(_,_)=>Run(act)){AccessibleName=label,ToolTipText=label};
        b.Items.Add(button);return button;
    }
    internal DirectoryForm()
    {
        AutoScaleDimensions=new SizeF(96,96);
        Text=L.ClientTitle;Font=Office.Body;Icon=Office.AppIcon;BackColor=Office.PanelColor;AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new(1180,732);MinimumSize=new(974,554);StartPosition=FormStartPosition.CenterScreen;
        var split=new SplitContainer{Dock=DockStyle.Fill,Width=1180,SplitterDistance=352,Panel1MinSize=275,Panel2MinSize=656,FixedPanel=FixedPanel.Panel1,SplitterWidth=5};
        split.SizeChanged+=(_,_)=>{
            int limit=split.ClientSize.Width-split.Panel2MinSize-split.SplitterWidth;
            if(limit>=split.Panel1MinSize&&split.SplitterDistance>limit)split.SplitterDistance=limit;
        };
        InstallCommands(split);
        mode.Items.AddRange([L.Hierarchy,L.Categories,L.Location,L.DateAdded,L.DateModified,L.FlatList,L.Links]);
        level.Items.AddRange(L.PlaceLevels.Take(5).Select(x=>(L.English?"Group through   •   ":"ბოლო დონე   •   ")+x).ToArray());
        mode.SelectedIndex=0;level.SelectedIndex=4;
        BuildExplorer(split.Panel1);
        BuildPages(split.Panel2);
        BuildEditor();
        Page(L.Phone,"telephone",L.Label,L.Number,L.Person);
        Page(L.Email,"email",L.Label,L.Email,L.Person);
        Page(L.Address,"house",L.Label,L.Address,L.City);
        Page(L.Metadata,"application_view_list",L.Field,L.Value);
        Page(L.Links,"link",L.Link,L.Client);
        BuildSummary();
        Luna.StyleTabs(tabs);
        InstallInline();
        tree.AfterSelect+=(_,e)=>{if(!loading)Visit(e.Node);};
        mode.SelectedIndexChanged+=(_,_)=>Rebuild();
        level.SelectedIndexChanged+=(_,_)=>{flatPlaces.Clear();Rebuild();};
        tree.TogglePlace+=TogglePlace;
        search.TextChanged+=(_,_)=>Rebuild(true);
        legal.TextChanged+=(_,_)=>{if(!loading&&current!=null){StopLookup();current.Name=legal.Text.Trim();Touch();}};
        vat.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.TaxId=Optional(vat.Text);Touch();QueueLookup();}};
        trade.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.TradeName=Optional(trade.Text);Touch();}};
        tax.SelectionChangeCommitted+=(_,_)=>{if(!loading&&current!=null){current.IsTaxPayer=tax.SelectedIndex switch{1=>true,2=>false,_=>(bool?)null};Touch();Rebuild();}};
        archived.CheckedChanged+=(_,_)=>{if(!loading&&current!=null){current.Archived=archived.Checked;Touch();Rebuild();}};
        parent.SelectionChangeCommitted+=(_,_)=>{if(current!=null){current.ParentId=(parent.SelectedItem as Client)?.Id;goParent.Enabled=current.ParentId.HasValue;Touch();ShowLogo(current);Rebuild();}};
        categories.ItemCheck+=(_,e)=>{
            if(loading||current==null)return;
            var id=((Category)categories.Items[e.Index].Tag!).Id;
            current.CategoryIds.Remove(id);if(e.NewValue==CheckState.Checked)current.CategoryIds.Add(id);
            Touch();BeginInvoke(new Action(()=>Rebuild()));
        };
        foreach(var t in new[]{legal,vat,trade})t.Leave+=(_,_)=>{
            if(!loading&&t.Modified){
                t.Modified=false;
                BeginInvoke(new Action(()=>Rebuild()));
            }
        };
        FormClosing+=(_,e)=>{if(!FinishField(true)||!ConfirmPendingChanges())e.Cancel=true;else StopLookup();};
        Rebuild();
    }
    static string? Optional(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    void Info(){
        status.Text=folder??L.OpenFolderCtrlO;
        int visibleCount=browser.Visible?browser.Results.Items.Count:matches;
        count.Text=(L.English ? $"{visibleCount} / {db.Clients.Records.Count} clients" : $"{visibleCount} / {db.Clients.Records.Count} კლიენტი");
        state.Text=dirty?L.Unsaved:folder==null?L.Ready:L.Saved;
        saveButton.Enabled=dirty;
        childButton.Enabled=CommandClient!=null;
        showList.Checked=browser.Visible;
        showCard.Checked=!browser.Visible;
        showCard.Enabled=!browser.Visible||browser.Selected!=null;
        discardDraft.Visible=!browser.Visible&&current!=null&&drafts.Contains(current.Id);
        Caption();
        if(current!=null)dates.Text=(L.English ? $"  Added   {current.CreatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}          Modified   {current.UpdatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}" : $"  დამატება   {current.CreatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}          ცვლილება   {current.UpdatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}");
        else dates.Text="";
    }
    void Touch(){
        if(current==null)return;
        current.UpdatedUtc=DateTime.UtcNow;
        if(!drafts.Contains(current.Id)){changes=true;pendingClients.Add(current.Id);}
        Info();
    }

    void CancelDraft(){
        var draft=current;
        if(draft==null||!drafts.Contains(draft.Id))return;
        if(db.Clients.Records.Any(c=>c.ParentId==draft.Id||c.Links.Any(l=>l.TargetId==draft.Id)))
            throw new InvalidOperationException(L.ReassignSubclientsOrRemoveLinksFirst);
        using var question=new DecisionDialog(L.NewClient,L.DiscardThisNewClient,draft.ToString(),L.DonTSave,"delete");
        if(question.ShowDialog(this)!=DialogResult.Yes)return;
        drafts.Remove(draft.Id);db.Clients.Records.Remove(draft);
        Reveal(db.Clients.Records.Find(x=>x.Id==draft.ParentId)??db.Clients.Records.FirstOrDefault());
    }
    bool ConfirmPendingChanges(){
        if(!dirty)return true;
        using var question=new DecisionDialog(L.Changes,L.SaveChanges,folder??"", L.Save,"disk",true);
        var answer=question.ShowDialog(this);
        if(answer==DialogResult.No)return true;
        if(answer!=DialogResult.Yes)return false;
        Run(Save);
        return !dirty;
    }
    void Open(){using var dlg=new FolderBrowserDialog{Description="Clients.xml  •  Clients.Categories.xml"};if(dlg.ShowDialog(this)==DialogResult.OK&&ConfirmPendingChanges())LoadFolder(dlg.SelectedPath);}
    void LoadFolder(string path){
        var loaded=DirectoryStore.Read(path);
        var migrated=loaded.Clients.Records.Where(Upgrade).ToList();
        foreach(var row in migrated)row.UpdatedUtc=DateTime.UtcNow;
        bool changing=folder!=path;
        var selected=changing?null:CommandClient?.Id;
        db=loaded;folder=path;pendingLogos.Clear();drafts.Clear();pendingClients.Clear();changes=migrated.Count>0;current=null;
        if(selected==null){flatPlaces.Clear();expanded.Clear();previous=null;search.Clear();}
        SelectEntity(db.Clients.Records.Find(x=>x.Id==selected)??db.Clients.Records.OrderBy(x=>x.Name).FirstOrDefault());Rebuild();
        if(browser.Visible)browser.Bind(db,selected,changing);
        else if(changing)resetDirectoryOnShow=true;
        if(dirty)status.Text=L.ContactsConvertedReviewAndSave+path;
    }
    void Add(Guid? owner){
        if(folder==null)Open();if(folder==null)return;
        HideDirectory();
        var now=DateTime.UtcNow;
        var c=new Client{Id=Guid.NewGuid(),CreatedUtc=now,UpdatedUtc=now,ParentId=owner};
        drafts.Add(c.Id);db.Clients.Records.Add(c);search.Clear();mode.SelectedIndex=0;SelectEntity(c);Touch();Rebuild();tabs.SelectedIndex=0;vat.Focus();vat.SelectAll();
    }
    void Save(){
        if(folder==null||!dirty)return;
        var id=CommandClient?.Id;
        var incomplete=db.Clients.Records.Find(c=>string.IsNullOrWhiteSpace(c.Name)||string.IsNullOrWhiteSpace(c.TaxId));
        if(incomplete!=null){
            HideDirectory();
            search.Clear();SelectEntity(incomplete);Rebuild();
            EditIdentity(true);(string.IsNullOrWhiteSpace(incomplete.TaxId)?vat:legal).Focus();
            throw new InvalidDataException(L.EnterANameAndVATID+incomplete.Name);
        }
        var duplicate=db.Clients.Records.GroupBy(c=>c.TaxId?.Trim(),StringComparer.OrdinalIgnoreCase).FirstOrDefault(g=>g.Count()>1);
        if(duplicate!=null){
            HideDirectory();
            var row=duplicate.FirstOrDefault(c=>c.Id==id)??duplicate.Last();
            search.Clear();SelectEntity(row);Rebuild();EditIdentity(true);vat.Focus();vat.SelectAll();
            throw new InvalidDataException(L.DuplicateVATID+string.Join(", ",duplicate.Select(c=>c.Name)));
        }
        var source=Path.Combine(folder,"Clients.xml");
        if(File.Exists(source)){var backup=Path.Combine(folder,".clients-backup");Directory.CreateDirectory(backup);File.Copy(source,Path.Combine(backup,"Clients.xml"),true);var cat=Path.Combine(folder,DirectoryStore.CategoryFile);if(File.Exists(cat))File.Copy(cat,Path.Combine(backup,DirectoryStore.CategoryFile),true);}
        SaveLogos(folder);db.Save(folder);pendingLogos.Clear();drafts.Clear();pendingClients.Clear();changes=false;EditIdentity(false,false);SelectEntity(db.Clients.Records.Find(c=>c.Id==id));Rebuild();
        if(browser.Visible)browser.Bind(db,id,false);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==(Keys.Alt|Keys.G)&&current!=null&&!browser.Visible){Run(FindInRegistry);return true;}
        if(key==(Keys.Alt|Keys.L)){language.Open();return true;}
        if(key==(Keys.Alt|Keys.R)&&current!=null&&!browser.Visible){
            ActivateLookup();
            return true;
        }
        if(key==Keys.F8){Run(DisplayDirectory);return true;}
        if(key==Keys.F11){Run(()=>DisplayCard());return true;}
        if(browser.Visible){
            if(key==(Keys.Alt|Keys.Left)){HideDirectory();tree.Focus();return true;}
            if(key==Keys.F2||key==(Keys.Alt|Keys.F2)){Run(()=>DisplayCard(true));return true;}
            if(key==Keys.F6){browser.SwitchPane();return true;}
            if(key==(Keys.Alt|Keys.P)){browser.TogglePreview();return true;}
        }
        if(editingField!=null){
            if(key==Keys.Escape){FinishField(false);return true;}
            if(key is Keys.Enter or Keys.F2){FinishField(true);return true;}
            if(key==Keys.Tab||key==(Keys.Shift|Keys.Tab)){
                if(FinishField(true))SelectNextControl(ActiveControl,key==Keys.Tab,true,true,true);
                return true;
            }
            if(key==(Keys.Control|Keys.S)){Run(Save);return true;}
        }
        if(key==(Keys.Alt|Keys.F2)&&current!=null){
            if(identityEditor.Visible){legal.Focus();legal.SelectAll();}
            else StartField(recordTitle,InlineField.Name(current));
            return true;
        }
        if(key==Keys.F2&&current!=null){
            var list=lists.Prepend(summary).FirstOrDefault(l=>l.Focused);
            if(list!=null&&list.SelectedItems.Count>0){
                if(!StartRow(list)&&list==summary)Run(OpenSummary);
            }else EditIdentity(!identityEditor.Visible);
            return true;
        }
        if(key==Keys.F6){
            if(!FinishField(true))return true;
            if(tree.ContainsFocus||search.ContainsFocus||mode.ContainsFocus||level.ContainsFocus){
                if(editor.Visible){if(identityEditor.Visible)vat.Focus();else tabs.Focus();}
                else if(overview.Visible)members.Focus();
                else start.Focus();
            }else tree.Focus();
            return true;
        }
        if(key==(Keys.Control|Keys.S)){Run(Save);return true;}
        if(key==(Keys.Control|Keys.F)){FocusFind();return true;}
        if(key==(Keys.Control|Keys.N)){Run(()=>Add(null));return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
}
