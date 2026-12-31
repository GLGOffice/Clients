using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using GLGOffice.Clients;

internal static class LogoImage
{
    internal static Bitmap Decode(byte[] png,int bound)
    {
        ClientLogo.CheckPng(png);
        using var stream=new MemoryStream(png,false);
        using var image=Image.FromStream(stream);
        return Fit(image,bound);
    }

    static Bitmap Fit(Image image,int bound)
    {
        double scale=Math.Min(1,(double)bound/Math.Max(image.Width,image.Height));
        var bitmap=new Bitmap(Math.Max(1,(int)Math.Round(image.Width*scale)),Math.Max(1,(int)Math.Round(image.Height*scale)));
        using var g=Graphics.FromImage(bitmap);
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.DrawImage(image,new Rectangle(Point.Empty,bitmap.Size));
        return bitmap;
    }

    internal static byte[] Import(string path)
    {
        using var source=File.OpenRead(path);
        if(source.Length>12*1024*1024)throw new InvalidDataException("12 MB");
        using var image=Image.FromStream(source);
        if((image.RawFormat.Guid!=ImageFormat.Jpeg.Guid&&image.RawFormat.Guid!=ImageFormat.Png.Guid)||
            (long)image.Width*image.Height>24_000_000)throw new InvalidDataException("PNG / JPEG • 24 MP");
        using var normalized=Fit(image,224);
        using var buffer=new MemoryStream();
        normalized.Save(buffer,ImageFormat.Png);
        var png=buffer.ToArray();
        ClientLogo.CheckPng(png);
        return png;
    }
}

internal sealed partial class DirectoryForm
{
    readonly Dictionary<string,byte[]> pendingLogos=[];
    readonly Button logoButton=new(){Dock=DockStyle.Left,Width=78,AccessibleName=L.Logo,Visible=false,UseVisualStyleBackColor=true};
    CancellationTokenSource? loadingLogo;
    Func<byte[]> Resolve(ClientLogo logo){
        var data=logo.Data??(logo.Href==null?null:pendingLogos.GetValueOrDefault(logo.Href));
        var root=folder!;
        return ()=>data??ClientLogo.ReadFile(root,logo.Href!);
    }

    async void ShowLogo(Client? client)
    {
        loadingLogo?.Cancel();
        logoButton.Image?.Dispose();
        logoButton.Image=null;
        var owner=client?.LogoOwner(db.Clients.Records);
        logoButton.Visible=owner!=null;
        if(owner?.Logo is not {} logo)return;
        using var request=loadingLogo=new CancellationTokenSource();
        var load=Resolve(logo);
        string label=L.Logo+" • "+owner.Name;
        try{
            int size=LogicalToDeviceUnits(66);
            var image=await Task.Run(()=>LogoImage.Decode(load(),size),request.Token);
            if(request.IsCancellationRequested||IsDisposed){image.Dispose();return;}
            logoButton.Image=image;
        }catch(OperationCanceledException){return;}
        catch(Exception){
            if(IsDisposed||request.IsCancellationRequested)return;
            logoButton.Image=Art.Icon("bullet_error");
            label+=" • "+L.LogoUnavailable;
        }finally{if(loadingLogo==request)loadingLogo=null;}
        lookupTips.SetToolTip(logoButton,label);
        logoButton.AccessibleName=label;
    }

    void EditLogo()
    {
        if(CommandClient is not {} target||folder==null)return;
        var ancestor=db.Clients.Records.Find(c=>c.Id==target.ParentId)?.LogoOwner(db.Clients.Records);
        using var dialog=new LogoDialog(target,ancestor,target.Logo is {} own?Resolve(own):null,
            ancestor?.Logo is {} parentLogo?Resolve(parentLogo):null);
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        if(dialog.Result?.Href==target.Logo?.Href&&
           (dialog.Result?.Data==null?target.Logo?.Data==null:target.Logo?.Data?.SequenceEqual(dialog.Result.Data)==true))return;
        if(dialog.Result?.Href is string name)pendingLogos[name]=dialog.Bytes!;
        target.Logo=dialog.Result;
        ProfileChanged(target);
    }

    void SaveLogos(string path){
        foreach(var client in db.Clients.Records){
            if(client.Logo?.Href is not string name||!pendingLogos.TryGetValue(name,out var data))continue;
            string file=Path.Combine(path,name);
            if(File.Exists(file))ClientLogo.ReadFile(path,name);
            else DirectoryStore.Atomic(file,data);
        }
    }
}

internal sealed class LogoDialog : Form
{
    internal readonly RadioButton Inherit=new(){AutoSize=true};
    internal readonly RadioButton Embed=new(){Text=L.English?"Embed in Clients.xml (Base64)":"Clients.xml-ში ჩასმა (Base64)",AutoSize=true};
    internal readonly RadioButton Link=new(){Text=L.English?"Link a separate PNG file":"ცალკე PNG ფაილის მიბმა",AutoSize=true};
    readonly PictureBox preview=new(){Dock=DockStyle.Fill,BackColor=Office.Paper,BorderStyle=BorderStyle.FixedSingle,SizeMode=PictureBoxSizeMode.Zoom};
    readonly Label info=new(){AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Bottom,Height=42,ForeColor=Office.Subtle};
    readonly Button apply=Office.Button(L.Apply,"accept",130);
    readonly Button browse=Office.Button(L.English?"Choose image…":"სურათის არჩევა…","folder",190);
    readonly string inherited;
    readonly Label description=new(){AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,Height=28,Width=317,Font=Office.Bold};
    readonly string targetName,parentName;
    Bitmap? ownImage,parentImage;
    byte[]? inheritedBytes;
    int generation;
    internal byte[]? Bytes {get;private set;}
    internal ClientLogo? Result {get;private set;}

