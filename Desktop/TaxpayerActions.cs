using GLGOffice.Clients;

// A row keeps the same space and tab position when its three commands become Undo.
internal sealed class TaxpayerActions : Panel
{
    internal static readonly TaxpayerChoice[] Order =
        [TaxpayerChoice.Local,TaxpayerChoice.NoChange,TaxpayerChoice.Registry];
    internal static string Title(TaxpayerChoice choice) => choice switch {
        TaxpayerChoice.Local => L.English ? "Keep local" : "არსებული",
        TaxpayerChoice.NoChange => L.English ? "No change" : "უცვლელად",
        TaxpayerChoice.Registry => L.English ? "Use registry" : "რეესტრიდან",
        _ => throw new ArgumentOutOfRangeException(nameof(choice))
    };
    internal static Color Tint(TaxpayerChoice choice) => choice switch {
        TaxpayerChoice.Local => Luna.Red,
        TaxpayerChoice.NoChange => Luna.Blue,
        TaxpayerChoice.Registry => Luna.Green,
        _ => throw new ArgumentOutOfRangeException(nameof(choice))
    };

    readonly TaxpayerDecisions decisions;
    readonly TaxpayerField field;
    readonly string caption;
    readonly Label current, registry;
    readonly Color stripe;
    readonly ToolTip hints;
    internal readonly Dictionary<TaxpayerChoice,RaisedButton> Commands = [];
    internal readonly RaisedButton Undo;
    internal event Action? Changed;

    internal TaxpayerActions(TaxpayerDecisions decisions, TaxpayerField field, string caption,
        Label current, Label registry, Func<string,Image> picture, ToolTip hints)
    {
        this.decisions = decisions;
        this.field = field;
        this.caption = caption;
        this.current = current;
        this.registry = registry;
        this.hints = hints;
        BackColor = stripe = current.BackColor;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        TabStop = false;
        AccessibleName = caption;
        int tab = 0;
        foreach (var choice in Order) {
            bool enabled = decisions.Allows(field,choice);
            string detail = choice switch {
                TaxpayerChoice.Local => L.English ? $"Keep local value • {current.Text}" : $"არსებულის დატოვება • {current.Text}",
                TaxpayerChoice.NoChange => L.English ? "Skip this field" : "ველის გამოტოვება",
                _ => L.English ? $"Use registry value • {registry.Text}" : $"რეესტრიდან მიღება • {registry.Text}"
            };
            var command = new RaisedButton {
                Image = picture(choice.ToString()), TabIndex = tab++, Enabled = enabled,
                Tint = enabled ? Tint(choice) : SystemColors.ControlDark,
                AccessibleName = Title(choice) + " • " + caption, AccessibleDescription = detail,
                Margin = Padding.Empty, TextImageRelation = TextImageRelation.ImageBeforeText
            };
            hints.SetToolTip(command,detail);
            command.Click += (_,_) => {
                if (!decisions.Choose(field,choice)) return;
                Render(true);
                Changed?.Invoke();
            };
            Commands.Add(choice,command);
            Controls.Add(command);
        }
        Undo = new RaisedButton {
            Image = picture("Undo"), Font = Luna.Toolbar, Visible = false, TabIndex = 0,
            TextImageRelation = TextImageRelation.ImageBeforeText
        };
        Undo.Click += (_,_) => {
            var previous = decisions[field];
            if (previous == null) return;
            decisions.Undo(field);
            Render(true,previous);
            Changed?.Invoke();
        };
        Controls.Add(Undo);
        Resize += (_,_) => PositionButtons();
        PositionButtons();
    }

    void PositionButtons()
    {
        int gap = LogicalToDeviceUnits(3);
        int w = Math.Max(1,(ClientSize.Width-4*gap)/3);
        int h = Math.Min(ClientSize.Height,LogicalToDeviceUnits(24));
        int x = (ClientSize.Width-3*w-2*gap)/2, y = Luna.CenterY(ClientRectangle,h);
        for (int i=0;i<Order.Length;i++)
            Commands[Order[i]].SetBounds(x+i*(w+gap),y,w,h);
        Undo.SetBounds(x,y,3*w+2*gap,h);
    }

    internal void Render(bool focus = false, TaxpayerChoice? previous = null)
    {
        var choice = decisions[field];
        if (choice is {} selected) {
            Undo.Text = Title(selected);
            Undo.Tint = Tint(selected);
            Undo.AccessibleName = (L.English ? "Undo choice" : "არჩევის გაუქმება") + " • " + caption + " • " + Undo.Text;
            hints.SetToolTip(Undo,Undo.AccessibleName);
            Undo.Visible = true;
            if (focus) Undo.Focus();
            foreach (var button in Commands.Values) button.Visible = false;
        } else {
            foreach (var button in Commands.Values) button.Visible = true;
            if (focus && previous is {} last) Commands[last].Focus();
            Undo.Visible = false;
        }
        // A caption on Undo also communicates the choice in Windows high contrast.
        if (Luna.Contrast) return;
        current.BackColor = registry.BackColor = stripe;
        if (choice is not {} pending) return;
        var color = Luna.Mix(Color.White,Tint(pending),18);
        if (pending != TaxpayerChoice.Registry) current.BackColor = color;
        if (pending != TaxpayerChoice.Local) registry.BackColor = color;
    }
}
