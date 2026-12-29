using GLGOffice.Clients;

internal sealed class DirectoryBrowser : Panel
{
    readonly DirectoryPresenter presenter=new();
    readonly Label heading;
    readonly ImageList glyphs=new(){ColorDepth=ColorDepth.Depth32Bit};
    internal readonly TreeView Groups=new(){Dock=DockStyle.Fill,HideSelection=false,ShowNodeToolTips=true,ItemHeight=27,
        FullRowSelect=true,ShowLines=false,Indent=16,BorderStyle=BorderStyle.None,AccessibleName=L.Filters};
    internal readonly ListView Results=new(){Dock=DockStyle.Fill,FullRowSelect=true,View=View.Details,MultiSelect=false,
        HideSelection=false,AccessibleName=L.ClientList,ShowItemToolTips=true,HeaderStyle=ColumnHeaderStyle.Clickable};
    internal readonly ComboBox Field=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=154,AccessibleName=L.SearchField,Dock=DockStyle.Left};
    internal readonly TextBox Search=new(){Dock=DockStyle.Fill,AccessibleName=L.FindInDirectory};
    readonly ToolStrip index=new(){Renderer=Office.Renderer,GripStyle=ToolStripGripStyle.Hidden,Font=Office.Toolbar,
        Dock=DockStyle.Top,Padding=new Padding(4,1,4,1),AccessibleName=L.Alphabet};
    readonly ToolStrip extraIndex=new(){Renderer=Office.Renderer,GripStyle=ToolStripGripStyle.Hidden,Font=Office.Toolbar,
        Dock=DockStyle.Top,Padding=new Padding(64,1,4,1),Visible=false,AccessibleName=L.MoreLetters};
    readonly List<ToolStripButton> letters=[];
    internal bool LettersVisible=>letters.Count>0&&letters.All(b=>b.Placement==ToolStripItemPlacement.Main);
    readonly Label noResults=new(){BackColor=Office.Paper,ForeColor=Office.Subtle,Font=Office.Bold,TextAlign=ContentAlignment.MiddleCenter,
        Text=L.NoResults,Dock=DockStyle.Fill};
    readonly DirectoryPreview preview=new();
    readonly Button reset=Office.Button(L.Clear,"cancel",125);
    readonly ToolStripButton allLetters=new(L.All);
    readonly ToolStripButton togglePreview=new(L.Details,Art.Icon("application_form_edit")){
        CheckOnClick=true,Checked=true,Alignment=ToolStripItemAlignment.Right,Overflow=ToolStripItemOverflow.Never,
        ToolTipText=L.ShowDetailsAltP,AccessibleName=L.ShowDetails};
    readonly ToolStripDropDownButton order=new(L.Sort,Art.Icon("arrow_down")){
        Alignment=ToolStripItemAlignment.Right,Overflow=ToolStripItemOverflow.Never,AccessibleName=L.Sort};
    internal Func<Guid,bool>? IsDraft,IsChanged;
    readonly Button open=Office.Button(L.CardF11,"book_open",136);
    readonly SplitContainer split=new(){Dock=DockStyle.Fill,Width=1010,SplitterDistance=217,FixedPanel=FixedPanel.Panel1,
        Panel1MinSize=185,Panel2MinSize=640,SplitterWidth=5};
    bool binding;
    int sort;
    bool reverse;
    string letter="";
    string group="all";
    internal event Action? SelectionChanged;
    internal event Action? OpenRequested;
    internal event Action<string>? CopyRequested;
    internal DirectoryRow? Selected=>Results.SelectedItems.Count==0?null:Results.SelectedItems[0].Tag as DirectoryRow;

    internal DirectoryBrowser()
    {
        Size=new Size(1010,570);Dock=DockStyle.Fill;Padding=new Padding(6);BackColor=Office.PanelColor;Visible=false;
        foreach(var titleText in DirectoryPresenter.Headings){
            int column=order.DropDownItems.Count;
            order.DropDownItems.Add(titleText,Art.Icon(new[]{"group","key","map","telephone","email"}[column]),(_,_)=>{SortBy(column);FocusResults();});
        }
        togglePreview.CheckedChanged+=(_,_)=>UpdatePreview();
        index.Items.AddRange(new ToolStripItem[]{togglePreview,order,allLetters,new ToolStripSeparator()});
        var filters=new Panel{Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle};
        var (left,_)=Office.Caption(L.Filters,"folder");
        Groups.ImageList=glyphs;
        if(!Office.Contrast){Groups.DrawMode=TreeViewDrawMode.OwnerDrawText;Groups.DrawNode+=PaintScope;}
        filters.Controls.AddRange([Groups,left]);
        split.Panel1.Controls.Add(filters);
        var right=new Panel{Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle};
        right.SizeChanged+=(_,_)=>preview.Height=LogicalToDeviceUnits(right.Height<LogicalToDeviceUnits(480)?150:164);
        split.Panel2.Controls.Add(right);
        var (caption,title)=Office.Caption("","application_view_list");
        heading=title;
        open.Dock=DockStyle.Right;
        open.Click+=(_,_)=>ActivateSelection();
        caption.Controls.Add(open);heading.BringToFront();

        var searchBar=new Panel{Dock=DockStyle.Top,Height=39,Padding=new Padding(7,6,7,6),BackColor=Office.Wash};
        Field.Items.AddRange(DirectoryPresenter.Fields);Field.SelectedIndex=0;
        var query=new Panel{Dock=DockStyle.Fill,Padding=new Padding(6,0,6,0)};
        query.Controls.Add(Search);
        reset.Dock=DockStyle.Right;reset.Click+=(_,_)=>Reset();
        var find=new PictureBox{Image=Art.Icon("magnifier"),Dock=DockStyle.Left,Width=24,SizeMode=PictureBoxSizeMode.CenterImage};
        searchBar.Controls.AddRange([query,Field,find,reset]);
        Office.Dress(Results);
        foreach(var name in DirectoryPresenter.Headings)Results.Columns.Add(name);
        Results.Resize+=(_,_)=>LayoutResults();
        index.SizeChanged+=(_,_)=>ArrangeLetters();
        Results.ColumnClick+=(_,e)=>SortBy(e.Column);
        Results.SelectedIndexChanged+=(_,_)=>{if(!binding)Preview();};
        Results.ItemActivate+=(_,_)=>ActivateSelection();
        Results.KeyDown+=(_,e)=>{
            if(e.KeyData==(Keys.Control|Keys.C)&&Selected is {} row){
                CopyRequested?.Invoke(string.Join("\t",row.Cells));e.SuppressKeyPress=true;
            }
        };
        Field.SelectedIndexChanged+=(_,_)=>Filter();
        Search.TextChanged+=(_,_)=>Filter();
        Search.KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Down){
                if(Selected!=null)Results.Focus();e.SuppressKeyPress=true;
            }
            if(e.KeyCode==Keys.Escape){Reset();e.SuppressKeyPress=true;}
        };
        Groups.AfterSelect+=(_,e)=>{
            if(binding||e.Node==null)return;
            if(e.Node.Tag is DirectoryScope scope){
                Groups.AccessibleDescription=e.Node.ToolTipText;group=scope.Key;Filter();
            }
        };

        allLetters.Click+=(_,_)=>Jump("");
        preview.CopyRequested+=value=>CopyRequested?.Invoke(value);
        preview.TagRequested+=id=>Choose("tag/"+id);
        right.Controls.AddRange([Results,noResults,preview,extraIndex,index,searchBar,caption]);
        split.SizeChanged+=(_,_)=>{
            int limit=split.ClientSize.Width-split.Panel2MinSize-split.SplitterWidth;
            if(limit>=split.Panel1MinSize&&split.SplitterDistance>limit)split.SplitterDistance=limit;
        };
        Controls.Add(split);
    }

    void PaintScope(object? sender,DrawTreeNodeEventArgs e)
    {
        if(e.Node==null)return;
        var r=Rectangle.FromLTRB(e.Bounds.X,e.Bounds.Y,Groups.ClientSize.Width,e.Bounds.Bottom);
        if(r.Width<2||r.Height<2)return;
        var g=e.Graphics;
        bool selected=e.Node==Groups.SelectedNode;
        bool groupHeader=e.Node.Nodes.Count>0;
        if(selected||groupHeader)Luna.Chrome(g,r,selected);
        else g.FillRectangle(SystemBrushes.Window,r);
        var align=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
        var area=Rectangle.Inflate(r,-4,0);
        if(e.Node.Tag is DirectoryScope scope){
            TextRenderer.DrawText(g,scope.Count.ToString(),Office.Toolbar,area,Office.Subtle,align|TextFormatFlags.Right);
            area.Width=Math.Max(0,area.Width-LogicalToDeviceUnits(32));
        }
        TextRenderer.DrawText(g,e.Node.Text,groupHeader?Office.Bold:Office.Toolbar,area,Office.Ink,align|TextFormatFlags.EndEllipsis);
        if(selected&&Groups.Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(r,-1,-1));
    }
    // Use a second strip before resorting to the system overflow menu.
    bool arranging,resizePending;
    void ArrangeLetters(){
        if(arranging||index.Width<1)return;
        int free=index.Width-order.Width-togglePreview.Width-allLetters.Width-LogicalToDeviceUnits(42);
        int first=Math.Min(letters.Count,Math.Max(1,free/LogicalToDeviceUnits(25)));
        if(index.Items.Count==4+first&&extraIndex.Items.Count==letters.Count-first)return;
        arranging=true;index.SuspendLayout();extraIndex.SuspendLayout();
        try{
            while(index.Items.Count>4)index.Items.RemoveAt(4);
            extraIndex.Items.Clear();
            for(int i=0;i<letters.Count;i++)(i<first?index:extraIndex).Items.Add(letters[i]);
            extraIndex.Visible=letters.Count>first;
        }finally{extraIndex.ResumeLayout();index.ResumeLayout();arranging=false;}
    }
    void LayoutResults(){
        if(resizePending||!IsHandleCreated||!Visible)return;
        resizePending=true;
        BeginInvoke(new Action(()=>{
            resizePending=false;
            if(!Visible||Results.IsDisposed)return;
            FitColumns();
            if(Results.SelectedItems.Count>0)Results.SelectedItems[0].EnsureVisible();
        }));
    }
    void FitColumns(){
        if(Results.Columns.Count<5)return;
        int w=Math.Max(LogicalToDeviceUnits(600),Results.ClientSize.Width-LogicalToDeviceUnits(6));
        int[] parts=[27,13,15,20];
        for(int i=0;i<parts.Length;i++){
            int size=w*parts[i]/100;
            if(Results.Columns[i].Width!=size)Results.Columns[i].Width=size;
        }
        // Fit the last column to the remaining area after scrollbars settle.
        Results.Columns[4].Width=-2;
    }
    internal void SortBy(int column){
        reverse=sort==column&&!reverse;sort=column;
        RefreshRows(Selected?.Client.Id,false);
    }
    internal void Choose(string key){
        var found=Groups.Nodes.Find(key,true).FirstOrDefault();
        if(found!=null){Groups.SelectedNode=found;found.EnsureVisible();}
    }
    internal void RestoreLayout(DirectoryBrowser old)
    {
        binding=true;
        try{
            group=old.group;letter=old.letter;sort=old.sort;reverse=old.reverse;
            Field.SelectedIndex=old.Field.SelectedIndex;
            Search.Text=old.Search.Text;
            togglePreview.Checked=old.togglePreview.Checked;
            split.SplitterDistance=old.split.SplitterDistance;
        }finally{binding=false;}
    }
    internal void Bind(DirectoryStore db,Guid? preferred,bool clear)
    {
        binding=true;Groups.BeginUpdate();
        try{
            if(clear){Search.Clear();Field.SelectedIndex=0;sort=0;reverse=false;letter="";group="all";}
            presenter.Bind(db);
            Groups.Nodes.Clear();glyphs.Images.Clear();_=glyphs.Handle;
            foreach(string key in new[]{"group","accept","box","building","user","bullet_error","tag","tag_red","map","folder"}){
                using var bitmap=Art.Icon(key);glyphs.Images.Add(key,bitmap);
            }
            var byTag=new TreeNode(L.Categories){ImageKey="tag_red",SelectedImageKey="tag_red"};
            var byCity=new TreeNode(L.Cities){ImageKey="map",SelectedImageKey="map"};
            foreach(var scope in presenter.Groups){
                string icon=scope.Icon;
                if(scope.Key is "tagged" or "located"){
                    var header=scope.Key=="tagged"?byTag:byCity;
                    header.Name=scope.Key;header.Tag=scope;
                    continue;
                }
                if(scope.Tag!=null){
                    using var image=TagArt.Paint(Art.ColorOf(scope.Tag));
                    glyphs.Images.Add(icon=scope.Key,image);
                }
                var node=new TreeNode(scope.Label){Tag=scope,Name=scope.Key,ImageKey=icon,SelectedImageKey=icon,
                    ToolTipText=scope.Label+"  ("+scope.Count+")"};
                if(scope.Tag!=null)byTag.Nodes.Add(node);
                else if(scope.Key.StartsWith("city/",StringComparison.Ordinal))byCity.Nodes.Add(node);
                else Groups.Nodes.Add(node);
            }
            Groups.Nodes.Add(byTag);byTag.Expand();
            if(byCity.Nodes.Count>0){Groups.Nodes.Add(byCity);byCity.Expand();}
            var chosen=Groups.Nodes.Find(group,true).FirstOrDefault()??Groups.Nodes[0];
            group=chosen.Name;Groups.SelectedNode=chosen;chosen.EnsureVisible();
        }finally{Groups.EndUpdate();binding=false;}
        RefreshRows(preferred,true);
    }
    void Reset(){
        binding=true;
        try{Search.Clear();Field.SelectedIndex=0;group="all";Choose("all");}
        finally{binding=false;}
        Filter();Search.Focus();
    }
    void Filter(){
        if(binding)return;
        letter="";RefreshRows(Selected?.Client.Id,true);
    }
    internal void Jump(string initial){
        letter=initial;RefreshRows(Selected?.Client.Id,false);Results.Focus();
    }
    void RefreshRows(Guid? preferred,bool rebuildIndex)
    {
        if(binding)return;
        var data=presenter.Find(group,(FindField)Field.SelectedIndex,Search.Text,letter,sort,reverse);
        if(rebuildIndex&&letter!=""&&!data.Initials.Contains(letter)){
            letter="";
            data=presenter.Find(group,(FindField)Field.SelectedIndex,Search.Text,"",sort,reverse);
        }
        if(rebuildIndex){
            arranging=true;index.SuspendLayout();extraIndex.SuspendLayout();
            foreach(var old in letters)old.Dispose();
            letters.Clear();extraIndex.Visible=false;
            foreach(string key in data.Initials){
                var jump=new ToolStripButton(key){Tag=key,AccessibleName=L.InitialPrefix+key,
                    AutoSize=false,Size=new Size(LogicalToDeviceUnits(24),LogicalToDeviceUnits(22)),Margin=Padding.Empty,
                    Font=Office.Bold};
                jump.Click+=(_,_)=>Jump(key);letters.Add(jump);
            }
            extraIndex.ResumeLayout();index.ResumeLayout();arranging=false;ArrangeLetters();
        }
        allLetters.Checked=letter=="";
        foreach(var button in letters)button.Checked=(button.Tag as string)==letter;
        for(int i=0;i<order.DropDownItems.Count;i++){
            var item=(ToolStripMenuItem)order.DropDownItems[i];
            item.Checked=i==sort;
            item.Text=DirectoryPresenter.Headings[i]+(i==sort?(reverse?"  ▼":"  ▲"):"");
        }
        reset.Enabled=letter!=""||Search.TextLength>0||Field.SelectedIndex!=0||group!="all";
        heading.Text=Groups.SelectedNode?.Text+"   ("+data.Rows.Length+")";
        binding=true;Results.BeginUpdate();
        try{
            Results.Items.Clear();
            for(int i=0;i<Results.Columns.Count;i++)Results.Columns[i].Text=DirectoryPresenter.Headings[i]+(i==sort?(reverse?"  ▼":"  ▲"):"");
            ListViewItem? picked=null;
            foreach(var row in data.Rows){
                var cells=row.Cells;
                var item=new ListViewItem(cells){Tag=row,ToolTipText=string.Join("  ·  ",cells.Where(x=>x!="")),
                    ImageKey=row.Client.Archived?"box":row.Client.ParentId==null?"building":"user"};
                if(row.Client.Archived){
                    item.ForeColor=Office.Subtle;
                    item.Text=L.ArchivePrefix+item.Text;
                    item.ToolTipText+=L.ArchiveSuffix;
                }
                Office.Stripe(Results,item);
                if(row.Client.Id==preferred)picked=item;
            }
            Results.Visible=Results.Items.Count>0;noResults.Visible=!Results.Visible;
            if(Results.Items.Count>0){
                picked??=Results.Items[0];
                picked.Selected=picked.Focused=true;
            }
        }finally{Results.EndUpdate();binding=false;}
        FitColumns();LayoutResults();
        if(Results.SelectedItems.Count>0)Results.SelectedItems[0].EnsureVisible();
        Preview();
    }
    void Preview(){
        open.Enabled=Selected!=null;
        UpdatePreview();
        SelectionChanged?.Invoke();
    }
    void UpdatePreview(){
        var row=togglePreview.Checked?Selected:null;
        preview.ShowRow(row,row!=null&&IsDraft?.Invoke(row.Client.Id)==true,row!=null&&IsChanged?.Invoke(row.Client.Id)==true);
    }
    internal void TogglePreview(){togglePreview.PerformClick();LayoutResults();}
    void ActivateSelection(){if(Selected!=null)OpenRequested?.Invoke();}
    internal void FocusSearch(){Search.Focus();Search.SelectAll();}
    internal void FocusResults(){if(Selected==null)FocusSearch();else Results.Focus();}
    internal void SwitchPane(){if(Groups.Focused)FocusResults();else Groups.Focus();}
    protected override void Dispose(bool disposing){if(disposing)glyphs.Dispose();base.Dispose(disposing);}
}
