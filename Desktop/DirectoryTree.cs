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
        ImageKey = SelectedImageKey = client.Archived ? "book_open" : client.ParentId == null ? "group" : "user";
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
            ItemHeight = (value == DetailMode.Compact ? 1 : 2) * (Font.Height + LogicalToDeviceUnits(3)) + LogicalToDeviceUnits(4);
            SelectedNode?.EnsureVisible();
            Invalidate();
        }
    }

    internal DirectoryTree()
    {
        Dock = DockStyle.Fill;
        ImageList = Art.Icons;
        AccessibleName = "კლიენტები";
        BorderStyle = BorderStyle.Fixed3D;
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
        bool highlight = selected && (Focused || SystemInformation.HighContrast);
        bool group = node is SectionNode;
        var bg = highlight ? SystemBrushes.Highlight : selected ? SystemBrushes.ControlLight :
            group ? SystemBrushes.Control : SystemBrushes.Window;
        var ink = highlight ? SystemColors.HighlightText : selected || group ? SystemColors.ControlText : ForeColor;
        var secondary = highlight || selected || SystemInformation.HighContrast ? ink :
            Color.FromArgb((ink.R*3+BackColor.R)/4,(ink.G*3+BackColor.G)/4,(ink.B*3+BackColor.B)/4);
        g.FillRectangle(bg, area);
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
            bool showId = right-left >= Px(195) && row.Record.TaxId != null;
            int nameEnd = showId ? right-Px(88) : right;
            Write(row.Text,left,area.Top,nameEnd,half,ink,node.Nodes.Count>0);
            if (showId) Write(row.Record.TaxId,nameEnd+Px(2),area.Top,right,half,ink,false,true);
            void Part(string icon, string value, int x, int end)
            {
                if (value.Length==0 || end-x<Px(36)) return;
                int y = area.Top+half;
                Art.Icons.Draw(g,x,y+(half-16)/2,Art.Icons.Images.IndexOfKey(icon));
                Write(value, x+18, y, end, half,secondary);
            }
            if (row.Record.Archived && detail != DetailMode.Compact) {
                Write("არქივი",right-Px(60),area.Top+half,right,half,ink,false,true);
                right -= Px(65);
            }
            switch (detail)
            {
                case DetailMode.Contacts:
                    int divide = left + Px(142);
                    if (row.Phone.Length>0) Part("telephone",row.Phone,left,row.City.Length==0?right:Math.Min(right,divide));
                    if (row.City.Length>0) Part("house",row.City,row.Phone.Length==0?left:divide+Px(4),right);
                    if (row.City.Length==0 && row.Phone.Length==0)
                        Part(row.Email.Length>0?"email":"pencil",row.Email.Length>0?row.Email:row.Modified,left,right);
                    break;
                case DetailMode.Email: Part("email",row.Email.Length>0 ? row.Email : "—",left,right); break;
                case DetailMode.Address: Part("map",row.Address.Length>0 ? row.Address : "—",left,right); break;
                case DetailMode.Dates:
                    Part("page_white_add",row.Added,left,Math.Min(right,left+Px(112)));
                    Part("pencil",row.Modified,left+Px(116),right);
                    break;
            }
        }
        if (selected && Focused) ControlPaint.DrawFocusRectangle(g,area,ink,highlight ? SystemColors.Highlight : SystemColors.ControlLight);
    }
}
