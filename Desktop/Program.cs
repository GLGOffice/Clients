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
    readonly TreeView tree=new(){Dock=DockStyle.Fill,ImageList=Art.Icons,HideSelection=false,ItemHeight=25,AccessibleName="კლიენტები"};
    readonly ComboBox mode=MenuList("დაჯგუფება"),level=MenuList("მდებარეობის დონე"),parent=MenuList("მშობელი");
    readonly TextBox search=Input("ძებნა • სახელი ან ს/კ"),legal=Input("სახელწოდება"),vat=Input("ს/კ"),trade=Input("ბრენდი");
    readonly CheckBox tax=new(){Text="გადასახადის გადამხდელი",ThreeState=true,AutoSize=true}, archived=new(){Text="არქივი",AutoSize=true};
    readonly ToolStripStatusLabel status=new(){Spring=true,TextAlign=ContentAlignment.MiddleLeft};
    readonly Label title=new(){Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(36,67,99),ForeColor=Color.White,Padding=new Padding(12,0,0,0),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Font=new Font("Segoe UI",14,FontStyle.Bold)};
    readonly Label dates=new(){Dock=DockStyle.Bottom,Height=32,Padding=new Padding(8,0,0,0),TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.AliceBlue};
    readonly Panel editor=new(){Dock=DockStyle.Fill,BackColor=Color.White};
    readonly CheckedListBox categories=new(){Dock=DockStyle.Fill,CheckOnClick=true,AccessibleName="კატეგორიები",IntegralHeight=false};
    readonly TabControl tabs=new(){Dock=DockStyle.Fill,ImageList=Art.Icons,Padding=new Point(9,6)};
    readonly List<ListView> lists=[];
    readonly ToolStripButton rs=new("RS.ge",Art.Icon("magnifier"));
    static ComboBox MenuList(string name)=>new(){DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=name,Dock=DockStyle.Top,DropDownWidth=340};
    static TextBox Input(string name)=>new(){PlaceholderText=name,AccessibleName=name,Dock=DockStyle.Top};
    static ToolStrip Bar()=>new(){GripStyle=ToolStripGripStyle.Hidden,Padding=new Padding(3),ImageScalingSize=new Size(16,16)};
    void Run(Action a){try{a();}catch(Exception e){MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
    void Tool(ToolStrip b,string label,string icon,Action act)=>b.Items.Add(new ToolStripButton(label,Art.Icon(icon),(_,_)=>Run(act)){AccessibleName=label,ToolTipText=label});
    internal DirectoryForm()
    {
        Text="GLGOffice  •  კლიენტები";Font=new Font("Segoe UI",9.5f);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new(1120,690);MinimumSize=new(940,590);StartPosition=FormStartPosition.CenterScreen;
        var split=new SplitContainer{Dock=DockStyle.Fill,Width=1120,SplitterDistance=310,Panel1MinSize=235,Panel2MinSize=630};
        var bar=Bar();
        Tool(bar,"გახსნა","folder",Open);Tool(bar,"შენახვა","disk",Save);
        bar.Items.Add(new ToolStripSeparator());
        Tool(bar,"კლიენტი","user_add",()=>Add(null));Tool(bar,"ქვეკლიენტი","add",()=>{if(current!=null)Add(current.Id);});
        Tool(bar,"კატეგორიები","tag",()=>EditCategory(null));bar.Items.Add(rs);rs.Click+=Lookup;
        Tool(bar,"განახლება","arrow_refresh",()=>{if(folder!=null&&Discard())LoadFolder(folder);});
        var foot=new StatusStrip();foot.Items.Add(status);
        Controls.AddRange([split,bar,foot]);
        mode.Items.AddRange(["იერარქია","კატეგორიები","მდებარეობა","დამატების თარიღი","ცვლილების თარიღი","სია","კავშირები"]);
        level.Items.AddRange(["ქვეყანა","რეგიონი","ქალაქი","რაიონი","ქუჩა"]);
        mode.SelectedIndex=0;level.SelectedIndex=2;
        split.Panel1.Controls.AddRange([tree,search,level,mode]);
        split.Panel1.Padding=new Padding(5);split.Panel2.Controls.Add(editor);
        var header=new TableLayoutPanel{Dock=DockStyle.Top,Height=145,ColumnCount=4,RowCount=3,Padding=new Padding(6,9,6,2)};
        foreach(int w in new[]{17,34,13,36})header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,w));
        for(int i=0;i<3;i++)header.RowStyles.Add(new RowStyle(SizeType.Percent,33));
        void Field(string caption,Control field,int col,int row){
            header.Controls.Add(new Label{Text=caption,AutoSize=true,Anchor=AnchorStyles.Left},col,row);
            header.Controls.Add(field,col+1,row);
        }
        Field("დასახელება",legal,0,0);Field("ს/კ",vat,2,0);Field("მშობელი",parent,0,1);Field("ბრენდი",trade,2,1);
        header.Controls.Add(tax,0,2);header.SetColumnSpan(tax,2);header.Controls.Add(archived,3,2);
        var catPanel=new Panel{Dock=DockStyle.Right,Width=192,Padding=new Padding(5)};
        var catBar=Bar();Tool(catBar,"კატეგორიები","tag",()=>EditCategory(null));Tool(catBar,"","pencil",()=>{if(categories.SelectedItem is Category c)EditCategory(c);});
        catBar.Items[1].AccessibleName=catBar.Items[1].ToolTipText="კატეგორიის შეცვლა";
        catPanel.Controls.AddRange([categories,catBar]);
        var lower=new Panel{Dock=DockStyle.Fill,Padding=new Padding(5)};
        lower.Controls.AddRange([tabs,catPanel]);editor.Controls.AddRange([lower,header,title,dates]);
        Page("ტელეფონი","telephone","ნიშნული","ნომერი","პირი");
        Page("ელფოსტა","email","ნიშნული","ელფოსტა","პირი");
        Page("მისამართი","house","ნიშნული","მისამართი","ქალაქი");
        Page("მონაცემები","book_open","ველი","მნიშვნელობა");
        Page("კავშირები","link","კავშირი","კლიენტი");
        tree.AfterSelect+=(_,e)=>{if(!loading&&e.Node?.Tag is Client c)SelectEntity(c);};
        mode.SelectedIndexChanged+=(_,_)=>Rebuild();level.SelectedIndexChanged+=(_,_)=>Rebuild();search.TextChanged+=(_,_)=>Rebuild();
        legal.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.Name=legal.Text.Trim();title.Text=current.Name;Touch();}};
        vat.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.TaxId=Optional(vat.Text);Touch();}};
        trade.TextChanged+=(_,_)=>{if(!loading&&current!=null){current.TradeName=Optional(trade.Text);Touch();}};
        tax.CheckStateChanged+=(_,_)=>{if(!loading&&current!=null){current.IsTaxPayer=tax.CheckState==CheckState.Indeterminate?null:tax.Checked;Touch();}};
        archived.CheckedChanged+=(_,_)=>{if(!loading&&current!=null){current.Archived=archived.Checked;Touch();}};
        parent.SelectionChangeCommitted+=(_,_)=>{if(current!=null){current.ParentId=(parent.SelectedItem as Client)?.Id;Touch();Rebuild();}};
        categories.ItemCheck+=(_,e)=>{
            if(loading||current==null)return;
            var id=((Category)categories.Items[e.Index]).Id;
            current.CategoryIds.Remove(id);if(e.NewValue==CheckState.Checked)current.CategoryIds.Add(id);
            Touch();BeginInvoke(new Action(Rebuild));
        };
        foreach(var t in new[]{legal,vat,trade})t.Leave+=(_,_)=>{if(!loading&&dirty)Rebuild();};
        FormClosing+=(_,e)=>{if(!Discard())e.Cancel=true;else request?.Cancel();};
        Rebuild();SelectEntity(null);
    }
    static string? Optional(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    void Info()=>status.Text=(dirty?"*  ":"")+(folder??"აირჩიეთ საქაღალდე")+"      •      "+db.Clients.Records.Count+" კლიენტი";
    void Touch(){if(current!=null)current.UpdatedUtc=DateTime.UtcNow;dirty=true;Info();}
    bool Discard()=>!dirty||MessageBox.Show(this,"გაუქმდეს ცვლილებები?",Text,MessageBoxButtons.YesNo)==DialogResult.Yes;
    void Open(){using var dlg=new FolderBrowserDialog{Description="Clients.xml  •  Clients.Categories.xml"};if(dlg.ShowDialog(this)==DialogResult.OK&&Discard())LoadFolder(dlg.SelectedPath);}
    void LoadFolder(string path){
        var loaded=DirectoryStore.Read(path);
        var migrated=loaded.Clients.Records.Where(Upgrade).ToList();
        foreach(var row in migrated)row.UpdatedUtc=DateTime.UtcNow;
        db=loaded;folder=path;dirty=migrated.Count>0;current=null;search.Clear();SelectEntity(db.Clients.Records.FirstOrDefault());Rebuild();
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
        if(incomplete!=null){SelectEntity(incomplete);Rebuild();throw new InvalidDataException("შეავსეთ დასახელება და ს/კ • "+incomplete.Name);}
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
