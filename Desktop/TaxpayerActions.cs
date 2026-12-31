using GLGOffice.Clients;

internal sealed class TaxpayerActions : ComparisonActions<TaxpayerChoice>
{
    internal static readonly TaxpayerChoice[] Order =
        [TaxpayerChoice.Local,TaxpayerChoice.NoChange,TaxpayerChoice.Registry];
    internal static string Title(TaxpayerChoice choice) => choice switch {
        TaxpayerChoice.Local => L.English ? "Keep local" : "არსებული",
        TaxpayerChoice.NoChange => L.English ? "No change" : "უცვლელად",
        TaxpayerChoice.Registry => L.English ? "Use registry" : "რეესტრიდან",
        _ => throw new ArgumentOutOfRangeException(nameof(choice))
    };

    readonly TaxpayerDecisions decisions;
    readonly TaxpayerField field;
    internal event Action? Changed;

    internal TaxpayerActions(TaxpayerDecisions decisions, TaxpayerField field, string caption,
        ComparisonValue current, ComparisonValue registry, Func<string,Image> picture, ToolTip hints)
        : base(caption,current,registry,Order.Select(choice=>new ComparisonOption<TaxpayerChoice>(
            choice,Title(choice),choice switch {
                TaxpayerChoice.Local => L.English ? $"Keep local value • {current.Text}" : $"არსებულის დატოვება • {current.Text}",
                TaxpayerChoice.NoChange => L.English ? "Skip this field" : "ველის გამოტოვება",
                _ => L.English ? $"Use registry value • {registry.Text}" : $"რეესტრიდან მიღება • {registry.Text}"
            },picture(choice.ToString()),decisions.Allows(field,choice))).ToArray(),picture("Undo"),hints)
    {
        this.decisions=decisions;
        this.field=field;
        Chosen+=choice=>{
            var previous=decisions[field];
            if (choice is {} value) {
                if (!decisions.Choose(field,value)) return;
            } else decisions.Undo(field);
            Preview(choice,true,previous);
            Changed?.Invoke();
        };
    }
    internal void Render()=>Preview(decisions[field]);
}
