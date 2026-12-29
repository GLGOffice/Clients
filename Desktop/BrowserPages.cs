using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly Panel overview = new(){Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle};
    Label memberHeading=null!;
    Label emptyHeading=null!;
    readonly PictureBox emptyImage=new(){SizeMode=PictureBoxSizeMode.CenterImage,Size=new Size(48,47)};
    readonly ListView members = new(){
        View=View.Details, FullRowSelect=true, MultiSelect=false, HideSelection=false,
        Dock=DockStyle.Fill, SmallImageList=Art.Icons, AccessibleName="ჯგუფის წევრები",
        HeaderStyle=ColumnHeaderStyle.Nonclickable
    };
    readonly Panel empty = new(){Dock=DockStyle.Fill,BackColor=Office.Paper,BorderStyle=BorderStyle.FixedSingle};
    readonly Label hint = new(){Height=58,ForeColor=Office.Subtle,TextAlign=ContentAlignment.MiddleCenter};
    readonly Button start = new RaisedButton{Width=210,Height=34,TextImageRelation=TextImageRelation.ImageBeforeText};
    ToolStripButton openMember=null!,editGroup=null!;

    void BuildPages(Control panel)
    {
        panel.Padding=new Padding(0,6,6,5);
        editor.Padding=Padding.Empty;
        editor.BorderStyle=BorderStyle.FixedSingle;
        Office.Dress(members);
        var actions=Bar();
        actions.GripStyle=ToolStripGripStyle.Hidden;
        openMember=Tool(actions,"გახსნა","folder",OpenMember);
        editGroup=Tool(actions,"კატეგორიის შეცვლა","pencil",()=>{
            if(tree.SelectedNode is SectionNode { Category: {} cat })EditCategory(cat);
        });
        foreach(string caption in new[]{"კლიენტი","ს/კ","ტელეფონი","ქალაქი"})members.Columns.Add(caption);
        members.Resize+=(_,_)=>{
            int w=Math.Max(500,members.ClientSize.Width-5);
            members.Columns[0].Width=w*37/100;
            members.Columns[1].Width=w*17/100;
            members.Columns[2].Width=w*26/100;
            members.Columns[3].Width=w*20/100;
        };
        members.ItemActivate+=(_,_)=>OpenMember();
        members.SelectedIndexChanged+=(_,_)=>openMember.Enabled=members.SelectedItems.Count>0;
        var (heading,memberText)=Office.Caption("","group");
        memberHeading=memberText;
        overview.Controls.AddRange([members,actions,heading]);
        var (title,emptyText)=Office.Caption("","book_open");
        emptyText.Text="GLGOffice  ·  კლიენტები";
        var box=new Panel{BackColor=Office.Paper,Size=new Size(450,232)};
        var emptyTitle=new Label{Font=Office.Heading,ForeColor=Office.Ink,Height=33,TextAlign=ContentAlignment.MiddleCenter};
        emptyHeading=emptyTitle;
        box.Controls.AddRange([emptyImage,emptyTitle,hint,start]);
        void Position(){
            box.Location=new Point((empty.ClientSize.Width-box.Width)/2,Math.Max(title.Height+6,(empty.ClientSize.Height-box.Height)/2));
            emptyImage.Location=new Point((box.Width-emptyImage.Width)/2,4);
            emptyTitle.SetBounds(0,54,box.Width,32);
            hint.SetBounds(8,86,box.Width-16,56);
            start.Location=new Point((box.Width-start.Width)/2,151);
        }
        empty.Resize+=(_,_)=>Position();
        start.UseVisualStyleBackColor=true;
        start.Click+=(_,_)=>Run(()=>{
            if(search.TextLength>0){search.Clear();search.Focus();}
            else if(folder==null)Open();
            else Add(null);
        });
        empty.Controls.AddRange([box,title]);Position();
        panel.Controls.AddRange([editor,overview,empty]);
    }

    void OpenMember()
    {
        if (members.SelectedItems.Count==0 || members.SelectedItems[0].Tag is not TreeNode node) return;
        tree.SelectedNode=node;
        node.EnsureVisible();
        tree.Focus();
    }

    void Visit(TreeNode? node)
    {
        if (node is ClientNode client)
        {
            if(current!=client.Record) SelectEntity(client.Record);
            return;
        }
        if (current!=null) SelectEntity(null);
        editor.Visible=false;
        overview.Visible=node is SectionNode;
        empty.Visible=node==null;
        if (node is SectionNode section)
        {
            memberHeading.Text=section.Text;
            editGroup.Visible=section.Category!=null;
            openMember.Enabled=false;
            members.BeginUpdate();
            members.Items.Clear();
            foreach(ClientNode n in node.Nodes)
                Office.Stripe(members,new ListViewItem(new[]{n.Text,n.Record.TaxId??"",n.Phone,n.City}){Tag=n,ImageKey=n.ImageKey});
            members.EndUpdate();
        }
        else
        {
            bool filter=search.TextLength>0;
            emptyHeading.Text=filter?"შედეგები ვერ მოიძებნა":folder==null?"კლიენტების ცნობარი":"ახალი ცნობარი";
            if(emptyImage.Tag is not bool wasFilter||wasFilter!=filter){
                emptyImage.Tag=filter;
                emptyImage.Image?.Dispose();
                emptyImage.Image=Art.Large(filter?"magnifier":"folder");
            }
            hint.Text=filter ? "სცადეთ სხვა სახელი, ს/კ ან ტელეფონის ნომერი." :
                folder==null ? "აირჩიეთ საქაღალდე კლიენტების გასახსნელად ან ახალი სიის შესაქმნელად." :
                    "სია ცარიელია. დაამატეთ პირველი კლიენტი.";
            start.Text=filter ? "ძებნის გასუფთავება" : folder==null ? "გახსნა (Ctrl+O)" : "ახალი კლიენტი (Ctrl+N)";
            string icon=filter?"delete":folder==null?"folder":"user_add";
            if(!Equals(start.Tag,icon)){
                start.Tag=icon;start.Image?.Dispose();start.Image=Art.Icon(icon);
            }
        }
    }
}