    internal LogoDialog(Client client,Client? owner,Func<byte[]>? load,Func<byte[]>? parentLoad=null)
    {
        Text=L.Logo+"   —   "+client.Name;
        Icon=Office.AppIcon;Font=Office.Body;AutoScaleMode=AutoScaleMode.Dpi;
        BackColor=Office.PanelColor;FormBorderStyle=FormBorderStyle.FixedDialog;ShowInTaskbar=MaximizeBox=MinimizeBox=false;
        StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(556,258);Padding=new Padding(11);
        inherited=client.ParentId.HasValue?(L.English?"Use parent’s logo":"მშობლის ლოგოს გამოყენება"):(L.English?"No logo":"ლოგოს გარეშე");
        Inherit.Text=inherited;
        var options=new FlowLayoutPanel{Dock=DockStyle.Right,Width=340,Padding=new Padding(14,1,0,0),FlowDirection=FlowDirection.TopDown,WrapContents=false};
        targetName=client.Name;
        parentName=owner==null?targetName:(L.English?"Inherited from ":"მემკვიდრეობით • ")+owner.Name;
        options.Controls.AddRange([description,Inherit,Embed,Link,browse]);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=38,FlowDirection=FlowDirection.RightToLeft};
        var cancel=Office.Button(L.Cancel,"cancel");cancel.DialogResult=DialogResult.Cancel;
        buttons.Controls.AddRange([cancel,apply]);
        Controls.AddRange([preview,options,info,buttons]);
        AcceptButton=apply;CancelButton=cancel;
        Inherit.Checked=client.Logo==null;Link.Checked=client.Logo?.Href!=null;Embed.Checked=client.Logo?.Data!=null;
        foreach(var option in new[]{Inherit,Embed,Link})option.CheckedChanged+=(_,_)=>UpdateState();
        browse.Click+=(_,_)=>{
            using var picker=new OpenFileDialog{Filter="PNG / JPEG|*.png;*.jpg;*.jpeg",Title=L.Logo};
            if(picker.ShowDialog(this)==DialogResult.OK)LoadImage(()=>LogoImage.Import(picker.FileName),true);
        };
        apply.Click+=(_,_)=>{
            if(!Inherit.Checked&&Bytes==null)return;
            Result=Inherit.Checked?null:Link.Checked?new ClientLogo{Href=ClientLogo.FileName(Bytes!)}:new ClientLogo{Data=Bytes};
            DialogResult=DialogResult.OK;
        };
        FormClosed+=(_,_)=>{generation++;preview.Image=null;ownImage?.Dispose();parentImage?.Dispose();};
        Shown+=async (_,_)=>{
            if(load!=null)LoadImage(load,false);
            if(parentLoad==null)return;
            try{
                var png=await Task.Run(parentLoad);
                if(IsDisposed||!Visible)return;
                parentImage=LogoImage.Decode(png,224);
                inheritedBytes=png;
                UpdateState();
            }catch(Exception){
                if(!IsDisposed&&Inherit.Checked)info.Text=L.LogoUnavailable;
            }
        };
        UpdateState();
    }

    internal async void LoadImage(Func<byte[]> read,bool picked)
    {
        int ticket=++generation;
        browse.Enabled=apply.Enabled=false;
        try{
            var bytes=await Task.Run(read);
            if(IsDisposed||ticket!=generation)return;
            var image=LogoImage.Decode(bytes,224);
            ownImage?.Dispose();ownImage=image;Bytes=bytes;
            if(picked&&Inherit.Checked)Embed.Checked=true;
            UpdateState();
        }catch(Exception){
            if(IsDisposed||ticket!=generation)return;
            info.Text=L.LogoUnavailable;
        }finally{
            if(!IsDisposed&&ticket==generation){browse.Enabled=true;apply.Enabled=Inherit.Checked||Bytes!=null;}
        }
    }

    void UpdateState()
    {
        preview.Image=Inherit.Checked?parentImage:ownImage??parentImage;
        description.Text=Inherit.Checked?parentName:targetName;
        Bytes??=inheritedBytes;
        apply.Enabled=browse.Enabled&&(Inherit.Checked||Bytes!=null);
        info.Text=Inherit.Checked?inherited:Link.Checked?
            (L.English?"A portable PNG is saved beside Clients.xml and synced with it.":"PNG შეინახება და დასინქრონდება Clients.xml-თან ერთად."):
            (L.English?"The image travels inside the directory.":"სურათი ინახება კლიენტების ფაილში.");
        if(Bytes!=null&&!Inherit.Checked)info.Text+=$"   •   {Bytes.Length/1024d:0.0} KB";
    }
}
