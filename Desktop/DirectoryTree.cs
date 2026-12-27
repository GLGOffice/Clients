using GLGOffice.Clients;

internal enum DetailMode { Contacts, Email, Address, Dates, Compact }

internal sealed class ClientNode : TreeNode
{
    internal readonly Client Record;
    internal readonly string Phone, City, Email, Address, Added, Modified;
    internal ClientNode(Client client, string phone, string city, string email, string address)
        : base(string.IsNullOrWhiteSpace(client.Name) ? "ახალი კლიენტი" : client.Name)
    {
        Tag = Record = client;
        Name = client.Id.ToString();
        Phone = phone;
        City = city;
        Email = email;
        Address = address;
        Added = client.CreatedUtc.ToLocalTime().ToString("dd.MM.yyyy");
        Modified = client.UpdatedUtc.ToLocalTime().ToString("dd.MM.yyyy");
        ImageKey = SelectedImageKey = client.Archived ? "book_open" : client.ParentId == null ? "building" : "user";
        ToolTipText = string.Join(Environment.NewLine, new[] {
            client.ToString(), client.TradeName, phone, email, address, client.Archived ? "არქივი" : null
        }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }
}

internal sealed class SectionNode : TreeNode
{
    internal readonly Category? Category;
    internal readonly string Label;
    internal SectionNode(string key, string label, string icon, Category? category) : base(label)
    {
        Label = label;
        Name = key;
        Category = category;
        ImageKey = SelectedImageKey = icon;
    }
}

// Let the common control handle the expanders, lines, indentation, scroll and
// keyboard semantics. Only paint the text area, including the optional second line.
internal sealed class DirectoryTree : TreeView
{
    Font? strong;
    DetailMode detail;
    [System.ComponentModel.DefaultValue(DetailMode.Contacts)]
    internal DetailMode Detail {
        get => detail;
        set {
            detail = value;
            ItemHeight = (value == DetailMode.Compact ? 1 : 2) * (Font.Height + LogicalToDeviceUnits(2)) + LogicalToDeviceUnits(6);
            SelectedNode?.EnsureVisible();
            Invalidate();
        }
    }

    internal DirectoryTree()
    {
        Dock = DockStyle.Fill;
        ImageList = Art.Icons;
        AccessibleName = "კლიენტები";
        BorderStyle = BorderStyle.None;
        HideSelection = false;
        ShowNodeToolTips = true;
        DrawMode = TreeViewDrawMode.OwnerDrawText;
        Indent = 16;
        SetStyle(ControlStyles.ResizeRedraw,true);
        Detail = DetailMode.Contacts;
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        strong?.Dispose();
        strong = null;
        Detail = detail;
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Detail = detail;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) strong?.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        var hit = HitTest(e.Location);
        if (hit.Node != null && (e.Button == MouseButtons.Right ||
            (hit.Location & TreeViewHitTestLocations.RightOfLabel) != 0))
            SelectedNode = hit.Node;
        base.OnMouseDown(e);
    }

