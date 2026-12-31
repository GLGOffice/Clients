using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly ToolStripStatusLabel count=new(){BorderSides=ToolStripStatusLabelBorderSides.Right,BorderStyle=Border3DStyle.SunkenOuter};
    readonly ToolStripStatusLabel state=new(){BorderSides=ToolStripStatusLabelBorderSides.Right,BorderStyle=Border3DStyle.SunkenOuter};
    ToolStripButton saveButton=null!,childButton=null!,discardDraft=null!;
    int matches;

    void InstallCommands(SplitContainer split)
    {
        detailSplit=split;
        browser.IsDraft=drafts.Contains;
        browser.IsChanged=pendingClients.Contains;
        browser.SelectionChanged+=Info;
        browser.OpenRequested+=()=>Run(()=>DisplayCard());
        browser.CopyRequested+=value=>Run(()=>{Clipboard.SetText(value);status.Text=L.Copied;});
        var menu=new MenuStrip{Renderer=Office.Renderer,Font=Office.Toolbar};
        MainMenuStrip=menu;
        var file=new ToolStripMenuItem(L.FileMenu);
        var client=new ToolStripMenuItem(L.Client);
        var view=new ToolStripMenuItem(L.View);
        menu.Items.AddRange(new ToolStripItem[]{file,client,view});
        void Command(ToolStripMenuItem group,string text,string icon,Keys keys,Action run)=>
            group.DropDownItems.Add(new ToolStripMenuItem(text,Art.Icon(icon),(_,_)=>Run(run)){ShortcutKeys=keys});
        var help=new ToolStripMenuItem(L.Help,Art.Icon("help")){Alignment=ToolStripItemAlignment.Right};
        help.DropDownItems.Add(new ToolStripMenuItem(L.KeyboardShortcuts,Art.Icon("keyboard"),
            (_,_)=>Run(ShowGuide)){ShortcutKeys=Keys.F1});
        menu.Items.Add(help);
        menu.Items.Add(language);
        void Reload(){if(folder!=null&&ConfirmPendingChanges())LoadFolder(folder);}
        void Child(){if(CommandClient is {} target)Add(target.Id);}
        Command(file,L.OpenDialog,"folder",Keys.Control|Keys.O,Open);
        Command(file,L.Save,"disk",Keys.Control|Keys.S,Save);
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(L.Exit,Art.Icon("door_out"),(_,_)=>Close());
        Command(client,L.NewClient,"user_add",Keys.Control|Keys.N,()=>Add(null));
        Command(client,L.NewSubclient,"group_add",Keys.Control|Keys.Shift|Keys.N,Child);
        Command(client,L.NewCategory,"tag",Keys.None,()=>EditCategory(null));
        Command(view,L.Directory,"application_view_list",Keys.F8,DisplayDirectory);
        Command(view,L.Card,"book_open",Keys.F11,()=>DisplayCard());
        var findEntity=new ToolStripMenuItem(RegistryDialog.Command,Art.Icon("world"),(_,_)=>Run(FindInRegistry)){
            ShortcutKeyDisplayString="Alt+G",ToolTipText=RegistryDialog.Hint};
        var checkRs=new ToolStripMenuItem(L.LookupLabel,lookupIcon,(_,_)=>ActivateLookup()){
            ShortcutKeyDisplayString="Alt+R"};
        client.DropDownItems.Add(checkRs);
        client.DropDownItems.Add(findEntity);
        client.DropDownItems.Add(L.English?"Open GeoStat register…":"საქსტატის ბიზნეს რეგისტრი…",Art.Icon("link"),(_,_)=>Run(()=>
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://br.geostat.ge/"){UseShellExecute=true})));
        client.DropDownOpening+=(_,_)=>{
            findEntity.Enabled=checkRs.Enabled=current!=null&&!browser.Visible;
            checkRs.Text=rs.Text;
            checkRs.Image=rs.Image;
            checkRs.ToolTipText=rs.AccessibleDescription;
        };
        client.DropDownItems.Add(autoNames);
        ProfileCommands(client.DropDownItems);
        client.DropDownOpening+=(_,_)=>{foreach(ToolStripItem it in client.DropDownItems.Cast<ToolStripItem>().TakeLast(3))it.Enabled=CommandClient!=null;};
        view.DropDownItems.Add(new ToolStripSeparator());
        Command(view,L.Find,"magnifier",Keys.Control|Keys.F,FocusFind);
        Command(view,L.ShowInHierarchy,"group",Keys.Control|Keys.H,Locate);
        Command(view,L.Refresh,"arrow_refresh",Keys.F5,Reload);
        var bar=Bar();
        bar.GripStyle=ToolStripGripStyle.Hidden;
        bar.Padding=new Padding(6,2,6,2);
        // One row at every height. Keep all commands reachable as the window narrows.
        bar.AutoSize=false;
        bar.Height=34;
        ToolStripButton ActionButton(string title,string icon,string shortcut,Action action){
            var b=Tool(bar,title,icon,action);
            b.Margin=new Padding(1);
            b.Tag=icon;
            b.ToolTipText=title+(shortcut==""?"":"  ("+shortcut+")");
            return b;
        }
        ActionButton(L.Open,"folder","Ctrl+O",Open);
        saveButton=ActionButton(L.Save,"disk","Ctrl+S",Save);
        bar.Items.Add(new ToolStripSeparator());
        ActionButton(L.NewClient,"user_add","Ctrl+N",()=>Add(null));
        childButton=ActionButton(L.Subclient,"group_add","Ctrl+Shift+N",Child);
        ActionButton(L.Category,"tag_red","",()=>EditCategory(null));
        bar.Items.Add(new ToolStripSeparator());
        ActionButton(L.Find,"magnifier","Ctrl+F",FocusFind);
        ActionButton(L.Hierarchy,"group","Ctrl+H",Locate);
        ActionButton(L.Refresh,"arrow_refresh","F5",Reload);
        bar.Items.Add(new ToolStripSeparator());
        showList=ActionButton(L.Directory,"application_view_detail","F8",DisplayDirectory);
        showCard=ActionButton(L.Card,"book_open","F11",()=>DisplayCard());
        discardDraft=ActionButton(L.DiscardDraft,"delete","",CancelDraft);
        discardDraft.Alignment=ToolStripItemAlignment.Right;
        discardDraft.Overflow=ToolStripItemOverflow.Never;
        bool fitting=false;
        void FitToolbar(){
            if(fitting||IsDisposed||Disposing)return;
            fitting=true;
            bar.SuspendLayout();
            try{
                int side=LogicalToDeviceUnits(16);
                bar.ImageScalingSize=new Size(side,side);
                bar.Height=Math.Max(LogicalToDeviceUnits(34),bar.Font.Height+LogicalToDeviceUnits(14));
                var commands=bar.Items.OfType<ToolStripButton>().ToArray();
                foreach(var command in commands){
                    command.DisplayStyle=ToolStripItemDisplayStyle.ImageAndText;
                    command.Padding=new Padding(4,1,4,1);
                }
                int Used()=>bar.Items.Cast<ToolStripItem>().Where(item=>item.Available)
                    .Sum(item=>item.GetPreferredSize(Size.Empty).Width+item.Margin.Horizontal);
                int available=bar.ClientSize.Width-bar.Padding.Horizontal-LogicalToDeviceUnits(12);
                if(Used()>available)foreach(var button in commands)button.Padding=new Padding(1);
                foreach(string key in new[]{"arrow_refresh","magnifier","folder","disk","group","tag_red","group_add","book_open"}){
                    if(Used()<=available)break;
                    commands.Single(b=>Equals(b.Tag,key)).DisplayStyle=ToolStripItemDisplayStyle.Image;
                }
            }finally{bar.ResumeLayout();fitting=false;}
        }
        bar.SizeChanged+=(_,_)=>FitToolbar();
        DpiChanged+=(_,_)=>FitToolbar();
        discardDraft.AvailableChanged+=(_,_)=>FitToolbar();
        Shown+=(_,_)=>FitToolbar();
        file.DropDownOpening+=(_,_)=>file.DropDownItems[1].Enabled=dirty||editingField!=null;
        client.DropDownOpening+=(_,_)=>client.DropDownItems[1].Enabled=CommandClient!=null;
        var foot=new StatusStrip{Renderer=Office.Renderer,Font=Office.Toolbar};
        state.Image=Art.Icon("disk");
        status.Image=Art.Icon("folder");
        status.ImageAlign=ContentAlignment.MiddleLeft;
        status.Padding=new Padding(6,2,4,2);
        state.Padding=count.Padding=new Padding(7,2,7,2);
        count.Image=Art.Icon("group");
        status.BorderSides=ToolStripStatusLabelBorderSides.Left;
        status.BorderStyle=Border3DStyle.SunkenOuter;
        foot.Items.AddRange(new ToolStripItem[]{state,status,count});
        // A late-created view can move in the native z-order. Keep both fill panels
        // inside a single host so neither can cover the menu or toolbars.
        var workspace=new Panel{Dock=DockStyle.Fill};
        workspace.Controls.AddRange([split,browser]);
        Controls.AddRange([workspace,bar,menu,foot]);
    }

    void ShowGuide(){
        using var guide=new KeyboardGuide();
        guide.ShowDialog(this);
    }

    void Locate(){if(browser.Visible)DisplayCard();else Reveal(current);}
    void Reveal(Client? target){
        search.Clear();mode.SelectedIndex=0;
        if(target!=null)SelectEntity(target);
        Rebuild();tree.Focus();
    }

    readonly ToolStripDropDownButton resultOptions=new(L.Details,Art.Icon("application_view_list")){AccessibleName=L.ShowDetails,Visible=false};
    void BuildExplorer(Control panel)
    {
        panel.Padding=new Padding(6,6,0,5);
        var box=new Panel{Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle,BackColor=Office.Wash};
        panel.Controls.Add(box);
        var (heading,headingText)=Office.Caption(L.Clients,"group");
        var find=new Panel{Dock=DockStyle.Top,Height=38,Padding=new Padding(7,7,7,5)};
        var clear=new RaisedButton{Dock=DockStyle.Right,Width=26,Text="×",AccessibleName=L.ClearSearch,UseVisualStyleBackColor=true};
        clear.Click+=(_,_)=>{search.Clear();search.Focus();};
        var lens=new PictureBox{Image=Art.Icon("magnifier"),Width=25,Dock=DockStyle.Left,SizeMode=PictureBoxSizeMode.CenterImage};
        search.Dock=DockStyle.Fill;
        search.PlaceholderText=L.NameVATIDContact;
        var prompt=new Label{Text=L.Find,ForeColor=Office.Ink,Dock=DockStyle.Left,Width=51,TextAlign=ContentAlignment.MiddleLeft};
        find.Controls.AddRange([search,clear,prompt,lens]);
        var groupBar=new Panel{Dock=DockStyle.Top,Height=32,Padding=new Padding(8,2,7,4)};
        mode.Dock=DockStyle.Fill;
        groupBar.Controls.AddRange([mode,new Label{Text=L.GroupBy,Dock=DockStyle.Left,TextAlign=ContentAlignment.MiddleLeft,Width=95,ForeColor=Office.Ink}]);
        search.KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Escape){search.Clear();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Enter){if(firstMatch!=null){tree.SelectedNode=firstMatch;tree.Focus();}e.SuppressKeyPress=true;}
        };
        // Place tree commands in the caption so navigation never costs a row.
        var nav=Bar();
        nav.GripStyle=ToolStripGripStyle.Hidden;
        nav.Padding=Padding.Empty;
        nav.AutoSize=false;
        nav.Dock=DockStyle.Fill;
        nav.CanOverflow=false;
        foreach(var tool in new[]{ Tool(nav,L.Expand,"bullet_toggle_plus",tree.ExpandAll),
            Tool(nav,L.Collapse,"bullet_toggle_minus",tree.CollapseAll) }){
            tool.DisplayStyle=ToolStripItemDisplayStyle.Image;
            tool.Margin=new Padding(1,0,1,0);
        }
        var slot=new Panel{Dock=DockStyle.Right,Width=54,BackColor=Color.Transparent};
        slot.Controls.Add(nav);
        heading.Controls.Add(slot);
        headingText.BringToFront();
        var options=resultOptions;
        foreach(var name in new[]{L.PhoneAndCity,L.Email,L.Address,L.Dates,L.Compact,L.Categories}){
            var kind=(DetailMode)options.DropDownItems.Count;
            var item=new ToolStripMenuItem(name,Art.Icon(new[]{"telephone","email","map","calendar","group","tag_red"}[(int)kind])){
                Checked=kind==tree.Detail
            };
            item.Click+=(_,_)=>{
                tree.Detail=kind;
                foreach(ToolStripMenuItem choice in options.DropDownItems)choice.Checked=choice==item;
                tree.Focus();
            };
            options.DropDownItems.Add(item);
        }
        options.DropDownOpening+=(_,_)=>{
            foreach(ToolStripMenuItem item in options.DropDownItems)
                item.Checked=options.DropDownItems.IndexOf(item)==(int)tree.Detail;
        };
        options.Alignment=ToolStripItemAlignment.Right;nav.Items.Add(options);
        void FitTreeTools(){
            slot.Width=nav.Items.Cast<ToolStripItem>().Where(item=>item.Available)
                .Sum(item=>item.GetPreferredSize(Size.Empty).Width+item.Margin.Horizontal)+LogicalToDeviceUnits(4);
        }
        options.AvailableChanged+=(_,_)=>FitTreeTools();
        heading.SizeChanged+=(_,_)=>FitTreeTools();
        FitTreeTools();
        box.Controls.AddRange([tree,contactPane,level,groupBar,find,heading]);
        SetupPane(box);
        var popup=new ContextMenuStrip();
        popup.Items.Add(L.AddSubclient,Art.Icon("group_add"),(_,_)=>Run(()=>{if(current!=null)Add(current.Id);}));
        popup.Items.Add(L.ShowInHierarchy,Art.Icon("group"),(_,_)=>Locate());
        popup.Items.Add(L.CopyVATID,Art.Icon("page_copy"),(_,_)=>Run(()=>{if(current?.TaxId is string id)Clipboard.SetText(id);}));
        var copyPhone=popup.Items.Add(L.CopyPhone,Art.Icon("telephone"),(_,_)=>Run(()=>CopyPrimary(current?.Phones)));
        var copyEmail=popup.Items.Add(L.CopyEmail,Art.Icon("email"),(_,_)=>Run(()=>CopyPrimary(current?.Emails)));
        popup.Opening+=(_,e)=>{
            e.Cancel=tree.SelectedNode is not ClientNode;
            popup.Items[2].Enabled=current?.TaxId!=null;
            copyPhone.Enabled=current?.Phones.Count>0;
            copyEmail.Enabled=current?.Emails.Count>0;
        };
        popup.Items.Add(new ToolStripSeparator());
        ProfileCommands(popup.Items);
        tree.NodeMouseClick+=(_,e)=>{if(e.Button==MouseButtons.Right)tree.SelectedNode=e.Node;};
        tree.ContextMenuStrip=popup;
    }

    static void CopyPrimary(List<Contact>? entries){
        if(entries?.FirstOrDefault(p=>p.IsPrimary) is Contact contact)Clipboard.SetText(contact.Value);
    }

    void BuildEditor(){
        var (caption,text)=Office.Caption("","building");
        recordTitle=text;
        entityIcon=caption.Controls.OfType<PictureBox>().Single();
        identity.Controls.Add(logoButton);
        logoButton.Click+=(_,_)=>Run(EditLogo);
        Disposed+=(_,_)=>{loadingLogo?.Cancel();logoButton.Image?.Dispose();};
        identity.ParentRequested+=Reveal;
        identity.CategoriesRequested+=ChooseTags;
        caption.Controls.AddRange([recordState,new Panel{Dock=DockStyle.Right,Width=6,BackColor=Color.Transparent},editIdentity]);
        editIdentity.Dock=DockStyle.Right;recordTitle.BringToFront();
        editIdentity.Click+=(_,_)=>Run(()=>EditIdentity(!identityEditor.Visible));
        recordTitle.AccessibleDescription=L.EditNameAltF2;
        var top=identityEditor;
        var header=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=5};
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,202));
        for(int i=0;i<5;i++)header.RowStyles.Add(new RowStyle(SizeType.Percent,20));
        void Field(string caption,Control field,int row){
            header.Controls.Add(new Label{Text=caption,AutoSize=true,Anchor=AnchorStyles.Left,ForeColor=Office.Ink},0,row);
            field.Margin=new Padding(3,1,3,1);field.Dock=DockStyle.None;
            field.Anchor=AnchorStyles.Left|AnchorStyles.Right;field.TabIndex=row;
            header.Controls.Add(field,1,row);
            if(row>1)header.SetColumnSpan(field,2);
        }
        void SearchButton(Button button,int row){
            button.Dock=DockStyle.Fill;button.Margin=new Padding(2,1,3,1);
            button.TabIndex=5+row;
            header.Controls.Add(button,2,row);
        }
        Panel WithButton(Control field,Button action){
            var host=new Panel{Height=29};
            field.Dock=DockStyle.Fill;field.TabIndex=0;
            action.Dock=DockStyle.Right;action.TabIndex=1;
            var input=new Panel{Dock=DockStyle.Fill,Padding=new Padding(0,2,6,0),TabIndex=0};
            input.Controls.Add(field);
            host.Controls.AddRange([input,action]);
            return host;
        }
        Field(L.VATIDLabel,vat,0);
        SearchButton(rs,0);
        SearchButton(registryButton,1);
        Field(L.Name,legal,1);
        Field(L.Brand,trade,2);
        header.SetColumnSpan(trade,1);
        var changeLogo=Office.Button(L.Logo+"…","picture");
        changeLogo.Click+=(_,_)=>Run(EditLogo);
        SearchButton(changeLogo,2);
        Field(L.Parent,WithButton(parent,goParent),3);
        InstallLookup();
        goParent.Click+=(_,_)=>{
            if(parent.SelectedItem is Client target)Reveal(target);
        };
        tax.Items.AddRange([L.Unknown,L.Yes,L.No]);
        tax.Width=88;tax.Dock=DockStyle.None;tax.DropDownWidth=100;
        var flags=new FlowLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,WrapContents=false,TabIndex=4};
        flags.Controls.AddRange([new Label{Text=L.Taxpayer,AutoSize=true,Anchor=AnchorStyles.Left},tax,archived]);
        archived.Anchor=AnchorStyles.Left;
        header.Controls.Add(flags,0,4);header.SetColumnSpan(flags,3);
        title.Controls.Add(header);
        var cats=new GroupBox{Text=L.Categories,Dock=DockStyle.Right,Width=186,Padding=new Padding(5),BackColor=Office.Wash};
        categories.Columns.Add(L.Category,160);
        categories.Resize+=(_,_)=>categories.Columns[0].Width=Math.Max(100,categories.ClientSize.Width-3);
        var actions=Bar();actions.Dock=DockStyle.Bottom;actions.GripStyle=ToolStripGripStyle.Hidden;
        Tool(actions,L.New,"add",()=>EditCategory(null));
        var edit=Tool(actions,L.Edit,"pencil",()=>{if(categories.SelectedItems.Count>0)EditCategory(categories.SelectedItems[0].Tag as Category);});
        edit.Enabled=false;
        categories.SelectedIndexChanged+=(_,_)=>edit.Enabled=categories.SelectedItems.Count>0;
        cats.Controls.AddRange([categories,actions]);top.Controls.AddRange([title,cats]);
        editor.Controls.AddRange([tabs,top,identity,caption,dates]);
    }

    void AddCategory(Category cat,bool check){
        using var swatch=TagArt.Paint(Art.ColorOf(cat));
        var images=categories.SmallImageList!.Images;
        _=categories.SmallImageList!.Handle;images.Add(swatch);
        categories.Items.Add(new ListViewItem(cat.Label,images.Count-1){Tag=cat,Checked=check});
    }
}
