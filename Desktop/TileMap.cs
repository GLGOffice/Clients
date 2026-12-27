using System.Drawing.Drawing2D;

internal sealed class TileMap:Panel
{
    readonly Dictionary<string,Image> images=new();
    readonly HashSet<string> queued=[];
    readonly CancellationTokenSource lifetime=new();
    readonly SemaphoreSlim slots=new(2);
    readonly string cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GLGOffice","Clients","tiles");
    int zoom=13;
    double cx,cy;
    double WorldPixels=>256d*(1<<zoom);
    Point? drag;
    double startX,startY;
    bool pinned,failed;
    internal double Lat {get;private set;}
    internal double Lon {get;private set;}
    internal event Action? Picked;
    internal TileMap(){
        SetStyle(ControlStyles.Selectable,true);BorderStyle=BorderStyle.Fixed3D;
        Dock=DockStyle.Fill;DoubleBuffered=true;TabStop=true;AccessibleName="რუკა • ისრები, +, −, Enter";
        BackColor=Color.FromArgb(229,237,240);
        (cx,cy)=XY(41.693,44.801);
    }
    static (double,double) XY(double lat,double lon)=>((lon+180)/360,(1-Math.Asinh(Math.Tan(Math.Clamp(lat,-85.0511,85.0511)*Math.PI/180))/Math.PI)/2);
    internal void SetPin(double lat,double lon){
        Lat=lat;Lon=lon;pinned=true;zoom=17;(cx,cy)=XY(lat,lon);Invalidate();
    }
    internal void Zoom(int by){zoom=Math.Clamp(zoom+by,2,19);Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e)=>Zoom(Math.Sign(e.Delta));
    protected override void OnMouseDown(MouseEventArgs e){Focus();drag=e.Location;startX=cx;startY=cy;Capture=true;}
    protected override void OnMouseMove(MouseEventArgs e){
        if(drag is not Point p)return;
        cx=Math.Clamp(startX-(e.X-p.X)/WorldPixels,0,1);cy=Math.Clamp(startY-(e.Y-p.Y)/WorldPixels,0,1);Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(drag is Point p&&Math.Abs(e.X-p.X)+Math.Abs(e.Y-p.Y)<5)Pin(e.X-Width/2,e.Y-Height/2);
        drag=null;Capture=false;Invalidate();
    }
    internal void PinCenter()=>Pin(0,0);
    void Pin(int dx,int dy){
        Lon=Math.Clamp(cx+dx/WorldPixels,0,1)*360-180;
        Lat=Math.Atan(Math.Sinh(Math.PI*(1-2*Math.Clamp(cy+dy/WorldPixels,0,1))))*180/Math.PI;
        pinned=true;Invalidate();Picked?.Invoke();
    }
    protected override bool IsInputKey(Keys key)=>key is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter||base.IsInputKey(key);
    protected override void OnKeyDown(KeyEventArgs e){
        switch(e.KeyCode){
            case Keys.Left:cx-=40/WorldPixels;break;case Keys.Right:cx+=40/WorldPixels;break;
            case Keys.Up:cy-=40/WorldPixels;break;case Keys.Down:cy+=40/WorldPixels;break;
            case Keys.Add:case Keys.Oemplus:Zoom(1);break;case Keys.Subtract:case Keys.OemMinus:Zoom(-1);break;
            case Keys.Enter:PinCenter();break;default:base.OnKeyDown(e);return;
        }
        cx=Math.Clamp(cx,0,1);cy=Math.Clamp(cy,0,1);Invalidate();e.Handled=true;
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var g=e.Graphics;
        int x0=(int)Math.Round(cx*WorldPixels)-Width/2,y0=(int)Math.Round(cy*WorldPixels)-Height/2;
        for(int x=Math.Max(0,x0/256);x<(1<<zoom)&&x*256<x0+Width;x++)
        for(int y=Math.Max(0,y0/256);y<(1<<zoom)&&y*256<y0+Height;y++){
            string key=$"{zoom}/{x}/{y}.png";
            if(images.TryGetValue(key,out var image))g.DrawImageUnscaled(image,x*256-x0,y*256-y0);
            else if(drag==null&&queued.Add(key))LoadTile(key);
        }
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.DrawLine(Pens.Black,Width/2-6,Height/2,Width/2+6,Height/2);
        g.DrawLine(Pens.Black,Width/2,Height/2-6,Width/2,Height/2+6);
        if(pinned){
            var (x,y)=XY(Lat,Lon);
            int a=(int)(x*WorldPixels)-x0,b=(int)(y*WorldPixels)-y0;
            g.FillEllipse(Brushes.Crimson,a-7,b-7,14,14);g.DrawEllipse(Pens.White,a-7,b-7,14,14);
        }
        if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
        if(failed)TextRenderer.DrawText(g,"რუკის ნაწილი მიუწვდომელია",Font,new Point(5,5),Color.DarkRed,Color.White);
    }
    internal bool IsReady=>queued.Count>0&&(failed||queued.Count==images.Count);
    async void LoadTile(string key){
        var token=lifetime.Token;
        try{
            await slots.WaitAsync(token);
            try{
                string file=Path.Combine(cache,key.Replace('/','-'));
                byte[] bytes;
                if(File.Exists(file)&&File.GetLastWriteTimeUtc(file)>DateTime.UtcNow.AddDays(-7))bytes=await File.ReadAllBytesAsync(file,token);
                else{
                    string root=Environment.GetEnvironmentVariable("GLGOFFICE_TILES")??"https://tile.openstreetmap.org";
                    bytes=await Geography.Http.GetByteArrayAsync(root.TrimEnd('/')+"/"+key,token);
                    Directory.CreateDirectory(cache);await File.WriteAllBytesAsync(file,bytes,token);
                }
                if(token.IsCancellationRequested)return;
                using var stream=new MemoryStream(bytes);using var bitmap=Image.FromStream(stream);
                if(images.Count>=100){var first=images.Keys.First();images[first].Dispose();images.Remove(first);queued.Remove(first);}
                images[key]=new Bitmap(bitmap);Invalidate();
            }finally{slots.Release();}
        }catch(Exception){if(!token.IsCancellationRequested){failed=true;Invalidate();}}
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!lifetime.IsCancellationRequested){lifetime.Cancel();foreach(var image in images.Values)image.Dispose();}
        base.Dispose(disposing);
    }
}
