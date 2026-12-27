using System.Drawing.Drawing2D;

// The palette only affects chrome. Native controls keep system metrics, keyboard
// cues and system selection colors. In high contrast, defer to Windows throughout.
internal static class Office
{
    internal static bool Contrast => SystemInformation.HighContrast;
    internal static Color Ink => Contrast ? SystemColors.WindowText : Color.FromArgb(31,55,85);
    internal static Color Subtle => Contrast ? SystemColors.WindowText : Color.FromArgb(74,96,122);
    internal static Color Edge => Contrast ? SystemColors.WindowFrame : Color.FromArgb(113,149,194);
    internal static Color Paper => SystemColors.Window;
    internal static Color Wash => Contrast ? Paper : Color.FromArgb(242,247,253);
    internal static Color PanelColor => Contrast ? SystemColors.Control : Color.FromArgb(190,214,244);
    internal static readonly Font Body=new("Segoe UI",9.75f);
    internal static readonly Font Bold=new("Segoe UI",9.75f,FontStyle.Bold);
    internal static readonly Font Toolbar=new("Segoe UI",9.25f);
    internal static readonly Font Heading=new("Segoe UI",12.5f,FontStyle.Bold);

    internal static readonly ToolStripRenderer Renderer = Contrast ? new ToolStripSystemRenderer() :
        new ClassicRenderer(new Palette()){RoundedEdges=false};

    sealed class Palette:ProfessionalColorTable
    {
        public override Color ToolStripGradientBegin=>Color.FromArgb(250,253,255);
        public override Color ToolStripGradientMiddle=>Color.FromArgb(223,235,250);
        public override Color ToolStripGradientEnd=>Color.FromArgb(194,214,239);
        public override Color ToolStripBorder=>Edge;
        public override Color MenuStripGradientBegin=>Color.FromArgb(244,249,255);
        public override Color MenuStripGradientEnd=>Color.FromArgb(217,230,247);
        public override Color StatusStripGradientBegin=>ToolStripGradientBegin;
        public override Color StatusStripGradientEnd=>ToolStripGradientEnd;
        public override Color SeparatorDark=>Color.FromArgb(146,168,199);
        public override Color SeparatorLight=>Color.White;
        public override Color ButtonSelectedGradientBegin=>Color.FromArgb(255,246,201);
        public override Color ButtonSelectedGradientEnd=>Color.FromArgb(255,210,128);
        public override Color ButtonSelectedBorder=>Color.FromArgb(195,139,53);
    }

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
        if(dark)Luna.Shine(e.Graphics,ClientRectangle,Color.FromArgb(84,152,222),Color.FromArgb(45,108,186),
            Color.FromArgb(22,83,167),Color.FromArgb(43,111,190));
        else Luna.Shine(e.Graphics,ClientRectangle,Color.White,Color.FromArgb(232,243,255),
            Color.FromArgb(217,234,255),Color.FromArgb(203,223,249));
        using var rule=new Pen(dark?Color.FromArgb(28,68,116):Office.Edge);
        e.Graphics.DrawLine(rule,0,Height-1,Width,Height-1);
        e.Graphics.DrawLine(SystemPens.ControlLightLight,0,0,Width,0);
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
