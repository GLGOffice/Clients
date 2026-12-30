using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly Button registryButton=Office.Button(RegistryDialog.Command,"world",200);
    readonly ToolStripMenuItem autoNames=new(L.English?"Auto-fill blank names from RS.ge":"ცარიელი სახელის შევსება RS.ge-დან",Art.Icon("magnifier")){
        CheckOnClick=true,Checked=true
    };
    readonly System.Windows.Forms.Timer lookupDelay=new(){Interval=800};
    CancellationTokenSource? request;
    Func<string,CancellationToken,Task<TaxpayerInfo>> lookupTaxpayer=new TaxpayerLookup().GetAsync;
    void InstallLookup()
    {
        Luna.LookupState(rs,false,lookupIcon,lookupTips);
        lookupTips.SetToolTip(registryButton,RegistryDialog.Hint+" (Alt+G)");
        registryButton.Click+=(_,_)=>Run(FindInRegistry);
        rs.Click+=async(_,_)=>{
            lookupDelay.Stop();
            if(request!=null){StopLookup();return;}
            await FetchTaxpayer(false);
        };
        autoNames.CheckedChanged+=(_,_)=>{if(!autoNames.Checked)StopLookup();};
        lookupDelay.Tick+=async(_,_)=>{
            lookupDelay.Stop();
            if(CanAutoFill())await FetchTaxpayer(true);
        };
        Disposed+=(_,_)=>{
            lookupDelay.Dispose();
            request?.Cancel();
            lookupTips.Dispose();lookupIcon.Dispose();cancelIcon.Dispose();
        };
    }

    bool CanAutoFill()=>autoNames.Checked&&current!=null&&identityEditor.Visible&&
        string.IsNullOrWhiteSpace(legal.Text)&&RegistrySearch.IsTaxId(vat.Text.Trim())&&
        !db.Clients.Records.Any(c=>c!=current&&c.TaxId?.Trim()==vat.Text.Trim());
    void QueueLookup()
    {
        StopLookup();
        if(vat.Focused&&CanAutoFill())lookupDelay.Start();
    }
    void StopLookup()
    {
        lookupDelay.Stop();
        if(request==null)return;
        var old=request;
        request=null;
        old.Cancel();
        if(!IsDisposed)Luna.LookupState(rs,false,lookupIcon,lookupTips);
    }
    void ActivateLookup()
    {
        if(current==null||browser.Visible||!FinishField(true))return;
        if(!identityEditor.Visible)EditIdentity(true,false);
        rs.Focus();
        rs.PerformClick();
    }

    static Image TaxpayerIcon(string key)=>Art.Icon(key switch {
        "Client"=>"building","Register"=>"application_view_detail","Help"=>"help","Bank"=>"book_open",
        "Time"=>"calendar","World"=>"world","Address"=>"house","Locked"=>"key","File"=>"application_view_list",
        "Find"=>"magnifier","OK"=>"accept","Cancel"=>"cancel",
        "SelectBlanks"=>"table_select_all","ClearSelection"=>"table_row_delete",
        "Insert"=>"table_row_insert","Replace"=>"table_replace",
        "Same"=>"table_relationship","Missing"=>"table_select",
        _=>throw new ArgumentOutOfRangeException(nameof(key))
    });

    async Task FetchTaxpayer(bool automatic)
    {
        var original=current;
        if(original==null||request!=null)return;
        using var cancel=request=new();
        Luna.LookupState(rs,true,cancelIcon,lookupTips);
        string id=vat.Text,before=legal.Text;
        try{
            bool Stale()=>IsDisposed||cancel.IsCancellationRequested||current!=original||
                id!=vat.Text||before!=legal.Text||!identityEditor.Visible||browser.Visible;
            var found=await lookupTaxpayer(id,cancel.Token);
            if(Stale()||found.TaxId!=id.Trim())return;
            if(automatic){
                if(!CanAutoFill())return;
                legal.Text=found.FullName;
                Rebuild();
                status.Text=L.English?"RS.ge • Check the suggested name before saving":"RS.ge • შენახვამდე გადაამოწმეთ სახელი";
                return;
            }
            var review=TaxpayerReview.ForClient(original,found);
            using var dialog=new TaxpayerDialog(review,TaxpayerIcon,Office.AppIcon);
            if(dialog.ShowDialog(this)!=DialogResult.OK||Stale())return;
            int changed=review.ApplyTo(original,dialog.Selected);
            if(changed==0)return;
            // Refresh even for metadata-only changes and keep the save/discard workflow.
            Touch();
            SelectEntity(original);
            Rebuild();
            status.Text=L.English?$"RS.ge • {changed} updated • Ctrl+S to save":$"RS.ge • განახლდა {changed} ველი • შენახვა Ctrl+S";
        }catch(Exception ex){
            if(IsDisposed||cancel.IsCancellationRequested)return;
            if(automatic)status.Text=L.English?"RS.ge • Enter a name or search the registry (Alt+G)":
                "RS.ge • შეიყვანეთ სახელი ან მოძებნეთ რეესტრში (Alt+G)";
            else MessageBox.Show(this,ex.Message,"RS.ge",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }finally{
            if(request==cancel){
                request=null;
                if(!IsDisposed)Luna.LookupState(rs,false,lookupIcon,lookupTips);
            }
        }
    }

    static Image RegistryIcon(string key)=>Art.Icon(key switch{
        "World"=>"world","Find"=>"magnifier","OK"=>"accept","Cancel"=>"cancel",
        "Up"=>"arrow_up","Down"=>"arrow_down",_=>throw new ArgumentException(key)
    });
    void FindInRegistry()
    {
        if(current is not {} client||browser.Visible)return;
        StopLookup();
        string term=string.IsNullOrWhiteSpace(client.Name)?vat.Text:client.Name;
        using var dialog=new RegistryDialog(term,RegistryIcon,Office.AppIcon);
        if(dialog.ShowDialog(this)!=DialogResult.OK||dialog.Accepted is not {} chosen||current!=client)return;
        ApplyRegistry(client,chosen);
    }
    void ApplyRegistry(Client client,RegistryEntity chosen)
    {
        if(db.Clients.Records.FirstOrDefault(c=>c!=client&&c.TaxId?.Trim()==chosen.TaxId) is {} duplicate)
            throw new InvalidDataException(L.DuplicateVATID+duplicate.Name);
        if(!string.IsNullOrWhiteSpace(client.TaxId)&&client.TaxId!=chosen.TaxId&&
            MessageBox.Show(this,(L.English?"Replace name and VAT ID?":"შეიცვალოს სახელი და ს/კ?")+
            Environment.NewLine+client+Environment.NewLine+"→ "+chosen.Name+"  ·  "+chosen.TaxId,
            RegistryDialog.Command,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        StopLookup();
        vat.Text=chosen.TaxId;
        legal.Text=chosen.Name;
        StopLookup();
        Rebuild();
        if(identityEditor.Visible){legal.Focus();legal.SelectAll();}
    }
}
