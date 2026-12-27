using GLGOffice.Clients;

// A single editor is shared by identity, overview and contact rows. It lives
// above the native controls so it can extend beyond narrow subitem bounds.
internal sealed class FieldEditor : Panel
{
    internal readonly TextBox Input=new(){Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle};
    readonly Label problem=new(){Dock=DockStyle.Bottom,TextAlign=ContentAlignment.MiddleLeft,
        AccessibleRole=AccessibleRole.Alert,LiveSetting=System.Windows.Forms.Automation.AutomationLiveSetting.Assertive,Font=Office.Toolbar,Visible=false,Height=24};
    readonly Button apply=Office.Button("","accept",29),cancel=Office.Button("","cancel",29);
    internal event Action<bool>? Finish;
    internal FieldEditor()
    {
        Visible=false;
        Padding=new Padding(2);
        BorderStyle=BorderStyle.FixedSingle;
        BackColor=Office.Contrast?SystemColors.Window:Color.FromArgb(255,224,138);
        problem.ForeColor=Office.Contrast?SystemColors.WindowText:Color.DarkRed;
        apply.AccessibleName="გამოყენება (Enter)";cancel.AccessibleName="გაუქმება (Esc)";
        apply.Dock=cancel.Dock=DockStyle.Right;
        apply.TabStop=cancel.TabStop=false;
        apply.CausesValidation=cancel.CausesValidation=false;
        apply.Click+=(_,_)=>Finish?.Invoke(true);
        cancel.Click+=(_,_)=>Finish?.Invoke(false);
        Input.TextChanged+=(_,_)=>{if(problem.Visible)Message("");};
        Controls.AddRange([Input,apply,cancel,problem]);
    }

    internal void Message(string error)
    {
        problem.Text=error;
        if(error!=""){
            var available=new Size(Math.Max(1,ClientSize.Width-Padding.Horizontal),int.MaxValue);
            problem.Height=Math.Max(LogicalToDeviceUnits(24),TextRenderer.MeasureText(error,problem.Font,
                available,TextFormatFlags.WordBreak).Height+LogicalToDeviceUnits(4));
        }
        problem.Visible=error!="";
        Height=Input.PreferredHeight+Padding.Vertical+2+(error==""?0:problem.Height);
        if(Parent!=null && Bottom>Parent.ClientSize.Height)Top=Math.Max(0,Parent.ClientSize.Height-Height);
        Input.AccessibleDescription=error==""?"Enter • გამოყენება   Esc • გაუქმება":error;
        if(error!="")problem.AccessibilityObject.RaiseLiveRegionChanged();
    }
    internal void Start(InlineField field,Rectangle rect)
    {
        Input.AccessibleName=field.Title;
        Input.Text=field.Original;
        Message("");
        MoveTo(rect);
        BringToFront();Show();Input.Focus();Input.SelectAll();
    }
    internal void MoveTo(Rectangle rect){
        Width=Math.Min(Parent!.ClientSize.Width,Math.Max(LogicalToDeviceUnits(162),rect.Width));
        Left=Math.Clamp(rect.Left-2,0,Parent.ClientSize.Width-Width);
        Top=Math.Clamp(rect.Top+(rect.Height-Input.PreferredHeight-Padding.Vertical-2)/2,0,Math.Max(0,Parent.ClientSize.Height-Height));
    }
}

internal sealed partial class DirectoryForm
{
    readonly FieldEditor inline=new();
    InlineField? editingField;
    Control? editingOrigin;
    Client? editingClient;
    object? editingTarget;

    void InstallInline()
    {
        editor.Controls.Add(inline);
        inline.Finish+=save=>FinishField(save);
        // Follow the native cell during splitter and column resizes.
        editor.SizeChanged+=(_,_)=>Reposition();
        foreach(var list in lists.Prepend(summary)){
            list.ColumnWidthChanged+=(_,_)=>Reposition();
            list.SizeChanged+=(_,_)=>Reposition();
            list.MouseWheel+=(_,_)=>{
                if(editingOrigin==list&&editingField!=null)BeginInvoke(new Action(()=>{
                    if(editingOrigin!=list||list.SelectedItems.Count==0)return;
                    list.SelectedItems[0].EnsureVisible();Reposition();
                }));
            };
        }
        // Keep the original value when validation fails, including on navigation.
        inline.Validating+=(_,e)=>{if(editingField!=null)e.Cancel=!FinishField(true,false);};
        tree.BeforeSelect+=(_,e)=>{if(!loading&&editingField!=null)e.Cancel=!FinishField(true,false);};
        tabs.Selecting+=(_,e)=>{if(editingField!=null)e.Cancel=!FinishField(true,false);};
        inline.Input.TextChanged+=(_,_)=>{
            if(editingField==null)return;
            saveButton.Enabled=true;
            status.Text=editingField.Title+"    •    Enter  გამოყენება       Esc  გაუქმება";
        };
        recordTitle.Cursor=Cursors.IBeam;
        recordTitle.Click+=(_,_)=>{if(current!=null&&!identityEditor.Visible)StartField(recordTitle,InlineField.Name(current));};
        identity.TaxId.Click+=(_,_)=>{if(current!=null)StartField(identity.TaxId,InlineField.Id(current,db.Clients.Records));};
        identity.Trader.Click+=(_,_)=>{if(current!=null)StartField(identity.Trader,InlineField.Brand(current));};
        identity.Payer.Click+=(_,_)=>{
            if(current is not {} client||!FinishField(true))return;
            var menu=new ContextMenuStrip{Font=Office.Body,Renderer=Office.Renderer};
            foreach(var (value,label) in new (bool?,string)[]{(true,"დიახ"),(false,"არა"),(null,"უცნობია")}){
                var item=new ToolStripMenuItem(label){Checked=client.IsTaxPayer==value};
                item.Click+=(_,_)=>{
                    if(current!=client||client.IsTaxPayer==value)return;
                    client.IsTaxPayer=value;Touch();SelectEntity(client);Rebuild();
                    identity.Payer.Focus();
                };
                menu.Items.Add(item);
            }
            menu.Closed+=(_,_)=>BeginInvoke(new Action(menu.Dispose));
            menu.Show(identity.Payer,0,identity.Payer.Height);
        };
        foreach(var list in lists.Prepend(summary)){
            list.MouseMove+=(_,e)=>{
                var hit=list.HitTest(e.Location);
                bool canEdit=false;
                if(current!=null&&hit.Item!=null&&hit.SubItem!=null){
                    int col=hit.Item.SubItems.IndexOf(hit.SubItem)-(list==summary?1:0);
                    object? row=list==summary?(hit.Item.Tag as ListViewItem)?.Tag:hit.Item.Tag;
                    canEdit=col>=0&&row!=null&&InlineField.CanEdit(row,col);
                }
                list.Cursor=canEdit?Cursors.IBeam:Cursors.Default;
            };
            list.MouseDoubleClick+=(_,e)=>{
                var hit=list.HitTest(e.Location);
                if(e.Button!=MouseButtons.Left||hit.Item==null||hit.SubItem==null)return;
                int col=hit.Item.SubItems.IndexOf(hit.SubItem);
                if(!StartRow(list,col)){
                    if(list==summary)Run(OpenSummary);
                    else Run(()=>Change(lists.IndexOf(list),hit.Item.Index));
                }
            };
            list.KeyDown+=(_,e)=>{
                if(e.KeyCode!=Keys.Enter||list.SelectedIndices.Count==0)return;
                e.SuppressKeyPress=true;
                if(list==summary)Run(OpenSummary);
                else Run(()=>Change(lists.IndexOf(list),list.SelectedIndices[0]));
            };
        }
    }

