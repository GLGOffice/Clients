// Kept local so field and keyboard help is available offline.
internal sealed class KeyboardGuide : Form
{
    public KeyboardGuide()
    {
        Text="GLGOffice  —  დახმარება";Icon=Office.AppIcon;
        Font=Office.Body;AutoScaleMode=AutoScaleMode.Dpi;BackColor=Office.PanelColor;
        ClientSize=new Size(642,644);MinimumSize=new Size(562,380);
        StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;ShowInTaskbar=false;
        var (header,_)=Office.Caption("მუშაობა კლიენტებთან","book_open");
        var note=new Label{
            Dock=DockStyle.Top,Height=56,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,3,10,3),
            BackColor=Office.Wash,ForeColor=Office.Ink,
            Text="სახელი, ს/კ, ბრენდი ან საგადასახადო სტატუსი ერთი დაწკაპუნებით შეცვალეთ. ცხრილში ველის შესაცვლელად ორჯერ დააწკაპუნეთ მის მნიშვნელობაზე."
        };
        var list=new ListView{Dock=DockStyle.Fill,View=View.Details,HeaderStyle=ColumnHeaderStyle.Nonclickable,
            FullRowSelect=true,HideSelection=false,MultiSelect=false,AccessibleName="კლავიატურის მალსახმობები"};
        Office.Dress(list);
        list.Columns.Add("კლავიშები",180);list.Columns.Add("მოქმედება",420);
        list.Resize+=(_,_)=>list.Columns[1].Width=Math.Max(300,list.ClientSize.Width-list.Columns[0].Width-6);
        void Key(string icon,string keys,string result){
            var row=new ListViewItem(new[]{keys,result}){ImageKey=icon,ToolTipText=result,UseItemStyleForSubItems=false,
                Font=Office.Bold,ForeColor=Office.Ink};
            Office.Stripe(list,row);
        }
        Key("folder","Ctrl+O","კლიენტების საქაღალდის გახსნა");
        Key("disk","Ctrl+S","ყველა ცვლილების შენახვა");
        Key("user_add","Ctrl+N","ახალი კლიენტი");
        Key("group_add","Ctrl+Shift+N","ახალი ქვეკლიენტი");
        Key("magnifier","Ctrl+F","ძებნა სახელით, ს/კ-ით ან კონტაქტით");
        Key("group","Ctrl+H","არჩეული კლიენტის ჩვენება იერარქიაში");
        Key("application_view_list","F6","გადასვლა სიასა და ჩანაწერს შორის");
        Key("application_view_list","F8  /  F11","ცნობარი  /  კლიენტის ბარათი");
        Key("book_open","Alt+Left","ცნობარიდან წინა ხედზე დაბრუნება");
        Key("application_form_edit","Alt+P","დეტალების ჩვენება ან დამალვა ცნობარში");
        Key("pencil","F2","არჩეული ველის ან კლიენტის შეცვლა");
        Key("magnifier","Alt+R","სახელის ძიება RS.ge-ზე ან ძიების გაუქმება რედაქტორში");
        Key("application_edit","Alt+F2","კლიენტის დასახელების შეცვლა");
        Key("accept","Enter","ცვლილების გამოყენება ან ჩანაწერის გახსნა");
        Key("cancel","Esc","ველის ცვლილების გაუქმება ან ძებნის გასუფთავება");
        Key("page_copy","Ctrl+C","მნიშვნელობის ან ცნობარის სტრიქონის კოპირება");
        Key("add","Insert","ჩანაწერის დამატება მიმდინარე ჩანართში");
        Key("delete","Delete","არჩეული ჩანაწერის წაშლა");
        var foot=new Panel{Dock=DockStyle.Bottom,Height=46,Padding=new Padding(10,8,10,8)};
        var close=Office.Button("დახურვა","accept",126);
        close.DialogResult=DialogResult.Cancel;close.Dock=DockStyle.Right;CancelButton=close;
        foot.Controls.Add(close);
        Controls.AddRange([list,note,header,foot]);
    }
}
