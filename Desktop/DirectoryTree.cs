using GLGOffice.Clients;

internal enum DetailMode { Contacts, Email, Address, Dates, Compact, Tags }

internal sealed class ClientNode : TreeNode
{
    internal readonly Client Record;
    internal Category[] Badges=[];
    internal DirectoryRow? Result;
    internal Location? SiteAddress;
    internal FindField? Match=>Result?.MatchedField;
    internal string MatchedText=>Result?.Match??"";
    internal readonly string Phone, City, Email, Address, Added, Modified;
    internal ClientNode(Client client, string phone, string city, string email, string address)
        : base(string.IsNullOrWhiteSpace(client.Name) ? L.NewClient : client.Name)
    {
        Tag = Record = client;
        Name = client.Id.ToString();
        Phone = phone;
        City = city;
        Email = email;
        Address = address;
        Added = client.CreatedUtc.ToLocalTime().ToString("dd.MM.yyyy");
        Modified = client.UpdatedUtc.ToLocalTime().ToString("dd.MM.yyyy");
        ImageKey = SelectedImageKey = EntityIcons.For(client);
        ToolTipText = string.Join(Environment.NewLine, new[] {
            client.ToString(), client.TradeName, phone, email, address, client.Archived ? L.Archived : null
        }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }
}

internal sealed class SectionNode : TreeNode
{
    internal int? MemberCount;
    internal bool? Flat;
    internal readonly Category? Category;
    internal readonly string Label;
    internal SectionNode(string key, string label, string icon, Category? category) : base(label)
    {
        Label = label;
        Name = key;
        Category = category;
        ImageKey = SelectedImageKey = category?.Id.ToString()??icon;
    }
}

// Let the common control handle the expanders, lines, indentation, scroll and
// keyboard semantics. Only paint the text area, including the optional second line.
internal sealed class DirectoryTree : TreeView
{
    Font? strong;
    readonly ImageList glyphs=new(){ColorDepth=ColorDepth.Depth32Bit,ImageSize=new Size(16,16)};
    readonly Dictionary<Guid,string> tagColors=[];
    ImageList? searchImages;

    // The native tree centres each image over the entire row. In two-line
    // results, pad below the entity glyph to centre it on the name instead.
    // Section headings retain the full row. Inline tags use the original list.
    void PositionImages(int height)
    {
        if(detail==DetailMode.Compact){ImageList=glyphs;return;}
        int side=LogicalToDeviceUnits(16);
        var size=new Size(side,Math.Min(256,height));
        if(searchImages?.ImageSize!=size){
            var old=searchImages;
            searchImages=new ImageList{ColorDepth=ColorDepth.Depth32Bit,ImageSize=size};
            _=searchImages.Handle;
            foreach(string key in glyphs.Images.Keys.OfType<string>()){
                using var bitmap=new Bitmap(size.Width,size.Height);
                int h=EntityIcons.Keys.Contains(key)?size.Height/2:size.Height;
                using(var g=Graphics.FromImage(bitmap))
                    glyphs.Draw(g,0,Luna.CenterY(new Rectangle(0,0,side,h),side),side,side,glyphs.Images.IndexOfKey(key));
                searchImages.Images.Add(key,bitmap);
            }
            ImageList=searchImages;
            old?.Dispose();
        }else ImageList=searchImages;
    }
    internal void SetTags(Dictionary<Guid,Category> tags)
    {
        if(tags.Count==tagColors.Count&&tags.All(kv=>tagColors.GetValueOrDefault(kv.Key)==kv.Value.Color))return;
        foreach(var id in tagColors.Keys)glyphs.Images.RemoveByKey(id.ToString());
        tagColors.Clear();
        if(searchImages!=null){ImageList=glyphs;searchImages.Dispose();searchImages=null;}
        foreach(var (id,tag) in tags){
            using var bitmap=TagArt.Paint(Art.ColorOf(tag));
            glyphs.Images.Add(id.ToString(),bitmap);
            tagColors[id]=tag.Color;
        }
        if(Filtering)PositionImages(ItemHeight);
    }
    DetailMode selectedDetail;
    internal bool Filtering { get; private set; }
    DetailMode detail => Filtering ? selectedDetail : DetailMode.Compact;
    internal void Filter(bool active){
        if(Filtering==active)return;
        Filtering=active;
        Detail=selectedDetail;
    }
    [System.ComponentModel.DefaultValue(DetailMode.Contacts)]
    internal DetailMode Detail {
        get => selectedDetail;
        set {
            selectedDetail = value;
            int line=Math.Max(Font.Height,LogicalToDeviceUnits(16));
            int height=detail==DetailMode.Compact?line+LogicalToDeviceUnits(4):2*line+LogicalToDeviceUnits(6);
            PositionImages(height);
            ItemHeight=height;
            SelectedNode?.EnsureVisible();
            Invalidate();
        }
    }

    internal DirectoryTree()
    {
        Dock = DockStyle.Fill;
        _=glyphs.Handle;
        foreach(string key in Art.Icons.Images.Keys.OfType<string>()){
            using var image=Art.Icon(key);
            glyphs.Images.Add(key,image);
        }
        ImageList=glyphs;
        AccessibleName = L.Clients;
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
        Detail = selectedDetail;
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Detail = selectedDetail;
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing){strong?.Dispose();searchImages?.Dispose();glyphs.Dispose();}
        base.Dispose(disposing);
    }

