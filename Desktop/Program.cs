using GLGOffice.Clients;
using System.Globalization;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        using var app=new DirectoryForm();
        if(args.Contains("--ui-smoke")){try{app.Verify();}catch(Exception ex){File.WriteAllText("ui-error.txt",ex.ToString());Environment.ExitCode=1;}return;}
        Application.Run(app);
    }
}
internal static class Art
{
    public static readonly ImageList Icons=Load();
    static ImageList Load()
    {
        var icons=new ImageList{ColorDepth=ColorDepth.Depth32Bit,ImageSize=new Size(16,16)};
        using var input=new StreamReader(typeof(Art).Assembly.GetManifestResourceStream("icons.txt")!);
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
    bool loading,dirty;
    readonly DirectoryTree tree=new();
    readonly ComboBox mode=MenuList("დაჯგუფება"),level=MenuList("მდებარეობის დონე"),parent=MenuList("მშობელი");
    readonly TextBox search=Input("ძებნა • სახელი ან ს/კ"),legal=Input("სახელწოდება"),vat=Input("ს/კ"),trade=Input("ბრენდი");
    readonly CheckBox tax=new(){Text="გადასახადის გადამხდელი",ThreeState=true,AutoSize=true}, archived=new(){Text="არქივი",AutoSize=true};
    readonly ToolStripStatusLabel status=new(){Spring=true,TextAlign=ContentAlignment.MiddleLeft};
    readonly GroupBox title=new(){Dock=DockStyle.Fill,Padding=new Padding(8,5,8,6)};
    readonly Label dates=new(){Dock=DockStyle.Bottom,Height=28,BorderStyle=BorderStyle.Fixed3D,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
    readonly Panel editor=new(){Dock=DockStyle.Fill,Padding=new Padding(0,3,5,5)};
    readonly ListView categories=new(){Dock=DockStyle.Fill,CheckBoxes=true,View=View.Details,HeaderStyle=ColumnHeaderStyle.None,
        MultiSelect=false,FullRowSelect=true,HideSelection=false,AccessibleName="კატეგორიები",SmallImageList=new ImageList{ColorDepth=ColorDepth.Depth32Bit}};
    readonly TabControl tabs=new(){Dock=DockStyle.Fill,ImageList=Art.Icons,Padding=new Point(6,4)};
    readonly List<ListView> lists=[];
    readonly ToolStripButton rs=new("RS.ge",Art.Icon("magnifier"));
    static ComboBox MenuList(string name)=>new(){DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=name,Dock=DockStyle.Top,DropDownWidth=340};
    static TextBox Input(string name)=>new(){PlaceholderText=name,AccessibleName=name,Dock=DockStyle.Top};
    static ToolStrip Bar()=>new(){RenderMode=ToolStripRenderMode.System,Padding=new Padding(1),ImageScalingSize=new Size(16,16)};
    void Run(Action a){try{a();}catch(Exception e){MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
    ToolStripButton Tool(ToolStrip b,string label,string icon,Action act){
        var button=new ToolStripButton(label,Art.Icon(icon),(_,_)=>Run(act)){AccessibleName=label,ToolTipText=label};
        b.Items.Add(button);return button;
    }
    internal DirectoryForm()
    {
        Text="GLGOffice  •  კლიენტები";Font=new Font("Segoe UI",9f);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new(1180,702);MinimumSize=new(974,554);StartPosition=FormStartPosition.CenterScreen;
        var split=new SplitContainer{Dock=DockStyle.Fill,Width=1180,SplitterDistance=380,Panel1MinSize=268,Panel2MinSize=674,FixedPanel=FixedPanel.Panel1,SplitterWidth=5};
        InstallCommands(split);
        mode.Items.AddRange(["იერარქია","კატეგორიები","მდებარეობა","დამატების თარიღი","ცვლილების თარიღი","სია","კავშირები"]);
        level.Items.AddRange(["ქვეყანა","რეგიონი","ქალაქი","რაიონი","ქუჩა"]);
        mode.SelectedIndex=0;level.SelectedIndex=2;
        BuildExplorer(split.Panel1);
        BuildPages(split.Panel2);
        BuildEditor();
        Page("ტელეფონი","telephone","ნიშნული","ნომერი","პირი");
        Page("ელფოსტა","email","ნიშნული","ელფოსტა","პირი");
        Page("მისამართი","house","ნიშნული","მისამართი","ქალაქი");
        Page("მონაცემები","book_open","ველი","მნიშვნელობა");
        Page("კავშირები","link","კავშირი","კლიენტი");
        tree.AfterSelect+=(_,e)=>{if(!loading)Visit(e.Node);};
        mode.SelectedIndexChanged+=(_,_)=>Rebuild();
        level.SelectedIndexChanged+=(_,_)=>Rebuild();
        search.TextChanged+=(_,_)=>Rebuild(true);
        legal.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.Name=legal.Text.Trim();Caption();Touch();}};
        vat.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.TaxId=Optional(vat.Text);Touch();}};
        trade.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.TradeName=Optional(trade.Text);Touch();}};
        tax.CheckStateChanged+=(_,_)=>{if(!loading&&current!=null){current.IsTaxPayer=tax.CheckState==CheckState.Indeterminate?null:tax.Checked;Touch();Rebuild();}};
        archived.CheckedChanged+=(_,_)=>{if(!loading&&current!=null){current.Archived=archived.Checked;Touch();Rebuild();}};
        parent.SelectionChangeCommitted+=(_,_)=>{if(current!=null){current.ParentId=(parent.SelectedItem as Client)?.Id;Touch();Rebuild();}};
        categories.ItemCheck+=(_,e)=>{
            if(loading||current==null)return;
            var id=((Category)categories.Items[e.Index].Tag!).Id;
            current.CategoryIds.Remove(id);if(e.NewValue==CheckState.Checked)current.CategoryIds.Add(id);
            Touch();BeginInvoke(new Action(()=>Rebuild()));
        };
        foreach(var t in new[]{legal,vat,trade})t.Leave+=(_,_)=>{if(!loading&&dirty)BeginInvoke(new Action(()=>Rebuild()));};
        FormClosing+=(_,e)=>{if(!Discard())e.Cancel=true;else request?.Cancel();};
        Rebuild();
    }
    static string? Optional(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    void Info(){
        status.Text=folder??"საქაღალდის გახსნა  (Ctrl+O)";
        count.Text=$"{matches} / {db.Clients.Records.Count} კლიენტი";
        state.Text=dirty?"შესანახია":folder==null?"მზადაა":"შენახულია";
        saveButton.Enabled=dirty;
        childButton.Enabled=current!=null;
        if(current!=null)dates.Text=$"  დამატება   {current.CreatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}          ცვლილება   {current.UpdatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}";
        else dates.Text="";
    }
    void Touch(){if(current!=null)current.UpdatedUtc=DateTime.UtcNow;dirty=true;Info();}
    bool Discard()=>!dirty||MessageBox.Show(this,"გაუქმდეს ცვლილებები?",Text,MessageBoxButtons.YesNo)==DialogResult.Yes;
    void Open(){using var dlg=new FolderBrowserDialog{Description="Clients.xml  •  Clients.Categories.xml"};if(dlg.ShowDialog(this)==DialogResult.OK&&Discard())LoadFolder(dlg.SelectedPath);}
    void LoadFolder(string path){
        var loaded=DirectoryStore.Read(path);
        var migrated=loaded.Clients.Records.Where(Upgrade).ToList();
        foreach(var row in migrated)row.UpdatedUtc=DateTime.UtcNow;
        var selected=folder==path?current?.Id:null;
        db=loaded;folder=path;dirty=migrated.Count>0;current=null;
        if(selected==null){expanded.Clear();previous=null;search.Clear();}
        SelectEntity(db.Clients.Records.Find(x=>x.Id==selected)??db.Clients.Records.OrderBy(x=>x.Name).FirstOrDefault());Rebuild();
        if(dirty)status.Text="კონტაქტები გარდაიქმნა • შეამოწმეთ და შეინახეთ • "+path;
    }
    void Add(Guid? owner){
        if(folder==null)Open();if(folder==null)return;
        var now=DateTime.UtcNow;
        var c=new Client{Id=Guid.NewGuid(),Name="ახალი კლიენტი",CreatedUtc=now,UpdatedUtc=now,ParentId=owner};
        db.Clients.Records.Add(c);search.Clear();mode.SelectedIndex=0;SelectEntity(c);Touch();Rebuild();legal.Focus();legal.SelectAll();
    }
    void Save(){
        if(folder==null)return;
        var id=current?.Id;
        var incomplete=db.Clients.Records.Find(c=>string.IsNullOrWhiteSpace(c.Name)||string.IsNullOrWhiteSpace(c.TaxId));
        if(incomplete!=null){search.Clear();SelectEntity(incomplete);Rebuild();throw new InvalidDataException("შეავსეთ დასახელება და ს/კ • "+incomplete.Name);}
        var source=Path.Combine(folder,"Clients.xml");
        if(File.Exists(source)){var backup=Path.Combine(folder,".clients-backup");Directory.CreateDirectory(backup);File.Copy(source,Path.Combine(backup,"Clients.xml"),true);var cat=Path.Combine(folder,DirectoryStore.CategoryFile);if(File.Exists(cat))File.Copy(cat,Path.Combine(backup,DirectoryStore.CategoryFile),true);}
        db.Save(folder);dirty=false;SelectEntity(db.Clients.Records.Find(c=>c.Id==id));Rebuild();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==(Keys.Control|Keys.S)){Run(Save);return true;}
        if(key==(Keys.Control|Keys.F)){search.Focus();search.SelectAll();return true;}
        if(key==(Keys.Control|Keys.N)){Run(()=>Add(null));return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
}
