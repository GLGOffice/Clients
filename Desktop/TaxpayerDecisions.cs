using GLGOffice.Clients;

internal enum TaxpayerChoice { Local, NoChange, Registry }

// Local and NoChange signal different decisions to the operator. Neither writes
// to the client or RS.ge. Only the registry fields are handed to ApplyTo.
internal sealed class TaxpayerDecisions
{
    readonly IReadOnlyDictionary<TaxpayerField,TaxpayerRow> rows;
    readonly Dictionary<TaxpayerField,TaxpayerChoice> pending = [];

    internal TaxpayerDecisions(TaxpayerReview review)
    {
        if (review.InvoiceOnly) throw new ArgumentException("A client comparison is required.",nameof(review));
        rows = review.Rows.ToDictionary(row => row.Field);
    }

    internal TaxpayerChoice? this[TaxpayerField field] =>
        pending.TryGetValue(field, out var choice) ? choice : null;
    internal int Count => pending.Count;
    internal int AvailableCount => rows.Keys.Count(f => Allows(f,TaxpayerChoice.Local) || Allows(f,TaxpayerChoice.Registry));
    internal TaxpayerField[] RegistryFields => rows.Keys.Where(f => this[f]==TaxpayerChoice.Registry).ToArray();

    internal bool Allows(TaxpayerField field,TaxpayerChoice choice)
    {
        var row = rows[field];
        return choice switch {
            TaxpayerChoice.Local => !row.IsEmpty && (row.CanImport || string.IsNullOrWhiteSpace(row.Incoming)),
            TaxpayerChoice.NoChange or TaxpayerChoice.Registry => row.CanImport,
            _ => false
        };
    }

    internal bool Choose(TaxpayerField field,TaxpayerChoice choice) =>
        Allows(field,choice) && pending.TryAdd(field,choice);

    internal void Undo(TaxpayerField field) => pending.Remove(field);

    internal void ChooseAll(TaxpayerChoice choice)
    {
        // Start over, so an earlier registry-only import cannot survive Keep local for all.
        pending.Clear();
        foreach (var field in rows.Keys) Choose(field,choice);
    }
}
