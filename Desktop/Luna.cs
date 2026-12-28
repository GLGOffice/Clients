using System.Drawing.Drawing2D;
using GLGOffice.Clients;

// The original Tag Colorizer masks by saturation. Preserve the alpha, silver
// fastener, edge and highlights of the actual 16 px and 32 px templates.
internal static class TagArt
{
    internal static Bitmap Paint(Color target,int size=16)
    {
        using var source=(Bitmap)(size==32?Art.Large("tag_red"):Art.Icon("tag_red"));
        var result=new Bitmap(source.Width,source.Height);
        double hue=target.GetHue()/360d, saturation=target.GetSaturation(), mid=target.GetBrightness();
        Color Tint(Color pixel)
        {
            if(pixel.A==0||pixel.GetSaturation()<=.15)return pixel;
            double l=pixel.GetBrightness();
            l=mid<.5?l*2*mid:l+(1-l)*(2*mid-1);
            double q=l<.5?l*(1+saturation):l+saturation-l*saturation;
            double p=2*l-q;
            int Channel(double t){
                t-=Math.Floor(t);
                double level=t<1d/6?p+(q-p)*6*t:t<.5?q:t<2d/3?p+(q-p)*(2d/3-t)*6:p;
                return Math.Clamp((int)(255*level+.5),0,255);
            }
            return Color.FromArgb(pixel.A,Channel(hue+1d/3),Channel(hue),Channel(hue-1d/3));
        }
        for(int y=0;y<source.Height;y++)for(int x=0;x<source.Width;x++)
            result.SetPixel(x,y,Tint(source.GetPixel(x,y)));
        return result;
    }
}

internal static class Luna
{
    public static readonly Color Blue=Color.FromArgb(64,123,194);
    public static readonly Color Green=Color.FromArgb(28,137,65);
    public static readonly Color Amber=Color.FromArgb(210,120,10);
    public static readonly Color Red=Color.FromArgb(182,43,24);
    public static readonly Color Slate=Color.FromArgb(101,112,134);
    internal static Color Mix(Color a,Color b,int percent) => Color.FromArgb(
        (a.R*(100-percent)+b.R*percent)/100,(a.G*(100-percent)+b.G*percent)/100,(a.B*(100-percent)+b.B*percent)/100);

