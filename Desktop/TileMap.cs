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
    Places.Hit[]? nearby;
    int selected=-1;
    internal event Action<int>? MarkerPicked;
    static double OffsetX(double x){
        return x-Math.Round(x);
    }
    static double Wrap(double x)=>x-Math.Floor(x);
    internal void ShowSites(GLGOffice.Clients.Location origin,Places.Hit[] hits,int choice){
        SetPin((double)origin.Latitude!.Value,(double)origin.Longitude!.Value);
        nearby=hits;
        selected=choice;
        AccessibleName=L.Nearby+" • "+(L.English?"Arrow keys to pan, +/− to zoom":"ისრები და მასშტაბი +/−");
        foreach(var hit in hits){
            var (x,y)=XY((double)hit.Place.Latitude!.Value,(double)hit.Place.Longitude!.Value);
            while(zoom>0&&(Math.Abs(OffsetX(x-cx))*WorldPixels>Width/2-LogicalToDeviceUnits(30)
                ||Math.Abs(y-cy)*WorldPixels>Height/2-LogicalToDeviceUnits(47)))zoom--;
        }
        Invalidate();
    }
    internal void Highlight(int index){selected=index;Invalidate();}
    Point MarkerPoint(int i){
        var a=nearby![i].Place;
        var (x,y)=XY((double)a.Latitude!.Value,(double)a.Longitude!.Value);
        return new Point(ClientSize.Width/2+(int)Math.Round(OffsetX(x-cx)*WorldPixels),ClientSize.Height/2+(int)Math.Round((y-cy)*WorldPixels));
    }
    internal double Lat {get;private set;}
    internal double Lon {get;private set;}
    internal event Action? Picked;
    internal TileMap(){
        SetStyle(ControlStyles.Selectable,true);BorderStyle=BorderStyle.Fixed3D;
        Dock=DockStyle.Fill;DoubleBuffered=true;TabStop=true;AccessibleName=L.MapArrowKeysEnter;
        BackColor=Color.FromArgb(229,237,240);
        (cx,cy)=XY(41.693,44.801);
    }
    static (double,double) XY(double lat,double lon)=>((lon+180)/360,(1-Math.Asinh(Math.Tan(Math.Clamp(lat,-85.0511,85.0511)*Math.PI/180))/Math.PI)/2);
    internal void SetPin(double lat,double lon){
        Lat=lat;Lon=lon;pinned=true;zoom=17;(cx,cy)=XY(lat,lon);Invalidate();
    }
    internal void Zoom(int by){zoom=Math.Clamp(zoom+by,nearby==null?2:0,19);Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e)=>Zoom(Math.Sign(e.Delta));
    protected override void OnMouseDown(MouseEventArgs e){Focus();drag=e.Location;startX=cx;startY=cy;Capture=true;}
    protected override void OnMouseMove(MouseEventArgs e){
        if(drag is not Point p)return;
        cx=Wrap(startX-(e.X-p.X)/WorldPixels);cy=Math.Clamp(startY-(e.Y-p.Y)/WorldPixels,0,1);Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(e.Button==MouseButtons.Left&&drag is Point p&&Math.Abs(e.X-p.X)+Math.Abs(e.Y-p.Y)<5){
            if(nearby==null)Pin(e.X-ClientSize.Width/2,e.Y-ClientSize.Height/2);
            else for(int n=0;n<nearby.Length;n++){
                // Repeated clicks cycle through multiple sites sharing a coordinate.
                int i=(selected+1+n)%nearby.Length;
                var point=MarkerPoint(i);
                if(Math.Abs(e.X-point.X)<=LogicalToDeviceUnits(13)&&point.Y>=e.Y&&point.Y-e.Y<=LogicalToDeviceUnits(34)){
                    MarkerPicked?.Invoke(i);break;
                }
            }
        }
        drag=null;Capture=false;Invalidate();
    }
    internal void PinCenter()=>Pin(0,0);
    void Pin(int dx,int dy){
        if(nearby!=null)return;
        Lon=Wrap(cx+dx/WorldPixels)*360-180;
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
        cx=Wrap(cx);cy=Math.Clamp(cy,0,1);Invalidate();e.Handled=true;
    }
    void DrawPin(Graphics g,Point tip,Color color,string? number=null){
        float scale=DeviceDpi/96f;
        if(tip.X< -24*scale||tip.X>Width+24*scale||tip.Y<0||tip.Y>Height+40*scale)return;
        var state=g.Save();
        g.TranslateTransform(tip.X,tip.Y);
        g.ScaleTransform(scale,scale);
        using var pin=new GraphicsPath();
        pin.AddBezier(0,0,-2,-6,-12,-13,-12,-22);
        pin.AddArc(-12,-34,24,24,180,180);
        pin.AddBezier(12,-22,12,-13,2,-6,0,0);
        pin.CloseFigure();
        using var fill=new LinearGradientBrush(new Point(0,-35),new Point(0,0),ControlPaint.Light(color,.20f),color);
        using var border=new Pen(Color.FromArgb(72,49,48),1);
        using var edge=new Pen(Color.White,3){LineJoin=LineJoin.Round};
        g.DrawPath(edge,pin);
        g.FillPath(fill,pin);
        g.DrawPath(border,pin);
        if(number==null)g.FillEllipse(Brushes.White,-5,-27,10,10);
        g.Restore(state);
        if(number!=null){
            int size=LogicalToDeviceUnits(24);
            var r=new Rectangle(tip.X-size/2,tip.Y-LogicalToDeviceUnits(34),size,size);
            TextRenderer.DrawText(g,number,Office.Toolbar,r,Color.White,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var g=e.Graphics;
        int x0=(int)Math.Round(cx*WorldPixels)-ClientSize.Width/2,y0=(int)Math.Round(cy*WorldPixels)-ClientSize.Height/2;
        for(int x=(int)Math.Floor(x0/256d);x*256<x0+Width;x++)
        for(int y=Math.Max(0,y0/256);y<(1<<zoom)&&y*256<y0+Height;y++){
            int column=x&((1<<zoom)-1);
            string key=$"{zoom}/{column}/{y}.png";
            if(images.TryGetValue(key,out var image))g.DrawImageUnscaled(image,x*256-x0,y*256-y0);
            else if(drag==null&&queued.Add(key))LoadTile(key);
        }
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(nearby==null){
            int x=ClientSize.Width/2,y=ClientSize.Height/2;
            g.DrawLine(Pens.Black,x-6,y,x+6,y);
            g.DrawLine(Pens.Black,x,y-6,x,y+6);
        }
        if(pinned){
            var (x,y)=XY(Lat,Lon);
            DrawPin(g,new Point(ClientSize.Width/2+(int)Math.Round(OffsetX(x-cx)*WorldPixels),(int)Math.Round(y*WorldPixels)-y0),Color.FromArgb(192,28,38));
        }
        if(nearby!=null){
            void DrawSite(int i,Color color)=>DrawPin(g,MarkerPoint(i),color,i<99?(i+1).ToString():null);
            for(int i=0;i<nearby.Length;i++)if(i!=selected)DrawSite(i,Color.FromArgb(13,68,155));
            if(selected>=0&&selected<nearby.Length)DrawSite(selected,Color.FromArgb(0,103,51));
        }
        if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
        if(failed)TextRenderer.DrawText(g,L.PartOfTheMapIsUnavailable,Font,new Point(5,5),Color.DarkRed,Color.White);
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
