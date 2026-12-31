using GLGOffice.Clients;
using Address=GLGOffice.Clients.Location;
using System.Diagnostics;
using System.Drawing.Imaging;

internal sealed partial class DirectoryForm
{
    internal static void VerifyLanguageSwitch()
    {
        bool english=L.English;
        using var first=new DirectoryForm();
        using var session=Session(first,"");
        first.Show();
        first.folder=@"C:\GLGOffice\Demo";
        first.Add(null);
        var draft=first.current!;
        first.legal.Text="სახელი";
        first.vat.Text="000000040";
        first.trade.Text="Brand";
        first.Rebuild();
        first.language.DropDownItems[english?"ka":"en"]!.PerformClick();
        Application.DoEvents();
        if (session.MainForm is not DirectoryForm next || next==first || L.English==english ||
            next.current!=draft || !next.dirty || !next.drafts.Contains(draft.Id) || !next.identityEditor.Visible ||
            next.legal.Text!="სახელი" || next.vat.Text!="000000040" || next.trade.Text!="Brand" ||
            next.saveButton.Text!=(english?"შენახვა":"Save") || next.rs.Text!=Luna.LookupLabel)
            throw new InvalidOperationException("Language change lost client draft or commands");
        next.DisplayDirectory();
        next.browser.Field.SelectedIndex=(int)FindField.Name;
        next.browser.Search.Text="სახელი";
        next.language.DropDownItems[english?"en":"ka"]!.PerformClick();
        Application.DoEvents();
        if (session.MainForm is not DirectoryForm final || final==next || L.English!=english ||
            !final.browser.Visible || final.browser.Search.Text!="სახელი" || final.browser.Selected?.Client!=draft ||
            !final.dirty || final.browser.Results.Columns[0].Text.StartsWith(L.Client)==false)
            throw new InvalidOperationException("Language change lost directory search");
    }