    internal event Action<SectionNode>? TogglePlace;
    Rectangle SwitchRect(Rectangle row){
        int width=LogicalToDeviceUnits(62),height=Math.Min(row.Height-2,LogicalToDeviceUnits(21));
        return new Rectangle(ClientSize.Width-width-2,row.Top+(row.Height-height)/2,width,height);
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(e.KeyData==Keys.Space&&SelectedNode is SectionNode {Flat:not null} section){
            e.SuppressKeyPress=true;
            TogglePlace?.Invoke(section);
            return;
        }
        base.OnKeyDown(e);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        var hit = HitTest(e.Location);
        if(e.Button==MouseButtons.Left && hit.Node is SectionNode {Flat:not null} section &&
           SwitchRect(section.Bounds).Contains(e.Location)){
            TogglePlace?.Invoke(section);
            return;
        }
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
            Luna.Chrome(g,area,Focused);
            using var edge=new Pen(Focused?Color.FromArgb(211,139,22):Office.Edge);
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
            if(!Office.Contrast&&!selected)Luna.Chrome(g,area);
            if(section.Flat is bool flat){
                var r=SwitchRect(area);
                right=r.Left-Px(5);
                if(Office.Contrast)ControlPaint.DrawButton(g,r,ButtonState.Normal);
                else {Luna.Chrome(g,r);Luna.Rim(g,r,Office.Edge);}
                int side=Math.Min(Px(16),r.Height-2);
                string key=flat?"chart_organisation":"application_view_list";
                glyphs.Draw(g,r.Left+Px(4),r.Top+(r.Height-side)/2,side,side,glyphs.Images.IndexOfKey(key));
                Write(flat?L.TreeAction:L.FlatAction,r.Left+Px(7)+side,r.Top,r.Right-Px(2),r.Height,SystemColors.ControlText);
            }
            Write(section.Label,left,area.Top,right-Px(33),area.Height,ink,true);
            Write((section.MemberCount??node.Nodes.Count).ToString(),right-Px(32),area.Top,right,area.Height,ink,true,true);
        }
        else if (node is ClientNode row)
        {
            // At small widths or deep levels keep the branch name legible.
            // The tooltip and accessible description always carry the full identifier.
            int Measure(string value,Font font) => TextRenderer.MeasureText(g,value,font,Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
            int idSpace = row.Record.TaxId is string id ? Measure(id,Font)+Px(12) : 0;
            bool showId = idSpace>0 && right-left-idSpace >= Px(56);
            Color idInk=highlight||Office.Contrast?secondary:Color.FromArgb(76,84,93);
            int nameEnd = showId ? right-idSpace : right;
            Write(row.Text,left,area.Top,nameEnd,half,row.Record.Archived&&!selected?secondary:ink,node.Nodes.Count>0);
            if (showId) Write(row.Record.TaxId,nameEnd+Px(2),area.Top,right,half,idInk,false,true);
            if(detail!=DetailMode.Compact){
                int y=area.Top+half;
                void DrawTag(Category tag,int x){
                    int index=glyphs.Images.IndexOfKey(tag.Id.ToString());
                    if(index>=0)glyphs.Draw(g,x,Luna.CenterY(new Rectangle(x,y,Px(16),half),Px(16)),Px(16),Px(16),index);
                }
                if((detail==DetailMode.Tags||detail==DetailMode.Contacts&&row.Match==FindField.Category) && row.Badges.Length>0){
                    int x=left;
                    foreach(var tag in row.Badges){
                        if(x+Px(18)>=right)break;
                        DrawTag(tag,x);x+=Px(18);
                        int end=Math.Min(x+Measure(tag.Label,Font)+Px(2),right);
                        Write(tag.Label,x,y,end,half,secondary);x=end+Px(7);
                    }
                }else{
                string description=detail switch{
                    DetailMode.Contacts => string.Join("   ·   ",new[]{row.Phone,row.City}.Where(s=>s.Length>0)),
                    DetailMode.Email => row.Email,
                    DetailMode.Address => row.Address,
                    DetailMode.Tags => "—",
                    _ => row.Added+"   →   "+row.Modified
                };
                if(detail==DetailMode.Contacts){
                    if(row.Match==FindField.Email||description.Length==0)description=row.Email;
                    if(row.Match==FindField.Address)description=string.Join(" · ",new[]{row.City,row.Address}.Where(s=>s.Length>0));
                    if(row.Match==FindField.Metadata||row.MatchedText.StartsWith(L.PersonMatch,StringComparison.Ordinal))description=row.MatchedText;
                }
                if(row.Record.Archived){
                    int archiveWidth=Measure(L.Archived,Font)+Px(6);
                    if(detail==DetailMode.Contacts&&row.Phone.Length>0&&Measure(description,Font)>right-left-archiveWidth)description=row.Phone;
                    Write(L.Archived,right-archiveWidth,area.Top+half,right,half,ink,false,true);
                    right-=archiveWidth;
                }
                if(detail==DetailMode.Contacts && row.Badges.Length>0){
                    int room=Math.Max(0,(right-left-Measure(description,Font)-Px(4))/Px(18));
                    int visible=Math.Min(Math.Min(room,row.Badges.Length),3);
                    for(int k=visible-1;k>=0;k--){right-=Px(18);DrawTag(row.Badges[k],right);}
                }
                Write(description.Length==0?"—":description,left,y,right,half,secondary);
                }
            }
        }
        if(highlight&&Focused)ControlPaint.DrawFocusRectangle(g,area,ink,bg);
    }
}
