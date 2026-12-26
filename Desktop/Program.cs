using GLGOffice.Clients;
using System.ComponentModel;
using System.Globalization;

internal sealed partial class DirectoryForm : Form
{
    [STAThread]
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        using var app=new DirectoryForm();
        if(args.Contains("--ui-smoke")){app.Verify();return;}
        Application.Run(app);
    }

    readonly DataGridView clients=Grid();
    readonly ToolStripStatusLabel status=new();
    DirectoryStore store=new();
    string? folder;
    bool dirty,loading;
    static DataGridView Grid()=>new(){Dock=DockStyle.Fill,AllowUserToDeleteRows=false,AllowUserToAddRows=false,
        MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor=Color.White,AlternatingRowsDefaultCellStyle=new(){BackColor=Color.AliceBlue}};
    Client? Current=>clients.CurrentRow?.DataBoundItem as Client;
    DirectoryForm()
    {
        Text="GLGOffice • კლიენტები";ClientSize=new(1050,650);MinimumSize=new(780,460);
        clients.AccessibleName="კლიენტების სია";
        clients.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells;
        clients.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
        var details=new Label{Dock=DockStyle.Bottom,Height=38,Padding=new Padding(8),BackColor=Color.AliceBlue,AccessibleName="კონტაქტები"};
        clients.SelectionChanged+=(_,_)=>details.Text=Current is Client c
            ? $"{c.Name}     •     მისამართები {c.Addresses.Count}     •     კონტაქტები {c.Contacts.Count}" : "";
        var bar=new ToolStrip{GripStyle=ToolStripGripStyle.Hidden};
        var strip=new StatusStrip();strip.Items.Add(status);
        Controls.Add(clients);Controls.Add(details);Controls.Add(bar);Controls.Add(strip);
        void ActionButton(string label,Action action)=>bar.Items.Add(label,null,(_,_)=>{
            try{if(!clients.EndEdit())return;action();}
            catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
        });
        ActionButton("საქაღალდე…",()=>{
            using var dlg=new FolderBrowserDialog();
            if(dlg.ShowDialog(this)!=DialogResult.OK||!Discard())return;
            var loaded=DirectoryStore.Read(dlg.SelectedPath);
            folder=dlg.SelectedPath;store=loaded;Bind();
        });
        ActionButton("+ კლიენტი",()=>{
            if(folder==null)return;
            store.Clients.Records.Add(new(){Id=Guid.NewGuid(),UpdatedUtc=DateTime.UtcNow});
            Bind(true);clients.CurrentCell=clients.Rows[clients.Rows.Count-1].Cells["Name"];clients.BeginEdit(true);
        });
        ActionButton("მისამართები და კონტაქტები",Presets);
        var rs=new ToolStripButton("RS.ge");bar.Items.Add(rs);rs.Click+=Lookup;
        ActionButton("შენახვა",()=>{if(folder!=null){store.Save(folder);Bind();}});
        var grid=clients;
        {
            grid.CurrentCellDirtyStateChanged+=(_,_)=>{if(!loading&&grid.IsCurrentCellDirty)dirty=true;};
            grid.CellValueChanged+=(_,e)=>{
                if(loading||e.RowIndex<0)return;
                if(grid.Rows[e.RowIndex].DataBoundItem is Client c)c.UpdatedUtc=DateTime.UtcNow;

                dirty=true;status.Text="* "+folder;
            };
            grid.DataError+=(_,e)=>{e.Cancel=true;status.Text=e.Exception?.Message;};
        }
        FormClosing+=(_,e)=>e.Cancel=!Discard();
        status.Text="აირჩიეთ საქაღალდე • Clients.xml";
    }
    bool Discard()=>!dirty||MessageBox.Show(this,"გაუქმდეს ცვლილებები?",Text,MessageBoxButtons.YesNo)==DialogResult.Yes;
    void Bind(bool changed=false)
    {
        loading=true;
        clients.DataSource=new BindingList<Client>(store.Clients.Records);
        clients.Columns["Id"]!.Visible=false;
        clients.Columns["UpdatedUtc"]!.ReadOnly=true;
        string[] labels=["ID","განახლდა UTC","არქივი","სახელი","ბრენდი","ს/კ","ქალაქი","მისამართი","ტელეფონი"];
        for(int i=0;i<labels.Length;i++)clients.Columns[i].HeaderText=labels[i];
        dirty=changed;loading=false;status.Text=(dirty?"* ":"")+folder;
    }
    void Verify()
    {
        var now=new DateTime(2026,12,26,10,0,0,DateTimeKind.Utc);
        foreach(var name in new[]{"Demo Supply","სატესტო კლიენტი","Example Workshop"})
            store.Clients.Records.Add(new(){Id=Guid.NewGuid(),Name=name,UpdatedUtc=now,City="თბილისი",Phone="000 00 00 00",
                Addresses=[new(){Label="Office",City="თბილისი",Address="Demo 1"}]});
        Show();Bind();Application.DoEvents();
        if(clients.RowCount!=3||clients.Columns.Contains("Prices"))throw new InvalidOperationException();
        using var image=new Bitmap(Width,Height);
        DrawToBitmap(image,new Rectangle(Point.Empty,Size));
        image.Save("Clients.png",System.Drawing.Imaging.ImageFormat.Png);
    }
}