    protected override void OnAfterSelect(TreeViewEventArgs e)
    {
        base.OnAfterSelect(e);
        AccessibleDescription = e.Node?.ToolTipText;
        Invalidate();
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnDrawNode(DrawTreeNodeEventArgs e)
    {
        if (e.Node is not TreeNode node) return;
        var g = e.Graphics;
        var area = Rectangle.FromLTRB(e.Bounds.Left, e.Bounds.Top, ClientSize.Width, e.Bounds.Bottom);
        if (area.Width <= 0 || area.Height <= 0) return;
        int Px(int n) => LogicalToDeviceUnits(n);
        bool selected = node == SelectedNode;
        bool highlight = selected && Office.Contrast;
        bool group = node is SectionNode;
        var ink = highlight ? SystemColors.HighlightText : Office.Ink;
        var secondary = highlight ? ink : Office.Subtle;
        var bg = highlight ? SystemColors.Highlight : selected ? Color.FromArgb(215,233,252) : group ? Office.PanelColor : Office.Paper;
        if(selected&&!highlight){
            using var selectedBrush=new System.Drawing.Drawing2D.LinearGradientBrush(area,
                Color.FromArgb(243,249,255),Focused?Color.FromArgb(189,217,248):Color.FromArgb(216,231,247),90f);
            g.FillRectangle(selectedBrush,area);
            using var edge=new Pen(Focused?Color.FromArgb(70,128,190):Office.Edge);
            g.DrawRectangle(edge,area.Left,area.Top,area.Width-1,area.Height-1);
        }else{
            using var surface=new SolidBrush(bg);
            g.FillRectangle(surface, area);
            if (!Office.Contrast && detail!=DetailMode.Compact){
                using var rule=new Pen(group?Office.Edge:Color.FromArgb(227,234,242));
                g.DrawLine(rule,area.Left,area.Bottom-1,area.Right,area.Bottom-1);
            }
        }
        strong ??= new Font(Font, FontStyle.Bold);
        int left = area.Left + Px(4), right = area.Right - Px(5);
        int half = detail == DetailMode.Compact ? area.Height : area.Height / 2;
        void Write(string? text, int x, int y, int end, int height, Color color, bool bold = false, bool alignRight = false)
        {
            if (string.IsNullOrEmpty(text) || end <= x) return;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            if (alignRight) flags |= TextFormatFlags.Right;
            TextRenderer.DrawText(g, text, bold ? strong : Font, new Rectangle(x,y,end-x,height), color, flags);
        }
        if (node is SectionNode section)
        {
            if (section.Category != null) {
                using var brush = new SolidBrush(Art.ColorOf(section.Category));
                g.FillRectangle(brush, left, area.Top+Px(4), Px(6), area.Height-Px(8));
                left += Px(12);
            }
            Write(section.Label,left,area.Top,right-Px(43),area.Height,ink,true);
            Write(node.Nodes.Count.ToString(),right-Px(42),area.Top,right,area.Height,ink,true,true);
        }
        else if (node is ClientNode row)
        {
            // At small widths or deep levels keep the branch name legible.
            // The tooltip and accessible description always carry the full identifier.
            int Measure(string value,Font font) => TextRenderer.MeasureText(g,value,font,Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
            int idSpace = row.Record.TaxId is string id ? Measure(id,Font)+Px(12) : 0;
            int nameSpace = Measure(row.Text,node.Nodes.Count>0 ? strong : Font);
            bool showId = idSpace>0 && right-left-idSpace >= nameSpace;
            int nameEnd = showId ? right-idSpace : right;
            Write(row.Text,left,area.Top,nameEnd,half,ink,node.Nodes.Count>0);
            if (showId) Write(row.Record.TaxId,nameEnd+Px(2),area.Top,right,half,secondary,false,true);
            if(detail!=DetailMode.Compact){
                string description=detail switch{
                    DetailMode.Contacts => string.Join("   ·   ",new[]{row.Phone,row.City}.Where(s=>s.Length>0)),
                    DetailMode.Email => row.Email,
                    DetailMode.Address => row.Address,
                    _ => row.Added+"   →   "+row.Modified
                };
                if(description.Length==0&&detail==DetailMode.Contacts)description=row.Email;
                if(row.Record.Archived){
                    if(detail==DetailMode.Contacts&&row.Phone.Length>0&&Measure(description,Font)>right-left-Px(61))description=row.Phone;
                    Write("არქივი",right-Px(55),area.Top+half,right,half,ink,false,true);
                    right-=Px(61);
                }
                Write(description.Length==0?"—":description,left,area.Top+half-Px(1),right,half,secondary);
            }
        }
        if(highlight&&Focused)ControlPaint.DrawFocusRectangle(g,area,ink,bg);
    }
}