    // --ui-smoke only. Never open the operator's directory or call RS.ge.
    internal void Verify()
    {
        var now=new DateTime(2026,12,27,10,30,0,DateTimeKind.Utc);
        static void Check(bool ok,string description){
            if(!ok)throw new InvalidOperationException(description);
        }
        static void Capture(Form screen,string name){
            Application.DoEvents();
            screen.Refresh();
            using var image=new Bitmap(screen.Width,screen.Height);
            screen.DrawToBitmap(image,new Rectangle(Point.Empty,screen.Size));
            // WM_PRINT paints overlapping child windows in reverse order. Verify
            // actual window stacking, then capture the top control at its live bounds.
            if(screen is DirectoryForm app&&app.inline.Visible){
                var field=app.inline;
                var middle=new Point(field.Left+field.Width/2,field.Top+field.Height/2);
                Check(app.editor.GetChildAtPoint(middle)==field,"Inline field must be the foremost control");
                Check(app.editor.ClientRectangle.Contains(field.Bounds),"Editor fits the client pane");
                var rect=app.editor.RectangleToScreen(field.Bounds);
                rect.Offset(-app.Left,-app.Top);
                field.DrawToBitmap(image,rect);
            }
            if(screen is DirectoryForm {categoryMenu:{Visible:true} menu}){
                var rect=menu.Bounds;rect.Offset(-screen.Left,-screen.Top);
                Check(new Rectangle(Point.Empty,screen.Size).Contains(rect),"Menu bounds");
                menu.DrawToBitmap(image,rect);
            }
            image.Save("Clients"+name+".png",ImageFormat.Png);
        }
        void PageShot(int view,int page,DetailMode detail,string name){
            mode.SelectedIndex=view;tabs.SelectedIndex=page+1;
            tree.Detail=detail;tree.ExpandAll();tree.Focus();
            Capture(this,name);
        }
        // Exercise the actual modal code path and cancel by default.
        void DialogShot(string name,Action open,Action<Form>? exercise=null){
            bool seen=false;
            Exception? problem=null;
            BeginInvoke(new Action(()=>{
                var dialog=OwnedForms.FirstOrDefault(f=>f.Visible)??Application.OpenForms.Cast<Form>().LastOrDefault(f=>f!=this);
                if(dialog==null)return;
                try{
                    seen=true;
                    exercise?.Invoke(dialog);
                    if(dialog.Visible&&dialog.DialogResult==DialogResult.None)Capture(dialog,name);
                }catch(Exception ex){problem=ex;}
                finally{if(!dialog.IsDisposed&&dialog.Visible&&dialog.DialogResult==DialogResult.None)dialog.DialogResult=DialogResult.Cancel;}
            }));
            open();
            if(problem!=null)throw problem;
            Check(seen,"Dialog did not open "+name);
        }
        Client Demo(string name,string number,Client? owner=null){
            var day=db.Clients.Records.Count/2;
            var row=new Client{Id=Guid.NewGuid(),Name=name,TaxId=number,CreatedUtc=now.AddDays(-42+day),UpdatedUtc=now.AddDays(-day),ParentId=owner?.Id,IsTaxPayer=true};
            db.Clients.Records.Add(row);return row;
        }
        Show();
        Capture(this,"-Start");
        DialogShot("-Keyboard",ShowGuide,dialog=>{
            var legend=dialog.Controls.OfType<ListView>().Single();
            Check(legend.Items[legend.Items.Count-1].Bounds.Bottom<=legend.ClientSize.Height,"Keyboard guide shows last row");
        });
        var initial=Size;
        Size=MinimumSize;Application.DoEvents();
        var split=detailSplit;
        void CheckChrome(){
            var bar=showList.Owner!;
            foreach(var button in bar.Items.OfType<ToolStripButton>().Where(b=>b.Available)){
                Check(button.Placement==ToolStripItemPlacement.Main&&button.Image!=null&&
                    !string.IsNullOrWhiteSpace(button.AccessibleName),"Missing command "+button.Text);
                Check(!bar.Items.Cast<ToolStripItem>().Any(t=>t!=button&&t.Available&&t.Bounds.IntersectsWith(button.Bounds)),
                    "Command overlap "+button.Text);
            }
            Check(MainMenuStrip!.Visible&&bar.Visible&&browser.Parent!.Top>=bar.Bottom&&bar.Top>=MainMenuStrip.Bottom,
                $"Toolbar must be visible above directory. View {browser.Parent!.Bounds}, toolbar {bar.Bounds}, menu {MainMenuStrip.Bounds}");
        }
        Check(split.Panel2.Right<=split.ClientSize.Width&&split.Panel2.Width>=split.Panel2MinSize,"Small window clips editor");
        Size=initial;
        split.SplitterDistance=Math.Min(352,split.ClientSize.Width-split.SplitterWidth-split.Panel2MinSize);
        foreach(var (label,color) in new[]{("საბითუმო","30,95,159"),("პარტნიორი","22,126,90"),("საცალო","190,92,20"),("ექსპორტი","125,77,168")})
            db.Categories.Records.Add(new(){Id=Guid.NewGuid(),Label=label,Color=color,UpdatedUtc=now});
        var root=Demo("Demo Supply","000000001");root.TradeName="Demo";
        var branch=Demo("თბილისის ფილიალი","000000002",root);
        var depot=Demo("საწყობი • თბილისი","000000003",branch);
        var port=Demo("ბათუმის ფილიალი","000000004",root);
        var shop=Demo("Sample Market","000000005");
        var west=Demo("ქუთაისის ფილიალი","000000006",shop);
        west.Archived=true;
        root.Links.Add(new Relationship{TargetId=shop.Id,Label="პარტნიორი"});
        root.Links.Add(new Relationship{TargetId=depot.Id,Label="მიწოდება"});
        root.CategoryIds.AddRange(db.Categories.Records.Take(2).Select(x=>x.Id));
        shop.CategoryIds.Add(db.Categories.Records[2].Id);
        port.CategoryIds.Add(db.Categories.Records[0].Id);
        depot.CategoryIds.Add(db.Categories.Records[0].Id);
        root.Phones.Add(new Contact{Label="ოფისი",Value=Normalize("555123456","GE"),IsPrimary=true,Person="ნინო"});
        root.Phones.Add(new Contact{Label="საწყობი",Value="+12025550123",Person="გიორგი"});
        root.Emails.Add(new Contact{Label="ოფისი",Value="office@example.org",IsPrimary=true,Person="ნინო"});
        root.Emails.Add(new Contact{Label="ბუღალტერია",Value="billing@example.org",Person="მარიამი"});
        root.Locations.Add(new Address{Label="ოფისი",Country="საქართველო",City="თბილისი",Value="გალაკტიონ ტაბიძის ქ. 8, თბილისი",
            Street="გალაკტიონ ტაბიძის ქ.",Building="8",District="სოლოლაკი",PostalCode="0105",Unit="2",Person="ნინო",
            Region="თბილისი",Latitude=41.693m,Longitude=44.801m,IsPrimary=true});
        root.Locations.Add(new Address{Label="საწყობი",City="ბათუმი",Country="საქართველო",Value="მაგალითის ქ. 2, ბათუმი"});
        root.Metadata.Add(new Fact{Key="კოდი",Value="DEMO-001"});
        root.Metadata.Add(new Fact{Key="სამუშაო საათები",Value="09:00 – 18:00"});
        var cities=new[]{"თბილისი","თბილისი","ბათუმი","ქუთაისი","ქუთაისი"};
        int i=0;
        foreach(var c in new[]{branch,depot,port,shop,west}){
            c.Locations.Add(new Address{Label="ოფისი",City=cities[i],Country="საქართველო",Value=$"მაგალითის ქ. {i+1}, "+cities[i],IsPrimary=true});
            c.Emails.Add(new Contact{Label="ოფისი",Value=$"branch{i+1}@example.org",IsPrimary=true});
            c.Phones.Add(new Contact{Label="ოფისი",Value=$"+1202555013{i}",IsPrimary=true});
            i++;
        }
        var testIcon=new Client{TaxId="00000000001"};
        var legacyIcon=new Client{Metadata=[new Fact{Key="GLGOffice.Clients.Icon",Value="house"}]};
        Check(Upgrade(legacyIcon)&&legacyIcon.EntityType==EntityType.Branch&&legacyIcon.Metadata.Count==0,"Legacy icon conversion");
        Check(EntityIcons.Options.All(x=>Art.Icons.Images.ContainsKey(x.Key)),"Missing FatCow entity image");
        branch.Locations[0].Region=depot.Locations[0].Region="თბილისი";
        branch.Locations[0].District=depot.Locations[0].District="სოლოლაკი";
        branch.Locations[0].Street="ლადო ასათიანის ქ.";depot.Locations[0].Street="გალაკტიონ ტაბიძის ქ.";
        branch.Locations[0].Latitude=41.6902m;branch.Locations[0].Longitude=44.7994m;
        depot.Locations[0].Latitude=41.6922m;depot.Locations[0].Longitude=44.8035m;
        port.Locations[0].Region=root.Locations[1].Region="აჭარა";
        shop.Locations[0].Region=west.Locations[0].Region="იმერეთი";
        Check(EntityIcons.For(testIcon)=="user"&&EntityIcons.For(branch)=="building"&&EntityIcons.For(root)=="building","Detect entity icon");
        depot.EntityType=EntityType.Warehouse;shop.EntityType=EntityType.Market;
        testIcon.EntityType=EntityType.Group;Check(EntityIcons.For(testIcon)=="group","Manual icon");
        testIcon.EntityType=EntityType.Auto;Check(EntityIcons.For(testIcon)=="user"&&testIcon.Metadata.Count==0,"Automatic icon reset");
        var legacy=new Client{Phone="555 12 34 56",City="Test",Address="First"};
        Check(Upgrade(legacy)&&legacy.Phones.Single().Value=="+995555123456"&&!Upgrade(legacy),"Legacy conversion");
        db.Validate();
        // In-memory fixture only. Do not save to this example path.
        folder=@"C:\GLGOffice\Demo";
        SelectEntity(root);
        for(i=0;i<mode.Items.Count;i++){
            mode.SelectedIndex=i;Rebuild();tree.ExpandAll();Application.DoEvents();
            Check(tree.Nodes.Count>0&&tree.SelectedNode?.Tag==root,"Tree mode "+i);
        }
        for(i=0;i<level.Items.Count;i++){mode.SelectedIndex=2;level.SelectedIndex=i;Rebuild();}
        Check(!parent.Items.Contains(branch)&&lists[0].Items.Count==2,"Bad editor binding");
        mode.SelectedIndex=0;tree.ExpandAll();Rebuild();
        Check(tree.Nodes[0].IsExpanded&&categories.CheckedItems.Count==2&&recordTabs[0].Text.Contains("(2)"),"Classic bindings");
        search.Text="000000003";Check(matches==1&&firstMatch?.Level==2&&current==depot,"Nested search");
        search.Text="not-a-client";Check(matches==0&&!editor.Visible&&empty.Visible&&current==null,"Empty filter");
        Capture(this,"-NoResults");
        search.Text="+995 555 12 34";Check(matches==1&&current==root,"Formatted phone");
        search.Clear();Reveal(root);Check(tree.SelectedNode?.Tag==root,"Locate");
        PageShot(0,-1,DetailMode.Contacts,"");
        var languageKey = new Message();
        Check(ProcessCmdKey(ref languageKey,Keys.Alt|Keys.L),"Language shortcut");
        language.CheckAndCapture(this,"Clients");
        DisplayDirectory();Application.DoEvents();
        Check(browser.Visible&&browser.Results.Items.Count==6&&browser.Selected?.Client==root,"Directory keeps current client");
        CheckChrome();
        Capture(this,"-Directory");
        browser.SortBy(2);
        browser.Choose("tag/"+db.Categories.Records[0].Id);
        Check(browser.Results.Items.Count==3&&browser.Selected?.Client==root,"Three category members and preserved selection");
        Capture(this,"-DirectoryCategory");
        browser.Choose("city/ბათუმი");
        Check(browser.Results.Items.Count==2&&browser.Selected?.City=="ბათუმი","Include secondary city only once");
        browser.Choose("all");browser.Field.SelectedIndex=(int)FindField.Email;
        browser.FocusSearch();browser.Search.Text="billing@";
        Check(browser.Results.Items.Count==1&&browser.Selected?.Email==root.Emails[1]&&browser.Selected.MatchedField==FindField.Email,"Show actual secondary email");
        Capture(this,"-DirectoryFind");
        if(!Office.Contrast){
            var preview=browser.Results.Parent!.Controls.OfType<DirectoryPreview>().Single();
            var matchButton=preview.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<RaisedButton>()
                .Single(b=>b.Text=="billing@example.org");
            using var sample=new Bitmap(matchButton.Width,matchButton.Height);
            matchButton.DrawToBitmap(sample,matchButton.ClientRectangle);
            var shade=sample.GetPixel(sample.Width-12,sample.Height*2/3);
            Check(shade.R-shade.B>30,"Visible highlight for matching secondary email");
        }
        DisplayCard();Check(current==root&&editor.Visible,"Directory opens selected card");
        DisplayDirectory();Check(browser.Search.Text=="billing@"&&browser.Selected?.Client==root,"Back to results");
        browser.Search.Text="not-a-client";
        Check(browser.Selected==null&&!childButton.Enabled&&!showCard.Enabled,"Empty list never targets previous client");
        var navigationMessage=new Message();
        Check(ProcessCmdKey(ref navigationMessage,Keys.Alt|Keys.Left)&&!browser.Visible&&current==root,"Return without activating an empty selection");
        Check(ProcessCmdKey(ref navigationMessage,Keys.F8)&&browser.Visible&&browser.Selected==null,"F8 restores filter");
        browser.Field.SelectedIndex=(int)FindField.Phone;
        browser.Search.Text="+1 (202) 555-0123";
        Check(browser.Selected?.Phone==root.Phones[1],"Formatted secondary phone");
        browser.Search.Clear();browser.Field.SelectedIndex=0;
        browser.Jump("თ");
        Check(browser.Results.Items.Count==1&&browser.Selected?.Client==branch,"Georgian letter filter");
        browser.Jump("");browser.Choose("archive");
        Check(CommandClient==west,"Archive scoped actions");
        DisplayCard();Check(current==west,"Open an archived branch");
        DisplayDirectory();browser.Bind(db,root.Id,true);
        Size=MinimumSize;Application.DoEvents();CheckChrome();
        Check(showCard.Owner!.Height<=LogicalToDeviceUnits(40),"Compact command height "+showCard.Owner.Height);
        Check(browser.Results.Height>=150,"Directory usable at minimum size "+browser.Results.Height);
        int withPreview=browser.Results.Height;
        browser.TogglePreview();Application.DoEvents();
        Check(browser.Results.Height>withPreview&&browser.Selected?.Client==root,"Collapse and preserve selection");
        browser.TogglePreview();Application.DoEvents();browser.FocusResults();
        Check(browser.Results.SelectedItems[0].Bounds.Top>=0&&
            browser.Results.SelectedItems[0].Bounds.Bottom<=browser.Results.ClientSize.Height,"Selection after resize");
        Capture(this,"-DirectorySmall");
        Size=initial;Application.DoEvents();
        var extraNames=new[]{"ალფა","ბაზარი","გამა","დელტა","ევროპა","ვიტრინა","ზღვა","თბილისი","ისარი","კოლხეთი","ლაზიკა","მარკეტი","ნიმუში","ოფისი","პროექტი","ჟურნალი","რიონი","სამგორი","ტესტი","უბანი","ფოთი","ქუთაისი","ღელე","ყუთი","შეკვეთა","ჩაი","ცენტრი","ძველი თბილისი","წყარო","ჭადარი","ხიდი","ჯგუფი","ჰორიზონტი"};
        int originalCount=db.Clients.Records.Count;
        foreach(var name in extraNames){
            int ordinal=db.Clients.Records.Count;
            var sample=Demo(name,(ordinal+1).ToString("D9"));
            sample.Phones.Add(new Contact{Value=$"+12025550{100+ordinal}",Label="ოფისი",IsPrimary=true});
            sample.Emails.Add(new Contact{Value=$"test{ordinal}@example.org",Label="ოფისი",IsPrimary=true});
            sample.Locations.Add(new Address{Value="მაგალითი",City=cities[ordinal%cities.Length],Label="ოფისი",IsPrimary=true});
        }
        browser.Bind(db,branch.Id,true);browser.FocusResults();Application.DoEvents();
        Check(browser.Results.Items.Count==39&&browser.Selected?.Client==branch,"Long directory");
        Check(browser.LettersVisible,"Georgian alphabet fits without opening the overflow menu");
        Capture(this,"-DirectoryIndex");
        browser.Jump("ჰ");Check(browser.Results.Items.Count==1,"Last Georgian letter");
        db.Clients.Records.RemoveRange(originalCount,extraNames.Length);
        browser.Bind(db,root.Id,true);DisplayCard();
        split.SplitterDistance=Math.Min(352,split.ClientSize.Width-split.SplitterWidth-split.Panel2MinSize);
        tree.Focus();
        using(var icon=TagArt.Paint(Color.FromArgb(18,141,58))){
            using var original=(Bitmap)Art.Icon("tag_red");
            int changed=0;
            for(int x=0;x<16;x++)for(int y=0;y<16;y++){
                var a=original.GetPixel(x,y);var b=icon.GetPixel(x,y);
                Check(a.A==b.A,"Tag transparency");
                if(a.A==255&&a.GetSaturation()>.15f&&b.G>b.R)changed++;
                if(a.A==255&&a.GetSaturation()<=.15f)Check(a==b,"Neutral tag pixels");
            }
            Check(changed>4,"Tinted tag body");
        }
        Check(identity.OverflowCount==0&&!contactPane.Visible,"Compact tree hides contact shortcuts");
        int oneLine=tree.ItemHeight;
        Check(!tree.Filtering&&oneLine<=LogicalToDeviceUnits(26),"Single-line tree");
        search.Text="billing@example.org";
        Check(tree.Filtering&&tree.ItemHeight>oneLine&&current==root&&contactPane.Visible&&
            contactPane.Displayed[1]==root.Emails[1]&&tree.SelectedNode is ClientNode { Email:"billing@example.org" },"Show matching secondary email during search");
        Check(resultOptions.Placement==ToolStripItemPlacement.Main,"Search details are reachable");
        Capture(this,"-MatchedEmail");
        search.Clear();
        Check(!tree.Filtering&&tree.ItemHeight==oneLine&&!contactPane.Visible,"Compact rows on reset");
        var extras=Enumerable.Range(1,6).Select(n=>new Category{Id=Guid.NewGuid(),Label="ჯგუფი "+n,Color="130,61,153"}).ToArray();
        db.Categories.Records.AddRange(extras);
        root.CategoryIds.AddRange(extras.Select(x=>x.Id));
        SelectEntity(root);Rebuild();
        Check(identity.OverflowCount>0,"Tag overflow");
        Capture(this,"-ManyTags");
        foreach(var item in extras){db.Categories.Records.Remove(item);root.CategoryIds.Remove(item.Id);}
        SelectEntity(root);Rebuild();
        identity.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<FlowLayoutPanel>().Single()
            .Controls.OfType<RaisedButton>().First(b=>b.Visible).PerformClick();
        Check(categoryMenu?.Visible==true,"Tag assignment menu");
        Capture(this,"-Assign");
        categoryMenu!.Close();Application.DoEvents();
        var clientMenu=(ToolStripMenuItem)MainMenuStrip!.Items[1];
        var typeMenu=clientMenu.DropDownItems.OfType<ToolStripMenuItem>().Single(x=>x.Text==L.EntityKind);
        clientMenu.ShowDropDown();typeMenu.Select();typeMenu.ShowDropDown();Application.DoEvents();
        Check(typeMenu.DropDownItems.Count==Enum.GetValues<EntityType>().Length,"Entity menu coverage");
        using(var capture=new Bitmap(Width,Height)){
            DrawToBitmap(capture,new Rectangle(Point.Empty,Size));
            foreach(var popup in new[]{clientMenu.DropDown,typeMenu.DropDown}){
                var frame=popup.Bounds;frame.Offset(-Left,-Top);
                if(new Rectangle(Point.Empty,Size).Contains(frame))popup.DrawToBitmap(capture,frame);
            }
            capture.Save("Clients-EntityTypes.png",ImageFormat.Png);
        }
        typeMenu.HideDropDown();clientMenu.HideDropDown();Application.DoEvents();
        identity.Trader.PerformClick();
        Check(inline.Visible&&inline.Input.Focused,"Inline brand focus");
        inline.Input.Text="Demo Market";Capture(this,"-InlineBrand");
        FinishField(false);
        Check(root.TradeName=="Demo"&&!dirty,"Escape preserves the brand");
        tree.Focus();
        var msg=new Message();
        Check(ProcessCmdKey(ref msg,Keys.F2)&&legal.Visible&&categories.Visible,"F2 edits identity");
        void CheckIdentityLayout()
        {
            var controls=new Control[]{legal,vat,rs,registryButton,trade,parent,goParent,tax,archived,categories};
            foreach(var control in controls){
                var bounds=identityEditor.RectangleToClient(control.RectangleToScreen(control.ClientRectangle));
                Check(identityEditor.ClientRectangle.Contains(bounds),"Clipped identity field "+control.AccessibleName);
                Check(!controls.Any(other=>other!=control&&other.RectangleToScreen(other.ClientRectangle)
                    .IntersectsWith(control.RectangleToScreen(control.ClientRectangle))),"Overlapping identity controls");
            }
            Check(rs.AccessibleName==rs.Text&&rs.Width>=TextRenderer.MeasureText(rs.Text,rs.Font).Width+rs.LogicalToDeviceUnits(26),
                "RS.ge caption and icon fit");
            Check(vat.Width>TextRenderer.MeasureText("00000000000",vat.Font).Width,"11-digit identifier");
        }
        CheckIdentityLayout();
        Capture(this,"-Edit");
        var service=lookupTaxpayer;
        lookupTaxpayer=async(_,token)=>{await Task.Delay(Timeout.Infinite,token);throw new InvalidOperationException("Uncancelled request");};
        vat.Focus();
        Check(SelectNextControl(vat,true,true,true,false)&&legal.Focused,"Tab from tax ID to legal name");
        var lookupBounds=rs.Bounds;
        Check(ProcessCmdKey(ref msg,Keys.Alt|Keys.R)&&rs.Text==Luna.CancelLookupLabel,"Start lookup with keyboard");
        CheckIdentityLayout();
        Capture(this,"-LookupCancel");
        Check(ProcessCmdKey(ref msg,Keys.Alt|Keys.R),"Cancel lookup with keyboard");
        for(int wait=0;wait<100&&request!=null;wait++){Application.DoEvents();Thread.Sleep(5);}
        lookupTaxpayer=service;
        Check(request==null&&rs.Text==Luna.LookupLabel&&rs.Bounds==lookupBounds&&legal.Text==root.Name,"Cancel preserves name and bounds");
        Check(SelectNextControl(rs,true,true,true,false)&&registryButton.Focused,"Tab between search buttons");
        Check(ProcessCmdKey(ref msg,Keys.F2)&&identity.Visible&&!legal.Visible&&!dirty,"F2 returns to record");
        Check(!firstContact.Visible&&summary.Visible,"Use the directory overview when there are contacts");
        Check(summary.Items.Count==12,"Contact and child overview");
        Check(summary.Items[4].SubItems[2].Text=="გალაკტიონ ტაბიძის ქ. 8"&&
            lists[2].Items[0].SubItems[1].Text==root.Locations[0].Value,"City display preserves exact address");
        summary.Items[0].Selected=true;OpenSummary();
        Check(tabs.SelectedTab==recordTabs[0]&&lists[0].SelectedIndices.Count==1,"Overview row navigation");
        PageShot(0,0,DetailMode.Contacts,"-Phones");
        PageShot(1,2,DetailMode.Contacts,"-Categories");
        tree.SelectedNode=tree.Nodes.Cast<SectionNode>().Single(n=>n.Category==db.Categories.Records[0]);
        Check(overview.Visible&&members.Items.Count==3&&!editor.Visible,"Group overview");
        Capture(this,"-Members");
        members.Items[0].Selected=true;OpenMember();Check(current==root&&editor.Visible,"Open group member");
        level.SelectedIndex=4;
        PageShot(5,-1,DetailMode.Tags,"-Tags");
        Reveal(west);Capture(this,"-Archived");
        Reveal(root);
        PageShot(2,2,DetailMode.Email,"-Location");
        tree.SelectedNode=tree.Nodes.Find(root.Id.ToString(),true).Cast<ClientNode>().Single(n=>n.City=="ბათუმი");
        Check(lists[2].SelectedItems.Count==1&&lists[2].SelectedItems[0].Tag==root.Locations[1],"Use actual branch address, including non-primary sites");
        Capture(this,"-Location");
        var district=Branches(tree.Nodes).OfType<SectionNode>().Single(n=>n.Label=="სოლოლაკი");
        Check(district.Nodes.Count==2&&district.MemberCount==3,"Nested counts by district");
        tree.SelectedNode=district;
        Check(members.Items.Count==3,"Distinct clients in group overview");
        TogglePlace(district);
        Check(tree.SelectedNode is SectionNode{Flat:true} flat&&flat.Nodes.Count==3&&flat.Nodes.Cast<TreeNode>().All(n=>n is ClientNode),"District flattened");
        Capture(this,"-LocationFlat");
        TogglePlace((SectionNode)tree.SelectedNode!);
        tree.SelectedNode=tree.Nodes.Find(root.Id.ToString(),true).First();
        PageShot(3,3,DetailMode.Dates,"-Created");
        PageShot(4,0,DetailMode.Address,"-Modified");
        PageShot(5,1,DetailMode.Compact,"-Flat");
        PageShot(6,4,DetailMode.Contacts,"-Links");
        Reveal(root);tabs.SelectedIndex=0;search.Text="000000003";search.Focus();
        Capture(this,"-Search");
        Reveal(root);
        string[] names=["-Phone","-Email","-Address","-Metadata","-Relationship"];
        for(i=0;i<names.Length;i++){
            tabs.SelectedTab=recordTabs[i];
            DialogShot(names[i],()=>Change(i,0));
        }
        tabs.SelectedTab=recordTabs[1];
        DialogShot("-InvalidEmail",()=>Change(1,0),form=>{
            var fields=form.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<TextBox>();
            fields.Single(f=>f.AccessibleName==L.Email).Text="office@";
            form.AcceptButton!.PerformClick();
            Check(form.DialogResult==DialogResult.None&&form.Controls.OfType<Label>().Any(l=>l.Text.Contains(L.Email,StringComparison.OrdinalIgnoreCase)),"Email validation");
        });
        Check(root.Emails[0].Value=="office@example.org","Preserve original email");
        DialogShot("-Category",()=>EditCategory(db.Categories.Records[0]));
        var sampleRs=new TaxpayerInfo(root.TaxId!,"შპს დემო მომარაგება","აქტიური","შპს","12/23/2026 12:00:00 AM","კი",
            "რეგისტრირებული არ არის",null,"დამატებითი სატესტო სტატუსი • გრძელი ჩანაწერი გადადის მეორე ხაზზე",null);
        var example=new Client {TaxId=root.TaxId,Name=root.Name,Metadata=[
            new(){Key="RS.ge.Status",Value="პასიური"},new(){Key="RS.ge.RegisteredSubject",Value="შპს"},
            new(){Key="RS.ge.Sequestration",Value="შენახული მნიშვნელობა"}]};
        string? declinedPrompt=null;
        using(var compare=new TaxpayerDialog(TaxpayerReview.ForClient(example,sampleRs),TaxpayerIcon,Office.AppIcon,
            text=>{declinedPrompt=text;return false;})){
            DialogShot("-Lookup",()=>compare.ShowDialog(this),_=>{
                const TaxpayerChoice local=TaxpayerChoice.Local, skip=TaxpayerChoice.NoChange, remote=TaxpayerChoice.Registry;
                var name=compare.Actions[TaxpayerField.FullName];
                var statusRow=compare.Actions[TaxpayerField.Status];
                var vatRow=compare.Actions[TaxpayerField.VatPayer];
                var dateRow=compare.Actions[TaxpayerField.StartDate];
                var localOnly=compare.Actions[TaxpayerField.Sequestration];
                Check(!compare.Apply.Enabled&&compare.RegistryFields.Length==0,"Choices start empty");
                Check(compare.Actions.Values.All(a=>a.Commands.Count==3&&a.Commands.Values.All(b=>b.Visible)&&!a.Undo.Visible),
                    "Show three actions on every row");
                void Enabled(TaxpayerField field,params TaxpayerChoice[] expected){
                    var commands=compare.Actions[field].Commands;
                    Check(commands.Where(e=>e.Value.Enabled).Select(e=>e.Key).SequenceEqual(expected),"Valid actions for "+field);
                }
                Enabled(TaxpayerField.FullName,local,skip,remote);
                Enabled(TaxpayerField.RegisteredSubject);
                Enabled(TaxpayerField.NonResident);
                Enabled(TaxpayerField.Sequestration,local);
                Enabled(TaxpayerField.VatPayer,skip,remote);
                Check(name.Commands[remote].Focus()&&compare.SelectNextControl(name.Commands[remote],true,true,true,false)&&
                    statusRow.Commands[local].Focused,"Tab skips matching values");
                compare.CheckLayout();
                Capture(compare,"-LookupInitial");
                statusRow.Commands[local].PerformClick();
                Check(statusRow.Undo.Focused&&statusRow.Commands.Values.All(b=>!b.Visible)&&compare.Apply.Enabled&&
                    compare.RegistryFields.Length==0,"Local decision is reversible and makes no writes");
                Check(statusRow.Undo.Text==(L.English?"Undo":"გაუქმება")&&statusRow.Local.Font.Bold&&
                    statusRow.Other.Font.Strikeout&&statusRow.Undo.AccessibleName!.Contains(TaxpayerActions.Title(local)),
                    "Undo describes the selected action and local wins");
                statusRow.Undo.PerformClick();
                Check(statusRow.Local.Font.Style==FontStyle.Regular&&statusRow.Other.Font.Style==FontStyle.Regular&&
                    statusRow.Other.BackColor==statusRow.Local.BackColor,"Undo resets both values");
                Check(statusRow.Commands[local].Focused&&!statusRow.Undo.Visible&&!compare.Apply.Enabled,"Undo restores focus and choices");
                compare.Bulk[remote].PerformClick();
                Check(compare.RegistryFields.Length==6&&!localOnly.Undo.Visible&&localOnly.Commands[local].Visible,
                    "Bulk registry skips absent and matching data");
                compare.CheckLayout();
                Capture(compare,"-LookupBulk");
                compare.Bulk[local].PerformClick();
                Check(compare.RegistryFields.Length==0&&localOnly.Undo.Visible&&!vatRow.Undo.Visible,
                    "Keep local for all removes every pending registry write");
                compare.Bulk[skip].PerformClick();
                Check(!localOnly.Undo.Visible&&vatRow.Undo.Visible&&compare.RegistryFields.Length==0,"Skip all writes nothing");
                foreach(var row in compare.Actions.Values.Where(a=>a.Undo.Visible)) row.Undo.PerformClick();
                Check(!compare.Apply.Enabled,"Undo every choice");
                name.Commands[local].PerformClick();
                dateRow.Commands[skip].PerformClick();
                statusRow.Commands[remote].PerformClick();
                vatRow.Commands[remote].PerformClick();
                Check(statusRow.Local.Font.Strikeout&&statusRow.Other.Font.Bold&&!vatRow.Local.Font.Strikeout&&
                    vatRow.Other.Font.Bold&&dateRow.Local.Mark==ValueMark.Skipped&&dateRow.Other.Font.Style==FontStyle.Regular,
                    "Discard only real values and leave skipped rows neutral");
                Check(compare.Apply.Enabled&&compare.RegistryFields.SequenceEqual([TaxpayerField.Status,TaxpayerField.VatPayer])&&
                    example.Metadata.Count==3&&example.Metadata[0].Value=="პასიური"&&example.Name==root.Name,
                    "Only registry choices may eventually change a value");
                compare.CheckLayout();
                Capture(compare,"-Lookup");
                compare.Size=compare.MinimumSize;
                Application.DoEvents();compare.CheckLayout(compact:true);
                Capture(compare,"-LookupSmall");
                compare.Apply.PerformClick();
                Check(declinedPrompt?.Contains(L.English?"RS.ge status":"სტატუსი RS.ge-ზე")==true&&
                    !declinedPrompt.Contains(L.English?"VAT payer":"დღგ-ის გადამხდელი")&&
                    !declinedPrompt.Contains(L.English?"Registered name":"დასახელება")&&
                    compare.DialogResult==DialogResult.None&&compare.RegistryFields.Length==2,
                    "Declining replacement keeps decisions pending");
                compare.DialogResult=DialogResult.Cancel;
            });
            Check(example.Metadata.Count==3&&example.Metadata[0].Value=="პასიური","Cancel preserves existing values");
        }
        tabs.SelectedTab=recordTabs[0];
        lists[0].Items[1].Selected=true;
        var actions=recordTabs[0].Controls.OfType<ToolStrip>().Single();
        DialogShot("-Delete",()=>actions.Items[2].PerformClick());
        Check(root.Phones.Count==2&&!dirty,"Cancelled dialogs must not change records");
        using(var fields=new EntryDialog("Address","house","")){
            var address=new AddressFields(fields,fields.Field(L.Address,"Manual"),root.Locations[0]);
            address.Apply(new Address{City="Town"});
            Check(address.Build() is {City:"Town",PostalCode:"0105",Building:"8",Unit:"2",Street:not null},"Missing reverse fields retain manual values");
        }
        using(var rural=new EntryDialog(L.Address,"house",root.ToString(),true)){
            rural.Field(L.Label,"Village");
            var field=rural.Field(L.Address,null);
            rural.Field(L.Person,null);
            rural.Primary(new CheckBox{Checked=true,Enabled=false});
            var village=new AddressFields(rural,field,new Address{Country="საქართველო",Region="სამეგრელო-ზემო სვანეთი",City="უშგული",District="მესტია"});
            Check(village.Build() is {Street:null,PostalCode:null},"Rural editor permits missing street and postal code");
            rural.Show(this);Capture(rural,"-Village");rural.Close();
        }
        using(var unpinned=new NearbyDialog(root,root.Locations[1],db.Clients.Records.ToArray())){
            unpinned.Show(this);Application.DoEvents();
            Check(unpinned.Origin.SelectedIndex<0&&!unpinned.ShowMap.Enabled,"An unpinned branch must not silently use the main office");
            unpinned.Close();
        }
        using(var nearby=new NearbyDialog(root,root.Locations[0],db.Clients.Records.ToArray())){
            nearby.Show(this);Application.DoEvents();
            Check(nearby.Results.Items.Count==2&&nearby.Selection?.Client==depot,"Nearby list distance order");
            nearby.Radius.Value=0.1m;Check(nearby.Results.Items.Count==0,"Limit distance");
            nearby.Radius.Value=1;
            Capture(nearby,"-NearbyList");
            nearby.ShowMap.PerformClick();Application.DoEvents();
            var timer=Stopwatch.StartNew();
            while(!nearby.Map.IsReady&&timer.ElapsedMilliseconds<9000){Application.DoEvents();Thread.Sleep(40);}
            Check(nearby.Map.Visible&&nearby.Map.Width>200,"Nearby map is visible");
            Capture(nearby,"-Nearby");
            nearby.Size=nearby.MinimumSize;Application.DoEvents();
            Check(nearby.Results.Columns.Cast<ColumnHeader>().Sum(h=>h.Width)<=nearby.Results.ClientSize.Width,"Fit distance column");
            Capture(nearby,"-NearbySmall");
            nearby.Close();
        }
        using(var map=new MapDialog(root.Locations[0].Value,(41.693,44.801))){
            map.Show(this);
            var watch=Stopwatch.StartNew();
            while(!map.Map.IsReady && watch.ElapsedMilliseconds<12000){Application.DoEvents();Thread.Sleep(40);}
            Capture(map,"-Map");
            map.Close();
        }
        Reveal(root);tabs.SelectedIndex=0;
        summary.Focus();summary.Items[2].Selected=summary.Items[2].Focused=true;
        Check(ProcessCmdKey(ref msg,Keys.F2)&&inline.Visible,"F2 on overview");
        inline.Input.Text="office@";
        Check(!FinishField(true)&&inline.Visible&&root.Emails[0].Value=="office@example.org","Invalid email stays in the field");
        tree.SelectedNode=tree.Nodes[1];
        Check(current==root&&tree.SelectedNode?.Tag==root,"Block navigation on invalid input");
        Capture(this,"-InlineInvalid");
        inline.Input.Text="contact@example.org";
        Capture(this,"-InlineEmail");
        Check(ProcessCmdKey(ref msg,Keys.Escape)&&!dirty&&root.Emails[0].Value=="office@example.org","Cancel inline email");
        identity.TaxId.PerformClick();inline.Input.Text=branch.TaxId;
        Check(!FinishField(true)&&root.TaxId=="000000001","Inline duplicate VAT guard");
        FinishField(false);
        Add(branch.Id);
        Check(vat.Focused&&vat.Top<legal.Top,"VAT ID is first on a new card");
        lookupDelay.Interval=60;
        int queries=0;
        lookupTaxpayer=(id,token)=>{queries++;return Task.FromResult(new TaxpayerInfo(id,"Demo "+id,Status:"აქტიური",VatPayer:"კი"));};
        vat.Text="0000000";vat.Text="000000017";vat.Text="000000007";
        for(int wait=0;wait<100&&queries==0;wait++){Application.DoEvents();Thread.Sleep(5);}
        Check(queries==1&&legal.Text=="Demo 000000007"&&current!.Metadata.Count==0,"Debounced lookup uses final complete ID");
        lookupTaxpayer=(id,token)=>Task.FromResult(sampleRs with{TaxId=id});
        DialogShot("-LookupApply",()=>rs.PerformClick(),form=>{
            var compare=(TaxpayerDialog)form;
            compare.Actions[TaxpayerField.FullName].Commands[TaxpayerChoice.Local].PerformClick();
            compare.Actions[TaxpayerField.Status].Commands[TaxpayerChoice.NoChange].PerformClick();
            compare.Actions[TaxpayerField.VatPayer].Commands[TaxpayerChoice.Registry].PerformClick();
            Check(current!.Metadata.Count==0,"No writes before confirmation");
            compare.Apply.PerformClick();
        });
        Check(current!.Metadata.Single().Key=="RS.ge.VatPayer"&&current.Name==legal.Text&&
            legal.Text=="Demo 000000007"&&current.IsTaxPayer==null&&lists[3].Items.Count==1,"Import only VAT metadata");
        current.Metadata.Clear();FillLists();
        var late=new TaskCompletionSource<TaxpayerInfo>();
        lookupTaxpayer=(_,_)=>late.Task;
        legal.Clear();vat.Focus();vat.Text="000000018";
        for(int wait=0;wait<100&&request==null;wait++){Application.DoEvents();Thread.Sleep(5);}
        Check(request!=null,"Lookup started");
        legal.Text="Manual";
        late.SetResult(new TaxpayerInfo("000000018","Late result"));Application.DoEvents();
        Check(legal.Text=="Manual"&&request==null,"Late result cannot replace a manual edit");
        lookupTaxpayer=service;lookupDelay.Interval=800;
        vat.Clear();legal.Text="საბურთალო";
        DialogShot("-Registry",FindInRegistry,form=>{
            var dialog=(RegistryDialog)form;
            dialog.Display(new([new("000000008","საბურთალო მარკეტი","შპს","აქტიური"),
                new("000000007","საბურთალოს ფილიალი","შპს","აქტიური"),
                new("000000009","საბურთალო ჯგუფი","სს","ლიკვიდაცია")],1,3,false));
            var results=dialog.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<ListView>()).Single();
            results.Items[1].Selected=results.Items[1].Focused=true;
            results.Focus();Application.DoEvents();
            Capture(dialog,"-Registry");
            Check(dialog.Selection?.TaxId=="000000007"&&dialog.UseSelection.Enabled,"Second registry row selected");
            dialog.UseSelection.PerformClick();
            Check(dialog.Accepted?.TaxId=="000000007"&&dialog.DialogResult==DialogResult.OK,"Confirm selection");
        });
        Check(current?.TaxId=="000000007"&&current.Name=="საბურთალოს ფილიალი"&&current.ParentId==branch.Id,"Selected registry name and identifier "+current);
        Rebuild();Capture(this,"-New");
        var draftSize=Size;Size=MinimumSize;Application.DoEvents();
        CheckChrome();Check(discardDraft.Available,"Missing discard action");
        Capture(this,"-NewSmall");
        Size=draftSize;Application.DoEvents();
        Check(!contactPane.Visible,"Empty draft has one set of primary actions");
        Check(current?.ParentId==branch.Id&&dirty&&firstContact.Visible&&!summary.Visible,"Child creation and first contact actions");
        DialogShot("-Unsaved",()=>ConfirmPendingChanges());
        Check(!actions.Items[1].Enabled&&!actions.Items[2].Enabled,"Stale contact actions");
        DialogShot("-CancelDraft",CancelDraft,form=>{
            Capture(form,"-CancelDraft");
            form.DialogResult=DialogResult.Yes;
        });
        Check(current==branch&&!dirty&&db.Clients.Records.Count==6,"Discard draft");
        Reveal(root);tabs.SelectedTab=recordTabs[0];
        lists[0].Items[1].Selected=true;
        actions.Items[3].PerformClick();
        Check(root.Phones[1].IsPrimary&&!root.Phones[0].IsPrimary&&tree.SelectedNode is ClientNode n&&
            n.Phone==PhoneText(root.Phones[1].Value),"Primary contact change");
        Size=MinimumSize;Application.DoEvents();
        EditIdentity(true);Application.DoEvents();
        Check(legal.Visible&&legal.Width>100&&categories.ClientSize.Width>100&&tabs.ClientSize.Height>85,"Minimum usable editor size");
        CheckIdentityLayout();
        Capture(this,"-Minimum");
        EditIdentity(false);
        lists[0].Focus();lists[0].Items[0].Selected=true;
        Check(StartRow(lists[0]),"Inline phone");
        inline.Input.Text="555 12 34 57";
        Check(FinishField(true)&&root.Phones[0].Value=="+995555123457","Inline normalized phone");
        identity.Trader.PerformClick();inline.Input.Text="New brand";
        Check(FinishField(true)&&root.TradeName=="New brand"&&trade.Text==root.TradeName,"Commit and rebind brand");
        Check(recordState.Text==L.Modified,"Change badge");
        identity.Trader.PerformClick();inline.Input.Text="Still pending";
        tree.Focus();Application.DoEvents();
        Check(root.TradeName=="Still pending"&&!inline.Visible,"Valid focus change commits");
        identity.Trader.PerformClick();inline.Input.Text="New brand";FinishField(true);
        var phoneLabel=InlineField.From(root,root.Phones[0],0)!;
        bool duplicateBlocked=false;
        try{phoneLabel.Apply(root.Phones[1].Label);}catch(InvalidDataException){duplicateBlocked=true;}
        Check(duplicateBlocked&&root.Phones[0].Label==phoneLabel.Original,"Duplicate contact labels");
        Check(InlineField.From(root,root.Locations[0],1)==null,"Structured address remains in dialog");
        for(int change=0;change<2;change++){
            ChooseTags(identity.Trader);
            var menu=categoryMenu!;
            var option=menu.Items.OfType<ToolStripMenuItem>().First(x=>x.Text==db.Categories.Records[2].Label);
            option.PerformClick();menu.Close();Application.DoEvents();
            Check(root.CategoryIds.Contains(db.Categories.Records[2].Id)==(change==0),"Tag membership toggled");
        }
        var temp=Directory.CreateTempSubdirectory("GLGOffice-Clients-");
        try{
            DisplayDirectory();
            browser.Field.SelectedIndex=(int)FindField.Person;browser.Search.Text="მარიამი";
            Check(browser.Selected?.Email==root.Emails[1],"Search secondary contact person");
            DisplayCard();
            folder=temp.FullName;
            root.EntityType=EntityType.Group;
            using(var sample=new Bitmap(180,150)){
                using(var g=Graphics.FromImage(sample)){
                    g.Clear(Color.White);
                    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.FillEllipse(Brushes.MidnightBlue,17,2,146,146);
                    using var font=new Font("Segoe UI",65,FontStyle.Bold,GraphicsUnit.Pixel);
                    using var align=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
                    g.DrawString("DS",font,Brushes.White,new RectangleF(0,0,180,144),align);
                }
                string file=Path.Combine(folder,"demo.png");sample.Save(file,ImageFormat.Png);
                using var logo=new LogoDialog(root,null,null);
                logo.Show(this);logo.LoadImage(()=>LogoImage.Import(file),true);
                var timer=Stopwatch.StartNew();
                while(logo.Bytes==null&&timer.ElapsedMilliseconds<3000){Application.DoEvents();Thread.Sleep(10);}
                Check(logo.Bytes!=null&&logo.Embed.Checked,"Choose logo");
                logo.Link.Checked=true;
                Capture(logo,"-Logo");
                ((Button)logo.AcceptButton!).PerformClick();
                root.Logo=logo.Result;
                pendingLogos[root.Logo!.Href!]=logo.Bytes!;
            }
            Save();
            LoadFolder(temp.FullName);
            Check(current!=null&&EntityIcons.For(current)=="group","Entity type saved as V1 enum");
            Check(!dirty&&current?.Id==root.Id&&current.Phones[1].IsPrimary&&current.Phones[0].Value=="+995555123457"&&current.TradeName=="New brand"&&current.CategoryIds.Count==2,"Save and reopen");
            var descendant=db.Clients.Records.Single(c=>c.Id==depot.Id);
            Reveal(descendant);Application.DoEvents();
            var logoTimer=Stopwatch.StartNew();
            while(loadingLogo!=null&&logoTimer.ElapsedMilliseconds<3000){Application.DoEvents();Thread.Sleep(10);}
            Check(logoButton.Visible&&logoButton.Image?.Width>20&&descendant.Logo==null,"Linked logo resolved through two ancestors");
            Capture(this,"-InheritedLogo");
            using(var fallback=new LogoDialog(descendant,descendant.LogoOwner(db.Clients.Records),null,Resolve(root.Logo!))){
                fallback.Show(this);var wait=Stopwatch.StartNew();
                while(fallback.Bytes==null&&wait.ElapsedMilliseconds<3000){Application.DoEvents();Thread.Sleep(10);}
                Check(fallback.Inherit.Checked&&fallback.Bytes!=null,"Inherited preview with separate source");
                Capture(fallback,"-LogoParent");
                fallback.Close();
            }
            Reveal(db.Clients.Records.Single(c=>c.Id==root.Id));
            Size=MinimumSize;Application.DoEvents();
            Check(split.Panel2.Right<=split.ClientSize.Width&&tabs.GetTabRect(tabs.TabCount-1).Right<=tabs.Width,"Minimum editor width");
            var other=Directory.CreateDirectory(Path.Combine(temp.FullName,"empty"));
            LoadFolder(other.FullName);DisplayDirectory();
            Check(browser.Search.TextLength==0&&browser.Field.SelectedIndex==0&&browser.Selected==null,"Do not carry filters to another directory");
            LoadFolder(temp.FullName);
            Check(browser.Results.Items.Count==6&&browser.Selected!=null,"Reopen populated directory");
        }finally{temp.Delete(true);}
    }
}

