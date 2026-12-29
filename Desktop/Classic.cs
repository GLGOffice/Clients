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
        browser.CopyRequested+=value=>Run(()=>{Clipboard.SetText(value);status.Text="კოპირებულია";});
        var menu=new MenuStrip{Renderer=Office.Renderer,Font=Office.Toolbar};
        MainMenuStrip=menu;
        var file=new ToolStripMenuItem("ფაილი");
        var client=new ToolStripMenuItem("კლიენტი");
        var view=new ToolStripMenuItem("ხედი");
        menu.Items.AddRange(new ToolStripItem[]{file,client,view});
        void Command(ToolStripMenuItem group,string text,string icon,Keys keys,Action run)=>
            group.DropDownItems.Add(new ToolStripMenuItem(text,Art.Icon(icon),(_,_)=>Run(run)){ShortcutKeys=keys});
        var help=new ToolStripMenuItem("დახმარება",Art.Icon("book_open")){Alignment=ToolStripItemAlignment.Right};
        help.DropDownItems.Add(new ToolStripMenuItem("კლავიატურის მალსახმობები",Art.Icon("application_view_list"),
            (_,_)=>Run(ShowGuide)){ShortcutKeys=Keys.F1});
        menu.Items.Add(help);
        void Reload(){if(folder!=null&&ConfirmPendingChanges())LoadFolder(folder);}
        void Child(){if(CommandClient is {} target)Add(target.Id);}
        Command(file,"გახსნა…","folder",Keys.Control|Keys.O,Open);
        Command(file,"შენახვა","disk",Keys.Control|Keys.S,Save);
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("გასვლა",null,(_,_)=>Close());
        Command(client,"ახალი კლიენტი","user_add",Keys.Control|Keys.N,()=>Add(null));
        Command(client,"ახალი ქვეკლიენტი","add",Keys.Control|Keys.Shift|Keys.N,Child);
        Command(client,"ახალი კატეგორია…","tag",Keys.None,()=>EditCategory(null));
        Command(view,"ცნობარი","application_view_list",Keys.F8,DisplayDirectory);
        Command(view,"ბარათი","book_open",Keys.F11,()=>DisplayCard());
        view.DropDownItems.Add(new ToolStripSeparator());
        Command(view,"ძებნა","magnifier",Keys.Control|Keys.F,FocusFind);
        Command(view,"იერარქიაში ჩვენება","group",Keys.Control|Keys.H,Locate);
        Command(view,"განახლება","arrow_refresh",Keys.F5,Reload);
        var bar=Bar();
        bar.GripStyle=ToolStripGripStyle.Hidden;
        bar.Padding=new Padding(6,2,6,2);
        bar.ImageScalingSize=new Size(32,32);
        ToolStripButton Large(string title,string icon,string shortcut,Action action){
            var b=new ToolStripButton(title,Art.Large(icon),(_,_)=>Run(action)){
                TextImageRelation=TextImageRelation.ImageAboveText,TextAlign=ContentAlignment.BottomCenter,
                ImageAlign=ContentAlignment.MiddleCenter,AccessibleName=title,Padding=new Padding(5,2,5,1),
                Margin=new Padding(1,1,1,1),ToolTipText=title+(shortcut==""?"":"  ("+shortcut+")")
            };
            bar.Items.Add(b);return b;
        }
        Large("გახსნა","folder","Ctrl+O",Open);
        saveButton=Large("შენახვა","disk","Ctrl+S",Save);
        bar.Items.Add(new ToolStripSeparator());
        Large("ახალი კლიენტი","user_add","Ctrl+N",()=>Add(null));
        childButton=Large("ქვეკლიენტი","group_add","Ctrl+Shift+N",Child);
        Large("კატეგორია","tag_red","",()=>EditCategory(null));
        bar.Items.Add(new ToolStripSeparator());
        Large("ძებნა","magnifier","Ctrl+F",FocusFind);
        Large("იერარქია","group","Ctrl+H",Locate);
        Large("განახლება","arrow_refresh","F5",Reload);
        bar.Items.Add(new ToolStripSeparator());
        showList=Large("ცნობარი","application_view_detail","F8",DisplayDirectory);
        showCard=Large("ბარათი","book_open","F11",()=>DisplayCard());
        discardDraft=Large("ახლის გაუქმება","delete","",CancelDraft);
        discardDraft.Alignment=ToolStripItemAlignment.Right;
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

    void BuildExplorer(Control panel)
    {
        panel.Padding=new Padding(6,6,0,5);
        var box=new Panel{Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle,BackColor=Office.Wash};
        panel.Controls.Add(box);
        var (heading,_)=Office.Caption("კლიენტები","group");
        var find=new Panel{Dock=DockStyle.Top,Height=38,Padding=new Padding(7,7,7,5)};
        var clear=new RaisedButton{Dock=DockStyle.Right,Width=26,Text="×",AccessibleName="ძებნის გასუფთავება",UseVisualStyleBackColor=true};
        clear.Click+=(_,_)=>{search.Clear();search.Focus();};
        var lens=new PictureBox{Image=Art.Icon("magnifier"),Width=25,Dock=DockStyle.Left,SizeMode=PictureBoxSizeMode.CenterImage};
        search.Dock=DockStyle.Fill;
        search.PlaceholderText="სახელი, ს/კ, კონტაქტი…";
        var prompt=new Label{Text="ძებნა",ForeColor=Office.Ink,Dock=DockStyle.Left,Width=51,TextAlign=ContentAlignment.MiddleLeft};
        find.Controls.AddRange([search,clear,prompt,lens]);
        var groupBar=new Panel{Dock=DockStyle.Top,Height=32,Padding=new Padding(8,2,7,4)};
        mode.Dock=DockStyle.Fill;
        groupBar.Controls.AddRange([mode,new Label{Text="დაჯგუფება",Dock=DockStyle.Left,TextAlign=ContentAlignment.MiddleLeft,Width=95,ForeColor=Office.Ink}]);
        search.KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Escape){search.Clear();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.Enter){if(firstMatch!=null){tree.SelectedNode=firstMatch;tree.Focus();}e.SuppressKeyPress=true;}
        };
        var nav=Bar();nav.GripStyle=ToolStripGripStyle.Hidden;
        Tool(nav,"გაშლა","arrow_down",()=>tree.ExpandAll());
        Tool(nav,"აკეცვა","arrow_up",()=>tree.CollapseAll());
        var options=new ToolStripDropDownButton("დეტალები",Art.Icon("application_view_list")){AccessibleName="დეტალების ჩვენება"};
        foreach(var name in new[]{"ტელეფონი და ქალაქი","ელფოსტა","მისამართი","თარიღები","კომპაქტური","კატეგორიები"}){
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
        options.Alignment=ToolStripItemAlignment.Right;nav.Items.Add(options);
        box.Controls.AddRange([tree,contactPane,nav,level,groupBar,find,heading]);
        SetupPane(box);
        var popup=new ContextMenuStrip();
        popup.Items.Add("ქვეკლიენტის დამატება",Art.Icon("user_add"),(_,_)=>Run(()=>{if(current!=null)Add(current.Id);}));
        popup.Items.Add("იერარქიაში ჩვენება",Art.Icon("group"),(_,_)=>Locate());
        popup.Items.Add("ს/კ-ის კოპირება",Art.Icon("page_copy"),(_,_)=>Run(()=>{if(current?.TaxId is string id)Clipboard.SetText(id);}));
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

    void BuildEditor(){
        var (caption,text)=Office.Caption("","building");
        recordTitle=text;
        identity.ParentRequested+=Reveal;
        identity.CategoriesRequested+=ChooseTags;
        caption.Controls.AddRange([recordState,new Panel{Dock=DockStyle.Right,Width=6,BackColor=Color.Transparent},editIdentity]);
        editIdentity.Dock=DockStyle.Right;recordTitle.BringToFront();
        editIdentity.Click+=(_,_)=>Run(()=>EditIdentity(!identityEditor.Visible));
        recordTitle.AccessibleDescription="დასახელების შეცვლა (Alt+F2)";
        var top=identityEditor;
        var header=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=5};
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<5;i++)header.RowStyles.Add(new RowStyle(SizeType.Percent,20));
        void Field(string caption,Control field,int row){
            header.Controls.Add(new Label{Text=caption,AutoSize=true,Anchor=AnchorStyles.Left,ForeColor=Office.Ink},0,row);
            field.Margin=new Padding(3,1,3,1);field.Dock=DockStyle.None;
            field.Anchor=AnchorStyles.Left|AnchorStyles.Right;field.TabIndex=row;
            header.Controls.Add(field,1,row);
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
        Field("სახელი *",legal,0);
        Field("ს/კ *",WithButton(vat,rs),1);
        Field("ბრენდი",trade,2);
        Field("მშობელი",WithButton(parent,goParent),3);
        Luna.LookupState(rs,false,lookupIcon,lookupTips);
        rs.Click+=Lookup;
        Disposed+=(_,_)=>{lookupTips.Dispose();lookupIcon.Dispose();cancelIcon.Dispose();};
        goParent.Click+=(_,_)=>{
            if(parent.SelectedItem is Client target)Reveal(target);
        };
        tax.Items.AddRange(["უცნობია","დიახ","არა"]);
        tax.Width=88;tax.Dock=DockStyle.None;tax.DropDownWidth=100;
        var flags=new FlowLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,WrapContents=false,TabIndex=4};
        flags.Controls.AddRange([new Label{Text="გადასახადის გადამხდელი",AutoSize=true,Anchor=AnchorStyles.Left},tax,archived]);
        archived.Anchor=AnchorStyles.Left;
        header.Controls.Add(flags,0,4);header.SetColumnSpan(flags,2);
        title.Controls.Add(header);
        var cats=new GroupBox{Text="კატეგორიები",Dock=DockStyle.Right,Width=186,Padding=new Padding(5),BackColor=Office.Wash};
        categories.Columns.Add("კატეგორია",160);
        categories.Resize+=(_,_)=>categories.Columns[0].Width=Math.Max(100,categories.ClientSize.Width-3);
        var actions=Bar();actions.Dock=DockStyle.Bottom;actions.GripStyle=ToolStripGripStyle.Hidden;
        Tool(actions,"ახალი","add",()=>EditCategory(null));
        var edit=Tool(actions,"შეცვლა","pencil",()=>{if(categories.SelectedItems.Count>0)EditCategory(categories.SelectedItems[0].Tag as Category);});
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
