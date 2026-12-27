using GLGOffice.Clients;

internal sealed partial class DirectoryForm
{
    readonly GroupBox overview = new(){Dock=DockStyle.Fill,Padding=new Padding(8)};
    readonly ListView members = new(){
        View=View.Details, FullRowSelect=true, MultiSelect=false, HideSelection=false,
        Dock=DockStyle.Fill, SmallImageList=Art.Icons, AccessibleName="ჯგუფის წევრები",
        HeaderStyle=ColumnHeaderStyle.Nonclickable
    };
    readonly Panel empty = new(){Dock=DockStyle.Fill,Padding=new Padding(14)};
    readonly Label hint = new(){Dock=DockStyle.Top,Height=46,TextAlign=ContentAlignment.MiddleLeft};
    readonly Button start = new(){Width=210,Height=34,TextImageRelation=TextImageRelation.ImageBeforeText};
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
            int w=Math.Max(500,members.ClientSize.Width-20);
            members.Columns[0].Width=w*37/100;
            members.Columns[1].Width=w*17/100;
            members.Columns[2].Width=w*26/100;
            members.Columns[3].Width=w*20/100;
        };
        members.ItemActivate+=(_,_)=>OpenMember();
        members.SelectedIndexChanged+=(_,_)=>openMember.Enabled=members.SelectedItems.Count>0;
        overview.Controls.AddRange([members,actions]);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Top,Height=48};
        buttons.Controls.Add(start);
        start.Click+=(_,_)=>Run(()=>{
            if(search.TextLength>0){search.Clear();search.Focus();}
            else if(folder==null)Open();
            else Add(null);
        });
        empty.Controls.AddRange([buttons,hint]);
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
            overview.Text=section.Text.Replace("&","&&");
            editGroup.Visible=section.Category!=null;
            openMember.Enabled=false;
            members.BeginUpdate();
            members.Items.Clear();
            foreach(ClientNode n in node.Nodes)
                members.Items.Add(new ListViewItem(new[]{n.Text,n.Record.TaxId??"",n.Phone,n.City}){Tag=n,ImageKey=n.ImageKey});
            members.EndUpdate();
        }
        else
        {
            bool filter=search.TextLength>0;
            hint.Text=filter ? "ვერ მოიძებნა. სცადეთ სხვა სახელი, ს/კ ან ნომერი." :
                folder==null ? "აირჩიეთ საქაღალდე კლიენტების გასახსნელად ან ახალი სიის შესაქმნელად." :
                    "სია ცარიელია. დაამატეთ პირველი კლიენტი.";
            start.Text=filter ? "ძებნის გასუფთავება" : folder==null ? "გახსნა (Ctrl+O)" : "ახალი კლიენტი (Ctrl+N)";
            start.Image=Art.Icon(filter?"delete":folder==null?"folder":"user_add");
        }
    }
}
