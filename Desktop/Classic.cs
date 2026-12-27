using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly ToolStripStatusLabel count=new(){BorderSides=ToolStripStatusLabelBorderSides.All,BorderStyle=Border3DStyle.SunkenOuter};
    readonly ToolStripStatusLabel state=new(){BorderSides=ToolStripStatusLabelBorderSides.All,BorderStyle=Border3DStyle.SunkenOuter};
    ToolStripButton saveButton=null!,childButton=null!,discardDraft=null!;
    int matches;

    void InstallCommands(SplitContainer split)
    {
        var menu=new MenuStrip{RenderMode=ToolStripRenderMode.System};
        MainMenuStrip=menu;
        var file=new ToolStripMenuItem("ფაილი");
        var client=new ToolStripMenuItem("კლიენტი");
        var view=new ToolStripMenuItem("ხედი");
        menu.Items.AddRange(new ToolStripItem[]{file,client,view});
        void Command(ToolStripMenuItem group,string text,string icon,Keys keys,Action run)=>
            group.DropDownItems.Add(new ToolStripMenuItem(text,Art.Icon(icon),(_,_)=>Run(run)){ShortcutKeys=keys});
        void Reload(){if(folder!=null&&ConfirmPendingChanges())LoadFolder(folder);}
        void Child(){if(current!=null)Add(current.Id);}
        Command(file,"გახსნა…","folder",Keys.Control|Keys.O,Open);
        Command(file,"შენახვა","disk",Keys.Control|Keys.S,Save);
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("გასვლა",null,(_,_)=>Close());
        Command(client,"ახალი კლიენტი","user_add",Keys.Control|Keys.N,()=>Add(null));
        Command(client,"ახალი ქვეკლიენტი","add",Keys.Control|Keys.Shift|Keys.N,Child);
        Command(client,"ახალი კატეგორია…","tag",Keys.None,()=>EditCategory(null));
        Command(view,"ძებნა","magnifier",Keys.Control|Keys.F,()=>{search.Focus();search.SelectAll();});
        Command(view,"იერარქიაში ჩვენება","group",Keys.Control|Keys.H,Locate);
        Command(view,"განახლება","arrow_refresh",Keys.F5,Reload);
        var bar=Bar();
        Tool(bar,"გახსნა","folder",Open);
        saveButton=Tool(bar,"შენახვა","disk",Save);
        bar.Items.Add(new ToolStripSeparator());
        Tool(bar,"ახალი კლიენტი","user_add",()=>Add(null));
        childButton=Tool(bar,"ქვეკლიენტი","add",Child);
        bar.Items.Add(new ToolStripSeparator());
        Tool(bar,"კატეგორია","tag",()=>EditCategory(null));
        Tool(bar,"განახლება","arrow_refresh",Reload);
        discardDraft=Tool(bar,"ახლის გაუქმება","delete",CancelDraft);
        discardDraft.Alignment=ToolStripItemAlignment.Right;
        file.DropDownOpening+=(_,_)=>file.DropDownItems[1].Enabled=dirty;
        client.DropDownOpening+=(_,_)=>client.DropDownItems[1].Enabled=current!=null;
        var foot=new StatusStrip{RenderMode=ToolStripRenderMode.System};
        status.BorderSides=ToolStripStatusLabelBorderSides.All;
        status.BorderStyle=Border3DStyle.SunkenOuter;
        foot.Items.AddRange(new ToolStripItem[]{state,status,count});
        Controls.AddRange([split,bar,menu,foot]);
    }

    void Locate()=>Reveal(current);
    void Reveal(Client? target){
        search.Clear();mode.SelectedIndex=0;
        if(target!=null)SelectEntity(target);
        Rebuild();tree.Focus();
    }

    void BuildExplorer(Control panel)
    {
        panel.Padding=new Padding(5,3,0,5);
        var box=new GroupBox{Text="კლიენტები",Dock=DockStyle.Fill,Padding=new Padding(6)};
        panel.Controls.Add(box);
        var find=new Panel{Dock=DockStyle.Top,Height=32,Padding=new Padding(0,4,0,3)};
        var clear=new Button{Dock=DockStyle.Right,Width=29,Text="×",AccessibleName="ძებნის გასუფთავება"};
        clear.Click+=(_,_)=>{search.Clear();search.Focus();};
        var label=new Label{Text="ძებნა",Dock=DockStyle.Left,Width=46,TextAlign=ContentAlignment.MiddleLeft};
        search.Dock=DockStyle.Fill;
        search.PlaceholderText="სახელი, ს/კ, კონტაქტი…";
        find.Controls.AddRange([search,clear,label]);
        search.KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Escape){search.Clear();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Enter){if(firstMatch!=null){tree.SelectedNode=firstMatch;tree.Focus();}e.SuppressKeyPress=true;}
        };
        var nav=Bar();nav.GripStyle=ToolStripGripStyle.Hidden;
        Tool(nav,"გაშლა","folder",()=>tree.ExpandAll());
        Tool(nav,"აკეცვა","book_open",()=>tree.CollapseAll());
        var options=new ToolStripDropDownButton("დეტალები",Art.Icon("book_open")){AccessibleName="დეტალების ჩვენება"};
        foreach(var name in new[]{"ტელეფონი და ქალაქი","ელფოსტა","მისამართი","თარიღები","კომპაქტური"}){
            var kind=(DetailMode)options.DropDownItems.Count;
            var item=new ToolStripMenuItem(name,Art.Icon(new[]{"telephone","email","map","pencil","group"}[(int)kind])){
                Checked=kind==tree.Detail
            };
            item.Click+=(_,_)=>{
                tree.Detail=kind;
                foreach(ToolStripMenuItem choice in options.DropDownItems)choice.Checked=choice==item;
                tree.Focus();
            };
            options.DropDownItems.Add(item);
        }
        nav.Items.Add(options);
        box.Controls.AddRange([tree,nav,find,level,mode]);
        var popup=new ContextMenuStrip();
        popup.Items.Add("ქვეკლიენტის დამატება",Art.Icon("user_add"),(_,_)=>Run(()=>{if(current!=null)Add(current.Id);}));
        popup.Items.Add("იერარქიაში ჩვენება",Art.Icon("group"),(_,_)=>Locate());
        popup.Items.Add("ს/კ-ის კოპირება",Art.Icon("page_white_add"),(_,_)=>Run(()=>{if(current?.TaxId is string id)Clipboard.SetText(id);}));
        var copyPhone=popup.Items.Add("ნომრის კოპირება",Art.Icon("telephone"),(_,_)=>Run(()=>CopyPrimary(current?.Phones)));
        var copyEmail=popup.Items.Add("ელფოსტის კოპირება",Art.Icon("email"),(_,_)=>Run(()=>CopyPrimary(current?.Emails)));
        popup.Opening+=(_,e)=>{
            e.Cancel=tree.SelectedNode is not ClientNode;
            popup.Items[2].Enabled=current?.TaxId!=null;
            copyPhone.Enabled=current?.Phones.Count>0;
            copyEmail.Enabled=current?.Emails.Count>0;
        };
        tree.NodeMouseClick+=(_,e)=>{if(e.Button==MouseButtons.Right)tree.SelectedNode=e.Node;};
        tree.ContextMenuStrip=popup;
    }

    static void CopyPrimary(List<Contact>? entries){
        if(entries?.FirstOrDefault(p=>p.IsPrimary) is Contact contact)Clipboard.SetText(contact.Value);
    }

    void Caption()=>title.Text=current!=null&&drafts.Contains(current.Id)?"ახალი კლიენტი":"რეკვიზიტები";
    void BuildEditor(){
        var top=new Panel{Dock=DockStyle.Top,Height=177,Padding=new Padding(0,0,0,6)};
        var header=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=4};
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
        for(int i=0;i<4;i++)header.RowStyles.Add(new RowStyle(SizeType.Percent,25));
        void Field(string caption,Control field,int col,int row,int span=1){
            header.Controls.Add(new Label{Text=caption,AutoSize=true,Anchor=AnchorStyles.Left},col,row);
            field.Anchor=AnchorStyles.Left|AnchorStyles.Right;field.Dock=DockStyle.None;
            header.Controls.Add(field,col+1,row);header.SetColumnSpan(field,span);
        }
        Panel WithButton(Control field,Button action){
            var host=new Panel{Height=28};
            field.Dock=DockStyle.Fill;
            host.Controls.AddRange([field,action]);
            return host;
        }
        Field("დასახელება *",legal,0,0,3);
        Field("ს/კ *",WithButton(vat,rs),0,1);Field("ბრენდი",trade,2,1);
        Field("მშობელი",WithButton(parent,goParent),0,2,3);
        rs.Click+=Lookup;
        goParent.Click+=(_,_)=>{
            if(parent.SelectedItem is Client target)Reveal(target);
        };
        tax.Items.AddRange(["უცნობია","დიახ","არა"]);
        tax.Width=88;tax.Dock=DockStyle.None;tax.DropDownWidth=100;
        var flags=new FlowLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,WrapContents=false};
        flags.Controls.AddRange([new Label{Text="გადასახადის გადამხდელი",AutoSize=true,Anchor=AnchorStyles.Left},tax,archived]);
        archived.Anchor=AnchorStyles.Left;
        header.Controls.Add(flags,0,3);header.SetColumnSpan(flags,4);
        title.Controls.Add(header);
        var cats=new GroupBox{Text="კატეგორიები",Dock=DockStyle.Right,Width=178,Padding=new Padding(6)};
        categories.Columns.Add("კატეგორია",160);
        categories.Resize+=(_,_)=>categories.Columns[0].Width=Math.Max(100,categories.ClientSize.Width-3);
        var actions=Bar();actions.Dock=DockStyle.Bottom;actions.GripStyle=ToolStripGripStyle.Hidden;
        Tool(actions,"ახალი","add",()=>EditCategory(null));
        var edit=Tool(actions,"შეცვლა","pencil",()=>{if(categories.SelectedItems.Count>0)EditCategory(categories.SelectedItems[0].Tag as Category);});
        edit.Enabled=false;
        categories.SelectedIndexChanged+=(_,_)=>edit.Enabled=categories.SelectedItems.Count>0;
        cats.Controls.AddRange([categories,actions]);top.Controls.AddRange([title,cats]);
        editor.Controls.AddRange([tabs,top,dates]);
    }

    void AddCategory(Category cat,bool check){
        using var swatch=new Bitmap(16,16);
        using(var g=Graphics.FromImage(swatch)){
            using var fill=new SolidBrush(Art.ColorOf(cat));
            g.FillRectangle(fill,2,2,12,12);g.DrawRectangle(SystemPens.ControlDarkDark,2,2,12,12);
        }
        var images=categories.SmallImageList!.Images;
        _=categories.SmallImageList!.Handle;images.Add(swatch);
        categories.Items.Add(new ListViewItem(cat.Label,images.Count-1){Tag=cat,Checked=check});
    }
}
