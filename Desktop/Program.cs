using GLGOffice.Clients;
using System.ComponentModel;
using System.Globalization;

internal sealed partial class DirectoryForm : Form
{
    [STAThread]
    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        Application.Run(new DirectoryForm());
    }

    readonly DataGridView clients=Grid(), prices=Grid();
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
        var split=new SplitContainer{Orientation=Orientation.Horizontal,Dock=DockStyle.Fill,Height=600,SplitterDistance=340};
        split.Panel1.Controls.Add(clients);split.Panel2.Controls.Add(prices);
        var bar=new ToolStrip{GripStyle=ToolStripGripStyle.Hidden};
        var strip=new StatusStrip();strip.Items.Add(status);
        Controls.Add(split);Controls.Add(bar);Controls.Add(strip);
        void ActionButton(string label,Action action)=>bar.Items.Add(label,null,(_,_)=>{
            try{if(!clients.EndEdit()||!prices.EndEdit())return;action();}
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
        ActionButton("+ ფასი",()=>{
            if(Current is not Client c)return;
            string sku=Microsoft.VisualBasic.Interaction.InputBox("არტიკული",Text).Trim();
            if(sku=="")return;
            string key=Contract.Product(sku,"",null);
            if(store.Prices.Records.Any(p=>p.ClientId==c.Id&&p.ProductKey==key))throw new InvalidDataException("არტიკული უკვე არსებობს");
            store.Prices.Records.Add(new(){ClientId=c.Id,ProductKey=key,UpdatedUtc=DateTime.UtcNow});
            ShowPrices();dirty=true;
            prices.CurrentCell=prices.Rows[prices.Rows.Count-1].Cells["Amount"];prices.BeginEdit(true);
        });
        ActionButton("შენახვა",()=>{if(folder!=null){store.Save(folder);Bind();}});
        clients.SelectionChanged+=(_,_)=>{if(!loading)ShowPrices();};
        foreach(var grid in new[]{clients,prices})
        {
            grid.CurrentCellDirtyStateChanged+=(_,_)=>{if(!loading&&grid.IsCurrentCellDirty)dirty=true;};
            grid.CellValueChanged+=(_,e)=>{
                if(loading||e.RowIndex<0)return;
                if(grid.Rows[e.RowIndex].DataBoundItem is Client c)c.UpdatedUtc=DateTime.UtcNow;
                if(grid.Rows[e.RowIndex].DataBoundItem is LastPrice p)p.UpdatedUtc=DateTime.UtcNow;
                dirty=true;status.Text="* "+folder;
            };
            grid.DataError+=(_,e)=>{e.Cancel=true;status.Text=e.Exception?.Message;};
        }
        FormClosing+=(_,e)=>e.Cancel=!Discard();
        status.Text="აირჩიეთ საქაღალდე • Clients.xml / Prices.xml";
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
        dirty=changed;loading=false;ShowPrices();status.Text=(dirty?"* ":"")+folder;
    }
    void ShowPrices()
    {
        loading=true;
        prices.DataSource=store.Prices.Records.Where(p=>p.ClientId==Current?.Id).ToList();
        prices.Columns["ClientId"]!.Visible=false;
        foreach(DataGridViewColumn col in prices.Columns)col.ReadOnly=col.Name!="Amount";
        prices.Columns["ProductKey"]!.HeaderText="პროდუქტი";
        prices.Columns["Amount"]!.HeaderText="ბოლო ფასი";
        prices.Columns["Currency"]!.HeaderText="ვალუტა";
        prices.Columns["UpdatedUtc"]!.HeaderText="განახლდა UTC";
        loading=false;
    }
}
