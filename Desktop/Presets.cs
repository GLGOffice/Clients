using GLGOffice.Clients;
using System.ComponentModel;

internal sealed partial class DirectoryForm
{
    CancellationTokenSource? request;
    async void Lookup(object? sender,EventArgs args)
    {
        if(request!=null){request.Cancel();return;}
        if(!clients.EndEdit() || Current is not Client c)return;
        var button=(ToolStripButton)sender!;
        var id=c.TaxId;
        var original=c.Name;
        using var cancel=request=new();
        button.Text="გაუქმება";
        try
        {
            var name=await new TaxpayerLookup().NameAsync(id??"",cancel.Token);
            if(IsDisposed||cancel.IsCancellationRequested||Current!=c||!clients.EndEdit()||id!=c.TaxId||original!=c.Name)return;
            if(MessageBox.Show(this,$"{name}\nგამოვიყენოთ ეს სახელი?","RS.ge",MessageBoxButtons.YesNo)==DialogResult.Yes)
                clients.CurrentRow!.Cells["Name"].Value=name;
        }
        catch(Exception e){if(!IsDisposed&&!cancel.IsCancellationRequested)MessageBox.Show(this,e.Message,"RS.ge");}
        finally{request=null;if(!IsDisposed)button.Text="RS.ge";}
    }

    void Presets()
    {
        if(Current is not Client c)return;
        using var form=new Form{Text=c.Name,ClientSize=new(730,420),StartPosition=FormStartPosition.CenterParent};
        var tabs=new TabControl{Dock=DockStyle.Fill};
        var save=new Button{Dock=DockStyle.Bottom,Text="გამოყენება",Height=34};
        form.Controls.Add(tabs);form.Controls.Add(save);
        DataGridView Add<T>(string title,List<T> rows,params string[] headers)
        {
            var page=new TabPage(title);
            tabs.TabPages.Add(page);
            var grid=Grid();
            page.Controls.Add(grid);
            grid.BindingContext=new();
            grid.AllowUserToAddRows=grid.AllowUserToDeleteRows=true;
            grid.DataSource=new BindingList<T>(rows);
            for(int i=0;i<headers.Length;i++)grid.Columns[i].HeaderText=headers[i];
            return grid;
        }
        var addresses=c.Addresses.Select(x=>x with {}).ToList();
        var contacts=c.Contacts.Select(x=>x with {}).ToList();
        var a=Add("მისამართები",addresses,"ნიშნული","ქალაქი","მისამართი");
        var b=Add("კონტაქტები",contacts,"ნიშნული","პირი","ტელეფონი","ელფოსტა");
        save.Click+=(_,_)=>{
            foreach(var g in new[]{a,b})
            {
                if(!g.EndEdit())return;
                g.BindingContext![g.DataSource!]!.EndCurrentEdit();
            }
            try
            {
                DirectoryStore.Encode(new ClientList{Records=[new Client{Id=c.Id,UpdatedUtc=DateTime.UtcNow,
                    Name="Validation",Addresses=addresses,Contacts=contacts}]});
            }
            catch(Exception e){MessageBox.Show(form,e.Message);return;}
            c.Addresses=addresses;c.Contacts=contacts;c.UpdatedUtc=DateTime.UtcNow;
            dirty=true;status.Text="* "+folder;form.Close();
        };
        form.ShowDialog(this);
    }
}
