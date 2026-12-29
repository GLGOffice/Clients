using System.Drawing.Drawing2D;

// The palette only affects chrome. Native controls keep system metrics, keyboard
// cues and system selection colors. In high contrast, defer to Windows throughout.
internal static class Office
{
    internal static bool Contrast=>Luna.Contrast;
    internal static Color Ink=>Luna.Ink;
    internal static Color Subtle=>Luna.Subtle;
    internal static Color Edge=>Luna.Edge;
    internal static Color Paper=>Luna.Paper;
    internal static Color Wash=>Luna.Wash;
    internal static Color PanelColor=>Luna.PanelColor;
    internal static Font Body=>Luna.Body;
    internal static Font Bold=>Luna.Bold;
    internal static Font Toolbar=>Luna.Toolbar;
    internal static Font Heading=>Luna.Heading;
    internal static ToolStripRenderer Renderer=>Luna.Renderer;

    internal static Button Button(string text,string icon,int width=115) => new RaisedButton{
        Text=text, Image=Art.Icon(icon), Width=width, Height=29, AutoEllipsis=true,
        TextImageRelation=TextImageRelation.ImageBeforeText, UseVisualStyleBackColor=true,
        ForeColor=SystemColors.ControlText, Font=Toolbar, AccessibleName=text
    };

    internal static void Dress(ListView list)
    {
        Luna.Headings(list);
        list.SmallImageList=Art.Rows;
        list.Font=Body;
        list.ShowItemToolTips=true;
        list.BorderStyle=BorderStyle.FixedSingle;
    }
    internal static void Stripe(ListView list,ListViewItem item)
    {
        if(!Contrast && list.Items.Count%2!=0)item.BackColor=Wash;
        list.Items.Add(item);
    }

    internal static Icon WindowIcon(string name)
    {
        using var stream=new MemoryStream();
        using var writer=new BinaryWriter(stream);
        using var bitmap=Art.Large(name);
        using var pixels=new MemoryStream();
        bitmap.Save(pixels,System.Drawing.Imaging.ImageFormat.Png);
        writer.Write((short)0); writer.Write((short)1); writer.Write((short)1);
        writer.Write((byte)32);writer.Write((byte)32);writer.Write((short)0);
        writer.Write((short)1);writer.Write((short)32);
        writer.Write((int)pixels.Length);writer.Write(22);
        pixels.WriteTo(stream);
        stream.Position=0;
        using var icon=new Icon(stream);
        return (Icon)icon.Clone();
    }
    internal static readonly Icon AppIcon=WindowIcon("group");
}

// A classic pane caption or pale raised command surface.
internal sealed class Band : Panel
{
    readonly bool dark;
    internal Band(bool dark=false)
    {
        this.dark=dark;
        DoubleBuffered=true;
        ResizeRedraw=true;
        BackColor=dark?SystemColors.ActiveCaption:Office.PanelColor;
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if(Office.Contrast || ClientSize.Width<1 || ClientSize.Height<1){base.OnPaintBackground(e);return;}
        Luna.Band(e.Graphics,ClientRectangle,dark);
    }

    internal static (Band,Label) Caption(string text,string icon)
    {
        var bar=new Band(true){Dock=DockStyle.Top,Height=35,Padding=new Padding(6,3,5,4)};
        var label=new Label{AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,
            UseMnemonic=false,Font=Office.Heading,Dock=DockStyle.Fill,Text=text,BackColor=Color.Transparent,
            ForeColor=Office.Contrast?SystemColors.ActiveCaptionText:Color.White};
        bar.Controls.AddRange([label,new PictureBox{Width=26,Dock=DockStyle.Left,
            BackColor=Color.Transparent,Image=Art.Icon(icon),SizeMode=PictureBoxSizeMode.CenterImage}]);
        return (bar,label);
    }
}