internal sealed partial class TaxpayerDialog
{
    internal void CheckLayout(bool compact = false)
    {
        if (!compact && table.Height>viewport.ClientSize.Height)
            throw new InvalidOperationException($"RS.ge default view cuts off the table at {viewport.ClientSize.Height}/{table.Height}");
        if (compact) {
            var message = new Message();
            if (!ProcessCmdKey(ref message,Keys.End) || table.Bottom>viewport.ClientSize.Height ||
                !ProcessCmdKey(ref message,Keys.Home) || table.Top!=0)
                throw new InvalidOperationException($"RS.ge keyboard scrolling failed at {table.Bounds} in {viewport.ClientSize}");
        }
        if (table.GetColumnWidths().Any(w=>w<=0) || viewport.HorizontalScroll.Visible)
            throw new InvalidOperationException("RS.ge columns do not fit");
        foreach (var label in new[] { hint, all, count }) {
            var size = TextRenderer.MeasureText(label.Text,label.Font,Size.Empty,
                TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
            if (size.Width+label.Padding.Horizontal>label.ClientSize.Width || size.Height>label.ClientSize.Height)
                throw new InvalidOperationException($"RS.ge label {label.Text} needs {size} in {label.ClientSize}");
        }
        foreach (Control cell in table.Controls) {
            if (cell.Height<cell.Font.Height || !table.ClientRectangle.Contains(cell.Bounds))
                throw new InvalidOperationException($"RS.ge cell {cell.Text} clipped at {cell.Bounds} in {table.Size}");
            foreach (var glyph in cell.Controls.OfType<PictureBox>())
                if (Math.Abs(glyph.Top*2+glyph.Height-cell.Height)>1 || glyph.Right>cell.Padding.Left)
                    throw new InvalidOperationException("Misaligned RS.ge field icon");
        }
        foreach (var actions in Actions.Values) {
            var visible=actions.Controls.OfType<Button>().Where(b=>b.Visible).ToArray();
            if (visible.Length!=(actions.Undo.Visible?1:3))
                throw new InvalidOperationException("Expected three actions or only Undo");
            CheckButtons(visible);
        }
        CheckButtons(Bulk.Values.Cast<Button>().Append(Apply).Append((Button)CancelButton!));
        void CheckButtons(IEnumerable<Button> controls)
        {
            int end=0;
            foreach(var button in controls) {
                var bounds=RectangleToClient(button.RectangleToScreen(button.ClientRectangle));
                var parent=button.Parent!;
                int text=TextRenderer.MeasureText(button.Text,button.Font,Size.Empty,
                    TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width;
                if (button.Image==null || string.IsNullOrWhiteSpace(button.AccessibleName) ||
                    !parent.ClientRectangle.Contains(button.Bounds) || bounds.Left<end ||
                    (parent is TaxpayerActions && Math.Abs(button.Top*2+button.Height-parent.ClientSize.Height)>1) ||
                    text+LogicalToDeviceUnits(button.Text.Length==0?22:27)>button.Width)
                    throw new InvalidOperationException($"RS.ge action {button.AccessibleName} bounds {bounds} after {end}, text {text}, parent {parent.Size}");
                end=bounds.Right;
            }
        }
        foreach (var h in new[]{21,22,25,28,33,42}) {
            var row = new Rectangle(2,7,150,h);
            var image = Luna.CenterIcon(row,4,16);
            int text = Luna.CenterY(row,Font.Height);
            if (!row.Contains(image) || Math.Abs(image.Top*2+image.Height-text*2-Font.Height)>1)
                throw new InvalidOperationException("Inconsistent text and icon centre");
        }
    }
}