    int editingColumn;
    void Reposition(){
        if(editingField==null||editingOrigin is not {} origin||!inline.Visible)return;
        Rectangle rect=origin.ClientRectangle;
        if(origin is ListView list){
            if(list.SelectedItems.Count!=1)return;
            var row=list.SelectedItems[0];
            if(row.SubItems.Count<=editingColumn)return;
            rect=Cell(list,row,editingColumn);
        }
        inline.MoveTo(editor.RectangleToClient(origin.RectangleToScreen(rect)));
    }

    Rectangle Cell(ListView list,ListViewItem row,int col){
        var rect=row.SubItems[col].Bounds;
        if(col==0){
            rect.X+=LogicalToDeviceUnits(19);
            rect.Width=list.Columns[0].Width-LogicalToDeviceUnits(19);
        }
        return rect;
    }

    bool StartRow(ListView list,int? column=null)
    {
        if(current==null||list.SelectedItems.Count==0)return false;
        var row=list.SelectedItems[0];
        bool overviewRow=list==summary;
        int offset=overviewRow?1:0;
        object? target=overviewRow?(row.Tag as ListViewItem)?.Tag:row.Tag;
        if(target==null)return false;
        int part=column-offset??(target is Relationship or GLGOffice.Clients.Location?0:1);
        var field=InlineField.From(current,target,part);
        if(field==null)return false;
        row.EnsureVisible();
        int cell=part+offset;
        editingColumn=cell;
        StartField(list,field,Cell(list,row,cell),target);
        return true;
    }

    void StartField(Control origin,InlineField field,Rectangle? cell=null,object? target=null)
    {
        if(!FinishField(true))return;
        editingOrigin=origin;editingClient=current;editingField=field;editingTarget=target;
        var bounds=editor.RectangleToClient(origin.RectangleToScreen(cell??origin.ClientRectangle));
        inline.Start(field,bounds);
        status.Text=field.Title+"    •    Enter  გამოყენება       Esc  გაუქმება";
        saveButton.Enabled=true;
    }

    bool FinishField(bool apply,bool restore=true)
    {
        if(editingField is not {} field)return true;
        var origin=editingOrigin;
        var target=editingTarget;
        var client=editingClient;
        bool changed=apply&&client!=null&&current==client&&field.Original!=inline.Input.Text;
        if(changed){
            try{field.Apply(inline.Input.Text.Trim());}
            catch(InvalidDataException ex){
                inline.Message(ex.Message);
                if(restore)inline.Input.Focus();
                status.Text=ex.Message+"    •    Esc  გაუქმება";
                return false;
            }
        }
        editingField=null;editingOrigin=null;editingTarget=null;editingClient=null;
        inline.Hide();
        if(changed){
            Touch();
            void RefreshRecord(){
                if(IsDisposed||editingField!=null)return;
                if(current==client){
                    SelectEntity(client);
                    if(origin is ListView list){
                        foreach(ListViewItem item in list.Items){
                            var row=item.Tag is ListViewItem nested?nested.Tag:item.Tag;
                            if(!ReferenceEquals(row,target))continue;
                            item.Selected=item.Focused=true;
                            item.EnsureVisible();
                            break;
                        }
                    }
                }
                Rebuild();
            }
            // Never recreate the selected tree node inside its own selection event.
            if(restore)RefreshRecord();
            else BeginInvoke(new Action(RefreshRecord));
        }
        Info();
        if(restore&&origin!=null){
            if(origin.CanFocus)origin.Focus();
            else tabs.Focus();
        }
        return true;
    }
}
