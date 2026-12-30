// Kept local so field and keyboard help is available offline.
internal sealed class KeyboardGuide : Form
{
    public KeyboardGuide()
    {
        Text=L.GLGOfficeHelp;Icon=Office.AppIcon;
        Font=Office.Body;AutoScaleMode=AutoScaleMode.Dpi;BackColor=Office.PanelColor;
        ClientSize=new Size(662,695);MinimumSize=new Size(562,380);
        StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;ShowInTaskbar=false;
        var (header,_)=Office.Caption(L.WorkingWithClients,"keyboard");
        var note=new Label{
            Dock=DockStyle.Top,Height=56,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,3,10,3),
            BackColor=Office.Wash,ForeColor=Office.Ink,
            Text=L.ClientGuide
        };
        var list=new ListView{Dock=DockStyle.Fill,View=View.Details,HeaderStyle=ColumnHeaderStyle.Nonclickable,
            FullRowSelect=true,HideSelection=false,MultiSelect=false,AccessibleName=L.KeyboardShortcuts};
        Office.Dress(list);
        list.Columns.Add(L.Keys,180);list.Columns.Add(L.Action,420);
        list.Resize+=(_,_)=>list.Columns[1].Width=Math.Max(300,list.ClientSize.Width-list.Columns[0].Width-6);
        void Key(string icon,string keys,string result){
            var row=new ListViewItem(new[]{keys,result}){ImageKey=icon,ToolTipText=result,UseItemStyleForSubItems=false,
                Font=Office.Bold,ForeColor=Office.Ink};
            Office.Stripe(list,row);
        }
        Key("folder","Ctrl+O",L.OpenTheClientsFolder);
        Key("disk","Ctrl+S",L.SaveAllChanges);
        Key("user_add","Ctrl+N",L.NewClient);
        Key("group_add","Ctrl+Shift+N",L.NewSubclient);
        Key("magnifier","Ctrl+F",L.FindByNameVATIDOrContact);
        Key("group","Ctrl+H",L.ShowTheSelectedClientInTheHierarchy);
        Key("application_view_list","F6",L.SwitchBetweenTheListAndTheRecord);
        Key("application_view_list","F8  /  F11",L.DirectoryClientCard);
        Key("book_open","Alt+Left",L.ReturnFromTheDirectoryToThePrevious);
        Key("application_form_edit","Alt+P",L.ShowOrHideTheDirectoryPreview);
        Key("pencil","F2",L.EditTheSelectedFieldOrClient);
        Key("world","Alt+G",RegistryDialog.Hint);
        Key("magnifier","Alt+R",L.CheckAgainstRsOrCancel);
        Key("application_edit","Alt+F2",L.EditTheClientName);
        Key("accept","Enter",L.ApplyChangesOrOpenARecord);
        Key("cancel","Esc",L.CancelAFieldEditOrClearThe);
        Key("page_copy","Ctrl+C",L.CopyAValueOrDirectoryRow);
        Key("add","Insert",L.AddAnEntryToTheCurrentTab);
        Key("delete","Delete",L.DeleteTheSelectedEntry);
        Key("world","Alt+L",L.SwitchLanguage);
        var foot=new Panel{Dock=DockStyle.Bottom,Height=46,Padding=new Padding(10,8,10,8)};
        var close=Office.Button(L.Close,"accept",126);
        close.DialogResult=DialogResult.Cancel;close.Dock=DockStyle.Right;CancelButton=close;
        foot.Controls.Add(close);
        Controls.AddRange([list,note,header,foot]);
    }
}