    internal static void Shine(Graphics g,Rectangle r,Color start,Color upper,Color lower,Color end)
    {
        if(r.Width<=0||r.Height<=0)return;
        using var brush=new LinearGradientBrush(r,start,end,LinearGradientMode.Vertical){
            InterpolationColors=new ColorBlend{
                Colors=[start,upper,lower,end],Positions=[0f,.46f,.5f,1f]
            }};
        g.FillRectangle(brush,r);
    }
    internal static void Chrome(Graphics g,Rectangle r,bool gold=false)
    {
        if(gold)Shine(g,r,Color.FromArgb(255,254,230),Color.FromArgb(255,232,164),
            Color.FromArgb(255,206,104),Color.FromArgb(255,230,150));
        else Shine(g,r,Color.FromArgb(248,252,255),Color.FromArgb(220,235,253),
            Color.FromArgb(204,224,249),Color.FromArgb(224,237,253));
    }
    internal static void Rim(Graphics g,Rectangle r,Color color)
    {
        if(r.Width<=3||r.Height<=3)return;
        using var edge=new Pen(color);
        g.DrawRectangle(edge,r.X,r.Y,r.Width-1,r.Height-1);
        g.DrawLine(Pens.White,r.X+1,r.Y+1,r.Right-2,r.Y+1);
        g.DrawLine(Pens.White,r.X+1,r.Y+1,r.X+1,r.Bottom-2);
    }
    internal static void Dot(Graphics g,Rectangle spot,Color color)
    {
        var previous=g.SmoothingMode;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var brush=new LinearGradientBrush(spot,Mix(color,Color.White,68),color,LinearGradientMode.Vertical);
        using var edge=new Pen(Mix(color,Color.Black,30));
        g.FillEllipse(brush,spot);
        g.DrawEllipse(edge,spot);
        g.FillEllipse(Brushes.White,spot.X+spot.Width/4,spot.Y+spot.Height/6,spot.Width/3,spot.Height/3);
        g.SmoothingMode=previous;
    }
    internal static void StyleTabs(TabControl tabs)
    {
        if(Office.Contrast)return;
        tabs.DrawMode=TabDrawMode.OwnerDrawFixed;
        tabs.Padding=new Point(7,5);
        tabs.DrawItem+=(_,e)=>{
            if(e.Index<0||e.Index>=tabs.TabCount)return;
            var page=tabs.TabPages[e.Index];
            var g=e.Graphics;var r=e.Bounds;
            bool active=e.Index==tabs.SelectedIndex;
            int px(int n)=>tabs.LogicalToDeviceUnits(n);
            if(active){
                g.FillRectangle(SystemBrushes.Window,r);
                using var gold=new SolidBrush(Color.FromArgb(248,164,25));
                g.FillRectangle(gold,r.Left,r.Top,r.Width,px(3));
            }else Chrome(g,r);
            int left=r.Left+px(3);
            if(Art.Icons.Images.ContainsKey(page.ImageKey)){
                int side=px(16);
                Art.Icons.Draw(g,left,r.Top+(r.Height-side)/2,side,side,Art.Icons.Images.IndexOfKey(page.ImageKey));
                left+=px(17);
            }
            TextRenderer.DrawText(g,page.Text,tabs.Font,Rectangle.FromLTRB(left,r.Top+1,r.Right+2,r.Bottom),
                Office.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
            if(active&&tabs.Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(r,-3,-3));
        };
    }

    internal static void Headings(ListView list)
    {
        if(Office.Contrast)return;
        list.OwnerDraw=true;
        list.DrawColumnHeader+=(_,e)=>{
            var r=e.Bounds;
            Chrome(e.Graphics,r);
            using var edge=new Pen(Office.Edge);
            e.Graphics.DrawLine(edge,r.Right-1,r.Y,r.Right-1,r.Bottom);
            e.Graphics.DrawLine(edge,r.X,r.Bottom-1,r.Right,r.Bottom-1);
            e.Graphics.DrawLine(Pens.White,r.Left,r.Y,r.Left,r.Bottom-2);
            TextRenderer.DrawText(e.Graphics,e.Header?.Text,list.Font,Rectangle.Inflate(r,-4,0),Office.Ink,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
        };
        list.DrawItem+=(_,e)=>e.DrawDefault=true;
        list.DrawSubItem+=(_,e)=>e.DrawDefault=true;
    }
}

internal sealed class ClassicRenderer(ProfessionalColorTable colors):ToolStripProfessionalRenderer(colors)
{
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        if(e.ToolStrip is ToolStripDropDown or MenuStrip){base.OnRenderToolStripBackground(e);return;}
        var r=e.ToolStrip.ClientRectangle;
        Luna.Chrome(e.Graphics,r);
        e.Graphics.DrawLine(Pens.White,0,0,r.Width,0);
    }
}

// Keep native Button keyboard, default action and accessibility semantics.
internal class RaisedButton : Button
{
    bool over,down;
    internal Color? Tint;
    internal bool ShowDot;
    internal bool Quiet;
    internal RaisedButton(){UseMnemonic=false;DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;down=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Office.Contrast){base.OnPaint(e);return;}
        var g=e.Graphics;var r=ClientRectangle;
        int Px(int n)=>LogicalToDeviceUnits(n);
        bool hot=Enabled&&(over||Focused);
        if(Quiet&&!hot&&Tint is Color highlight){
            Luna.Shine(g,r,Luna.Mix(Color.White,highlight,22),Luna.Mix(Color.White,highlight,42),
                Luna.Mix(Color.White,highlight,58),Luna.Mix(Color.White,highlight,33));
            Luna.Rim(g,r,Luna.Mix(highlight,Office.Ink,20));
        }
        if(hot||!Quiet){
            Color rim;
            if(hot){
                Luna.Chrome(g,r,true);
                rim=Color.FromArgb(199,124,15);
            }else if(Tint is Color c){
                Luna.Shine(g,r,Luna.Mix(Color.White,c,3),Luna.Mix(Color.White,c,13),
                    Luna.Mix(Color.White,c,23),Luna.Mix(Color.White,c,10));
                rim=Luna.Mix(Office.Edge,c,55);
            }else{
                Luna.Shine(g,r,Color.White,Color.FromArgb(244,248,255),Color.FromArgb(216,230,249),Color.FromArgb(243,248,254));
                rim=Color.FromArgb(83,123,176);
            }
            Luna.Rim(g,r,Enabled?rim:SystemColors.ControlDark);
        }
        int w=Image!=null?Px(16):ShowDot?Px(9):0;
        int tw=TextRenderer.MeasureText(g,Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;
        int x=Quiet?Px(3):Math.Max(Px(4),(Width-tw-w-(w>0?Px(5):0))/2);
        if(down&&over)x++;
        if(w>0){
            var rect=new Rectangle(x,(Height-w)/2,w,w);
            if(Image!=null){
                if(Enabled)g.DrawImage(Image,rect);else ControlPaint.DrawImageDisabled(g,Image,x,rect.Top,BackColor);
            }else Luna.Dot(g,rect,Tint??Luna.Blue);
            x+=w+Px(5);
        }
        if(Text.Length>0)TextRenderer.DrawText(g,Text,Font,new Rectangle(x,0,Math.Max(0,Width-x-Px(3)),Height),
            !Enabled?SystemColors.GrayText:Office.Ink,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
            TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(r,-3,-3));
    }
}
