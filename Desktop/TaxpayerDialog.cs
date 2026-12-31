using System.Globalization;
using GLGOffice.Clients;

// Only the directory imports metadata. The invoice app has its own name-only dialog.
internal sealed partial class TaxpayerDialog : Form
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
        Font = Luna.Toolbar, ForeColor = Luna.Ink, BackColor = Color.Transparent, Width = 305 };
    readonly Label hint, all;
    readonly TaxpayerDecisions decisions;
    internal readonly Dictionary<TaxpayerField,TaxpayerActions> Actions = [];
    internal readonly Dictionary<TaxpayerChoice,RaisedButton> Bulk = [];
    internal TaxpayerField[] RegistryFields => decisions.RegistryFields;
    internal readonly Button Apply;
    readonly Func<string,bool> confirmReplacement;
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
        decisions = new TaxpayerDecisions(source);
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
        ClientSize = new Size(932,438);
        MinimumSize = new Size(720,345);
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
        hint = new Label {
            Text = T("Use the arrow to undo a choice. Confirm applies only the selected registry values.",
                "ისრით გააუქმებთ არჩევანს. დადასტურებით მიიღებთ მხოლოდ არჩეულ მონაცემებს."),
            AutoEllipsis = true, UseMnemonic = false, Dock = DockStyle.Top, Height = 31, Padding = new Padding(9,0,9,0),
            TextAlign = ContentAlignment.MiddleLeft, ForeColor = Luna.Ink
        };
        hints.SetToolTip(hint,hint.Text);
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 45, BackColor = Luna.PanelColor, TabIndex = 1 };
        RaisedButton Action(string title, string key, int width, int tab) => new() {
            Width = width, Height = 29, Margin = new Padding(2,0,2,0), Image = Picture(key),
            Font = Luna.Toolbar, Text = title, AccessibleName = title, TabIndex = tab,
            TextImageRelation = TextImageRelation.ImageBeforeText
        };
        var left = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 455, Padding = new Padding(3,8,0,0),
            WrapContents = false, TabIndex = 0, AccessibleName = T("All fields","ყველა ველი") };
        all = new Label { Text = left.AccessibleName, ForeColor = Luna.Ink, Font = Luna.Toolbar,
            Width = 94, Height = 29, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleCenter };
        left.Controls.Add(all);
        foreach (var choice in TaxpayerActions.Order) {
            var button = Action(TaxpayerActions.Title(choice),choice.ToString(),choice==TaxpayerChoice.Registry ? 122 : 109,Bulk.Count);
            button.Enabled = source.Rows.Any(r=>decisions.Allows(r.Field,choice));
            button.Tint = button.Enabled ? TaxpayerActions.Tint(Bulk.Count) : SystemColors.ControlDark;
            button.AccessibleName = all.Text + " • " + button.Text;
            button.AccessibleDescription = T("Replace pending choices for all rows. Unavailable actions are skipped.",
                "ყველა ველის არჩევანი შეიცვლება. მიუწვდომელი მოქმედებები გამოტოვებული იქნება.");
            hints.SetToolTip(button,button.AccessibleName+Environment.NewLine+button.AccessibleDescription);
            button.Click += (_,_) => {
                decisions.ChooseAll(choice);
                foreach (var actions in Actions.Values) actions.Render();
                UpdateSelection();
            };
            Bulk.Add(choice,button);
            left.Controls.Add(button);
        }
        Apply = Action(T("Confirm","დადასტურება"),"OK",125,0);
        var close = Action(L.Cancel,"Cancel",104,1);
        close.DialogResult = DialogResult.Cancel;
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 243, Padding = new Padding(0,8,0,0),
            WrapContents = false, TabIndex = 1 };
        right.Controls.AddRange([Apply,close]);
        footer.Controls.AddRange([left,right]);
        CancelButton = close;
        Apply.Click += (_,_) => AcceptSelection();

        table.SuspendLayout();
        table.ColumnCount = 4;
        table.RowCount = source.Rows.Count+1;
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,L.English ? 178 : 212));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,44));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,132));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,56));
        for (int i=0; i<table.RowCount; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
        ComparisonValue Cell(string text, int col, int row, Color background, bool bold=false, bool center=false, bool hasValue=true)
        {
            var label = new ComparisonValue { Text = text, HasValue=hasValue, UseMnemonic = false, AutoSize = false, Dock = DockStyle.Fill,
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
        const int field = 0, current = 1, action = 2, incoming = 3;
        Cell(T("Field","ველი"),field,0,Luna.PanelColor,true);
        Cell(T("Current","არსებული"),current,0,Luna.PanelColor,true);
        Cell(T("Action","მოქმედება"),action,0,Luna.PanelColor,true,true);
        Cell(T("Registry","რეესტრი"),incoming,0,Luna.PanelColor,true);
        for (int row=1; row<=source.Rows.Count; row++) {
            var entry = source.Rows[row-1];
            var (caption,key) = Field(entry.Field);
            var bg = row%2 == 1 ? Luna.Paper : Luna.Wash;
            var label = Cell(caption,field,row,bg);
            AddIcon(label,key);
            var after = Cell(Display(entry.Field,entry.Incoming),incoming,row,bg,hasValue:!string.IsNullOrWhiteSpace(entry.Incoming));
            after.AccessibleName = "RS.ge • " + caption + " • " + after.Text;
            hints.SetToolTip(after,entry.Incoming);
            var before = Cell(Display(entry.Field,entry.Current),current,row,bg,hasValue:!entry.IsEmpty);
            before.AccessibleName = T("Current","არსებული") + " • " + caption + " • " + before.Text;
            hints.SetToolTip(before,entry.Current);
            var actions = new TaxpayerActions(decisions,entry.Field,caption,before,after,Picture,hints) { TabIndex=row };
            actions.Changed += UpdateSelection;
            Actions.Add(entry.Field,actions);
            table.Controls.Add(actions,action,row);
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
            var first = Actions.Values.SelectMany(a=>a.Commands.Values).FirstOrDefault(b=>b.CanSelect);
            if (first!=null) first.Focus();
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
                    // Reserve the accepted value's width before a decision changes its weight.
                    var size = TextRenderer.MeasureText(cell.Text,col is 1 or 3 ? Luna.Bold : cell.Font,new Size(w,int.MaxValue),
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
        // Scrolling also works from a footer button and when all values match.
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

    void UpdateSelection()
    {
        int changes = RegistryFields.Length;
        count.Text = T($"Reviewed   {decisions.Count} / {decisions.AvailableCount}     •     Updates   {changes}",
            $"განხილული   {decisions.Count} / {decisions.AvailableCount}     •     ცვლილება   {changes}");
        Apply.Enabled = decisions.Count>0;
    }

    void AcceptSelection()
    {
        if (!Apply.Enabled) return;
        var replace = review.Rows.Where(r=>decisions[r.Field]==TaxpayerChoice.Registry && !r.IsEmpty)
            .Select(r=>Field(r.Field).Label).ToArray();
        if (replace.Length>0 && !confirmReplacement(
            T("Replace these existing values?","შეიცვალოს არსებული მონაცემები?") +
            Environment.NewLine + string.Join(Environment.NewLine,replace))) return;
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
