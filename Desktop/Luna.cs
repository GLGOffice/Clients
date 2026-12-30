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

internal static partial class Luna
{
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
            // The gold top rule is outside the common image and text rectangle.
            r=Rectangle.FromLTRB(r.Left,r.Top+px(2),r.Right,r.Bottom);
            int left=r.Left+px(3);
            if(Art.Icons.Images.ContainsKey(page.ImageKey)){
                int side=px(16);
                Art.Icons.Draw(g,left,CenterY(r,side),side,side,Art.Icons.Images.IndexOfKey(page.ImageKey));
                left+=px(17);
            }
            TextRenderer.DrawText(g,page.Text,tabs.Font,Rectangle.FromLTRB(left,r.Top,r.Right+2,r.Bottom),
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
