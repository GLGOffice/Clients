using System.Globalization;
using GLGOffice.Clients;

// Both hosts show the same RS.ge fields. Only the directory can import metadata.
internal sealed class TaxpayerDialog : Form
{
    static string T(string en, string ka) => L.English ? en : ka;
    static (string Label, string Icon) Field(TaxpayerField field) => field switch
    {
        TaxpayerField.FullName => (T("Registered name", "დასახელება"), "Client"),
        TaxpayerField.RegisteredSubject => (T("Legal form", "სამართლებრივი ფორმა"), "Register"),
        TaxpayerField.Status => (T("RS.ge status", "სტატუსი RS.ge-ზე"), "Help"),
        TaxpayerField.VatPayer => (T("VAT payer", "დღგ-ის გადამხდელი"), "Bank"),
        TaxpayerField.StartDate => (T("RS.ge start date", "დაწყების თარიღი"), "Time"),
        TaxpayerField.NonResident => (T("Non-resident", "არარეზიდენტი"), "World"),
        TaxpayerField.Mortgage => (T("Pledge / mortgage", "გირავნობა / იპოთეკა"), "Address"),
        TaxpayerField.Sequestration => (T("Seizure", "ყადაღა"), "Locked"),
        TaxpayerField.AdditionalStatus => (T("Additional status", "დამატებითი სტატუსი"), "File"),
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    readonly TaxpayerReview review;
    readonly Panel viewport = new() { Dock = DockStyle.Fill, AutoScroll = true, TabIndex = 0 };
    readonly TableLayoutPanel table = new() {
        Dock = DockStyle.Top, Margin = Padding.Empty, BackColor = Luna.Edge,
        CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
    };
    readonly Label count = new() { Dock = DockStyle.Right, TextAlign = ContentAlignment.MiddleRight,
        Font = Luna.Toolbar, ForeColor = Luna.Ink, BackColor = Color.Transparent, Width = 180 };
    readonly Dictionary<TaxpayerField, CheckBox> choices = [];
    internal IReadOnlyDictionary<TaxpayerField, CheckBox> Choices => choices;
    internal TaxpayerField[] Selected => choices.Where(p => p.Value.Checked).Select(p => p.Key).ToArray();
    internal readonly Button Apply;
    readonly Func<string,bool> confirmReplacement;
    internal readonly Button ClearSelection, SelectBlanks;
    readonly ToolTip hints = new();
    readonly List<Image> images = [];
    bool sizing;

    static string Display(TaxpayerField field, string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "—";
        if (field == TaxpayerField.StartDate &&
            DateTime.TryParseExact(raw,"M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
            return date.ToString("dd/MM/yyyy HH:mm:ss",CultureInfo.InvariantCulture);
        return raw;
    }

    internal TaxpayerDialog(TaxpayerReview source, Func<string, Image> icon, Icon appIcon,
        Func<string,bool>? confirmReplacement = null)
    {
        review = source;
        bool invoice = source.InvoiceOnly;
        Icon = appIcon;
        Text = L.LookupLabel;
        Font = Luna.Body;
        AutoScaleDimensions = new SizeF(96,96);
        AutoScaleMode = AutoScaleMode.Dpi;
        this.confirmReplacement = confirmReplacement ?? (prompt => MessageBox.Show(this, prompt, Text, MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = ShowInTaskbar = false;
        ForeColor = Luna.Ink;
        BackColor = Luna.Wash;
        ClientSize = new Size(invoice ? 728 : 932, 438);
        MinimumSize = new Size(invoice ? 552 : 720, 345);
        Image Picture(string key)
        {
            var image = icon(key);
            images.Add(image);
            return image;
        }
        PictureBox Symbol(string key) => new() { Dock = DockStyle.Left, Width = 27,
            SizeMode = PictureBoxSizeMode.CenterImage, BackColor = Color.Transparent, Image = Picture(key) };
        var heading = new PaneHeader();
        heading.Controls.AddRange([PaneHeader.Title($"RS.ge   •   {L.VATID}   {source.Info.TaxId}"), Symbol("Find"), count]);
        var hint = new Label {
            Text = invoice ? T("Name on invoice", "სახელი ინვოისში") + "    " + Display(TaxpayerField.FullName,source.Rows[0].Current)
                : T("Check the values to copy from RS.ge. Only checked rows will change.",
                    "მონიშნეთ RS.ge-დან გადმოსატანი მონაცემები. შეიცვლება მხოლოდ მონიშნული ველები."),
            AutoEllipsis = true, UseMnemonic = false, Dock = DockStyle.Top, Height = 31, Padding = new Padding(9,0,9,0),
            TextAlign = ContentAlignment.MiddleLeft, ForeColor = Luna.Ink
        };
        hints.SetToolTip(hint,hint.Text);
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 45, BackColor = Luna.PanelColor, TabIndex = 1 };
        Button Action(string title, string key, int width, int tab) => new RaisedButton {
            Width = width, Height = 29, Margin = new Padding(3,0,3,0), Image = Picture(key),
            Font = Luna.Toolbar, Text = title, AccessibleName = title, TabIndex = tab,
            TextImageRelation = TextImageRelation.ImageBeforeText
        };
        SelectBlanks = Action(T("Select blanks", "ცარიელი ველები"), "SelectBlanks", 158, 0);
        ClearSelection = Action(T("Clear selection", "არჩევის მოხსნა"), "ClearSelection", 152, 1);
        hints.SetToolTip(ClearSelection,T("Uncheck all rows. No values will be deleted.",
            "მოხსენით მონიშვნა ყველა ველს. მონაცემები არ წაიშლება."));
        SelectBlanks.Enabled = source.Rows.Any(r => r.CanImport && r.IsEmpty);
        SelectBlanks.Click += (_,_) => {
            foreach (var row in review.Rows)
                if (choices.TryGetValue(row.Field, out var box)) box.Checked = row.IsEmpty;
        };
        ClearSelection.Click += (_,_) => { foreach (var box in choices.Values) box.Checked = false; };
        Apply = Action(invoice ? T("Use name", "სახელის გამოყენება") : T("Apply selected", "მონიშნულის მიღება"), "OK", 181, 0);
        var close = Action(L.Cancel, "Cancel", 128, 1);
        close.DialogResult = DialogResult.Cancel;
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 328, Padding = new Padding(0,8,0,0),
            WrapContents = false, TabIndex = 1 };
        right.Controls.AddRange([Apply,close]);
        var left = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 326, Padding = new Padding(5,8,0,0),
            WrapContents = false, TabIndex = 0, Visible = !invoice };
        left.Controls.AddRange([SelectBlanks,ClearSelection]);
        footer.Controls.AddRange([left,right]);
        CancelButton = close;
        Apply.Click += (_,_) => AcceptSelection();

        table.SuspendLayout();
        table.ColumnCount = invoice ? 2 : 4;
        table.RowCount = source.Rows.Count+1;
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,L.English ? 178 : 212));
        if (!invoice) {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,44));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,L.English ? 128 : 142));
        }
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,invoice ? 100 : 56));
        for (int i=0; i<table.RowCount; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
        Label Cell(string text, int col, int row, Color background, bool bold=false, bool center=false)
        {
            var label = new Label { Text = text, UseMnemonic = false, AutoSize = false, Dock = DockStyle.Fill,
                Margin = Padding.Empty, Font = bold ? Luna.Bold : Luna.Body, BackColor = background,
                ForeColor = Luna.Ink, Padding = new Padding(center ? 2 : 7,0,center ? 2 : 7,0),
                TextAlign = center ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft };
            table.Controls.Add(label,col,row);
            return label;
        }
        void AddIcon(Label label, string key)
        {
            label.Padding = new Padding(30,0,3,0);
            var glyph = Symbol(key);
            glyph.Dock = DockStyle.None;
            label.Controls.Add(glyph);
            void Align() => glyph.SetBounds(0,0,label.Padding.Left,label.ClientSize.Height);
            label.Resize += (_,_) => Align();
            Align();
        }
        const int field = 0, current = 1, action = 2;
        int incoming = table.ColumnCount-1;
        Cell(T("Field","ველი"),field,0,Luna.PanelColor,true);
        if (!invoice) {
            Cell(T("Current","არსებული"),current,0,Luna.PanelColor,true);
            Cell(T("Action","მოქმედება"),action,0,Luna.PanelColor,true,true);
        }
        Cell(invoice ? "RS.ge" : T("Registry","რეესტრი"),incoming,0,Luna.PanelColor,true);
        for (int row=1; row<=source.Rows.Count; row++) {
            var entry = source.Rows[row-1];
            var (caption,key) = Field(entry.Field);
            var bg = row%2 == 1 ? Luna.Paper : Luna.Wash;
            var label = Cell(caption,field,row,bg);
            AddIcon(label,key);
            var after = Cell(Display(entry.Field,entry.Incoming),incoming,row,bg,entry.Field==TaxpayerField.FullName);
            after.AccessibleName = "RS.ge • " + caption + " • " + after.Text;
            hints.SetToolTip(after,entry.Incoming);
            if (invoice) continue;
            var before = Cell(Display(entry.Field,entry.Current),current,row,bg);
            before.AccessibleName = T("Current","არსებული") + " • " + caption + " • " + before.Text;
            hints.SetToolTip(before,entry.Current);
            // Keep one grid for all four states. The checkbox slot is empty for
            // non-actions, so the icons and captions line up even in wrapped rows.
            bool add = entry.IsEmpty;
            bool missing = string.IsNullOrWhiteSpace(entry.Incoming);
            var (title, symbol, ink, tint) = !entry.CanImport
                ? missing
                    ? (T("No data","არ არის"),"Missing",Luna.Subtle,Color.FromArgb(241,242,244))
                    : (T("Same","იგივე"),"Same",Color.FromArgb(32,74,130),Color.FromArgb(228,239,253))
                : add
                    ? (T("Add","დამატება"),"Insert",Color.FromArgb(19,96,51),Color.FromArgb(201,239,208))
                    : (T("Replace","შეცვლა"),"Replace",Color.FromArgb(152,39,39),Color.FromArgb(255,216,211));
            const int slot = 26;
            var strip = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, TabIndex = row,
                BackColor = Luna.Contrast ? bg : tint, TabStop = false };
            var verb = new Label { Text = title, Font = Luna.Toolbar, UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill,
                ForeColor = Luna.Contrast ? Luna.Ink : ink, BackColor = Color.Transparent };
            var mark = Symbol(symbol);
            mark.Width = 23;
            strip.Controls.AddRange([verb,mark]);
            table.Controls.Add(strip,action,row);
            if (!entry.CanImport) {
                strip.Padding = new Padding(slot,0,0,0);
                verb.AccessibleName = caption + " • " + title;
                var help = missing ? T("RS.ge returned no value. The current value stays unchanged.",
                    "RS.ge-ზე მონაცემი არ არის. არსებული მნიშვნელობა უცვლელი დარჩება.")
                    : T("The values match.","მონაცემები ემთხვევა.");
                verb.AccessibleDescription = help;
                foreach (Control part in new Control[]{strip,mark,verb}) hints.SetToolTip(part,help);
                continue;
            }
            var select = new CheckBox {
                CheckAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Left, Width = slot,
                AutoSize = false, UseVisualStyleBackColor = false, BackColor = Color.Transparent,
                TabIndex = 0, AccessibleName = title + " • " + caption,
                AccessibleDescription = before.AccessibleName + " → " + after.AccessibleName
            };
            strip.Controls.Add(select);
            strip.Cursor = Cursors.Hand;
            choices.Add(entry.Field,select);
            foreach (Control part in strip.Controls) hints.SetToolTip(part,select.AccessibleDescription);
            strip.Paint += (_,e) => {
                if (select.Focused) ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(strip.ClientRectangle,-2,-2));
            };
            select.GotFocus += (_,_) => strip.Invalidate(true);
            select.LostFocus += (_,_) => strip.Invalidate(true);
            void Highlight() {
                if (Luna.Contrast) return;
                strip.BackColor = select.Checked ? tint : Luna.Mix(Color.White,tint,40);
                before.BackColor = select.Checked && !add ? Color.FromArgb(255,236,233) : bg;
                after.BackColor = select.Checked ? Color.FromArgb(222,246,222) : bg;
            }
            Highlight();
            select.CheckedChanged += (_,_) => { Highlight(); UpdateSelection(); };
            foreach (Control target in new Control[]{label,label.Controls[0],after,strip,mark,verb}) {
                target.Cursor = Cursors.Hand;
                target.Click += (_,_) => { select.Focus(); select.Checked = !select.Checked; };
            }
        }
        table.ResumeLayout();
        viewport.Controls.Add(table);
        var frame = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8,0,8,7), TabIndex = 0 };
        frame.Controls.Add(viewport);
        Controls.AddRange([frame,hint,heading,footer]);
        // Size the rows before the first modal paint. Shown can be queued
        // behind a caller's BeginInvoke when entering a nested message loop.
        Load += (_,_) => {
            FitRows();
            // Leave room for long additional statuses without losing the footer
            // on a small screen. Resizing after the first paint is user-controlled.
            int space = Screen.FromControl(this).WorkingArea.Height-Height-LogicalToDeviceUnits(24);
            int needed = table.Height-viewport.ClientSize.Height;
            if (needed>0 && space>0) Height += Math.Min(space,needed);
        };
        table.SizeChanged += (_,_) => FitRows();
        Shown += (_,_) => {
            FitRows();
            if (choices.Count>0) choices.Values.First().Focus();
            else if (Apply.Enabled) Apply.Focus();
            else close.Focus();
        };
        UpdateSelection();
    }

    void FitRows()
    {
        if (sizing || table.Width < 100 || !IsHandleCreated) return;
        sizing = true;
        int measuredWidth = table.Width;
        try {
            table.PerformLayout();
            var widths = table.GetColumnWidths();
            int total = table.RowCount+1;
            table.SuspendLayout();
            for (int row=0; row<table.RowCount; row++) {
                int height = LogicalToDeviceUnits(row==0 ? 27 : 30);
                for (int col=0; col<widths.Length; col++) {
                    if (table.GetControlFromPosition(col,row) is not Label cell) continue;
                    int w = Math.Max(1,widths[col]-cell.Padding.Horizontal-LogicalToDeviceUnits(3));
                    var size = TextRenderer.MeasureText(cell.Text,cell.Font,new Size(w,int.MaxValue),
                        TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl);
                    height = Math.Max(height,size.Height+LogicalToDeviceUnits(8));
                }
                table.RowStyles[row].Height = height;
                total += height;
            }
            table.Height = total;
            viewport.AutoScrollMinSize = new Size(0,total);
        } finally {
            table.ResumeLayout(true);
            sizing = false;
        }
        // Showing a scrollbar narrows the available columns. Remeasure any
        // newly wrapped text before the user can scroll to the last field.
        if (table.Width < measuredWidth) FitRows();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // The read-only invoice table has no tab stops. Keep scrolling available
        // when the focus is on a footer button or a comparison checkbox.
        if (viewport.VerticalScroll.Visible) {
            viewport.PerformLayout();
            int page = Math.Max(1,viewport.ClientSize.Height-LogicalToDeviceUnits(30));
            int y = -viewport.AutoScrollPosition.Y;
            int bottom = Math.Max(0,table.Height-viewport.ClientSize.Height);
            switch (keyData) {
                case Keys.PageDown: y += page; break;
                case Keys.PageUp: y -= page; break;
                case Keys.Home: y = 0; break;
                case Keys.End: y = bottom; break;
                default: return base.ProcessCmdKey(ref msg,keyData);
            }
            viewport.AutoScrollPosition = new Point(0,Math.Clamp(y,0,bottom));
            return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }

    // Used by both native UI smoke suites at normal and minimum window sizes.
    internal void CheckLayout(bool compact = false)
    {
        if (!compact && table.Height>viewport.ClientSize.Height)
            throw new InvalidOperationException($"RS.ge default view cuts off the table at {viewport.ClientSize.Height}/{table.Height}");
        if (compact) {
            var message = new Message();
            if (!ProcessCmdKey(ref message,Keys.End) || table.Bottom>viewport.ClientSize.Height ||
                !ProcessCmdKey(ref message,Keys.Home) || table.Top!=0)
                throw new InvalidOperationException($"RS.ge keyboard scrolling failed at {table.Bounds} in {viewport.ClientSize} with {viewport.DisplayRectangle} and {viewport.AutoScrollMinSize}");
        }
        var widths = table.GetColumnWidths();
        if (widths.Any(w=>w<=0) || viewport.HorizontalScroll.Visible)
            throw new InvalidOperationException($"RS.ge comparison width {string.Join(",",widths)}");
        int? iconLeft = null, textLeft = null;
        foreach (Control cell in table.Controls) {
            if (cell.Height<cell.Font.Height || !table.ClientRectangle.Contains(cell.Bounds))
                throw new InvalidOperationException($"RS.ge cell {cell.Text} clipped at {cell.Bounds} in {table.Size}");
            if (!review.InvoiceOnly && table.GetColumn(cell)==2 && table.GetRow(cell)>0) {
                var actionIcon = cell.Controls.OfType<PictureBox>().Single();
                var caption = cell.Controls.OfType<Label>().Single();
                var check = cell.Controls.OfType<CheckBox>().SingleOrDefault();
                iconLeft ??= actionIcon.Left;
                textLeft ??= caption.Left;
                if (actionIcon.Image==null || actionIcon.Left!=iconLeft || caption.Left!=textLeft ||
                    actionIcon.Right>caption.Left || caption.PreferredWidth>caption.Width ||
                    actionIcon.Top!=caption.Top || actionIcon.Height!=caption.Height ||
                    (check!=null && (check.Right>actionIcon.Left || string.IsNullOrWhiteSpace(check.AccessibleName))))
                    throw new InvalidOperationException($"Misaligned action {caption.Text} in {cell.Bounds} with {actionIcon.Bounds}, {caption.Bounds}");
                continue;
            }
            foreach (var glyph in cell.Controls.OfType<PictureBox>())
                if (Math.Abs(glyph.Top*2+glyph.Height-cell.Height)>1 || glyph.Right>cell.Padding.Left)
                    throw new InvalidOperationException("Misaligned RS.ge field icon");
        }
        foreach (var h in new[]{21,22,25,28,33,42}) {
            var row = new Rectangle(2,7,150,h);
            var image = Luna.CenterIcon(row,4,16);
            int text = Luna.CenterY(row,Font.Height);
            if (!row.Contains(image) || Math.Abs(image.Top*2+image.Height-text*2-Font.Height)>1)
                throw new InvalidOperationException("Inconsistent text and icon centre");
        }
    }

    void UpdateSelection()
    {
        if (review.InvoiceOnly) {
            Apply.Enabled = review.Rows[0].CanImport;
            count.Text = T("Invoice name only","მხოლოდ სახელი");
            return;
        }
        int selected = Selected.Length;
        count.Text = T($"Selected   {selected} / {choices.Count}",$"არჩეულია   {selected} / {choices.Count}");
        ClearSelection.Enabled = Apply.Enabled = selected > 0;
    }

    void AcceptSelection()
    {
        if (!review.InvoiceOnly) {
            var selected = Selected;
            var replace = review.Rows.Where(r=>selected.Contains(r.Field) && !r.IsEmpty)
                .Select(r=>Field(r.Field).Label).ToArray();
            if (replace.Length>0 && !confirmReplacement(
                T("Replace these existing values?","შეიცვალოს არსებული მონაცემები?") +
                Environment.NewLine + string.Join(Environment.NewLine,replace))) return;
        }
        DialogResult = DialogResult.OK;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            hints.Dispose();
            foreach (var image in images) image.Dispose();
            images.Clear();
        }
        base.Dispose(disposing);
    }
}
