using System.Net;
using System.Text;
using GLGOffice.Clients;

internal static class TaxpayerChecks
{
    // Synthetic records exercise names, nulls, dates and the independent VAT/status flags.
    const string Id = "001234567";
    const string Data = """
        [{"FullName":"Example  LLC","RegisteredSubject":"შპს","Status":"პასიური",
          "VatPayer":"კი","StartDate":"12/23/2026 4:23:02 PM","NonResident":"არა",
          "Mortgage":"A","Sequestration":null,"AdditionalStatus":"one, two"}]
        """;

    public static async Task Run(Action<bool,string> check)
    {
        var fixture = new Response { Body = Data };
        using var http = new HttpClient(fixture);
        var lookup = new TaxpayerLookup(http);
        var result = await lookup.GetAsync(Id);
        check(result == new TaxpayerInfo(Id,"Example  LLC","პასიური","შპს","12/23/2026 4:23:02 PM",
            "კი","A",null,"one, two","არა"),"RS.ge reads nine fields without interpreting status as VAT");
        fixture.Body = """[{"Status":null,"FullName":"Test","VatPayer":"კი"}]""";
        check(await lookup.NameAsync(Id)=="Test","Null RS.ge status allows name lookup");
        foreach (var body in new[]{
            """[{"Status":null,"FullName":null,"NonResident":"არა"}]""",
            """{"Status":-1}""","[]","[null]","[{},{}]","invalid",
            """[{"FullName":"   "}]""","""[{"FullName":42}]"""
        }) {
            fixture.Body=body;
            try { await lookup.GetAsync(Id); throw new Exception("Invalid RS.ge response accepted"); }
            catch(InvalidDataException) { }
        }
        check(true,"Reject invalid and ambiguous HTTP 200 results, including the null-name record");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        try { await lookup.GetAsync(Id,cancelled.Token); throw new Exception("RS.ge cancellation ignored"); }
        catch(OperationCanceledException) { check(true,"RS.ge cancellation"); }

        var client = new Client { Id=Guid.NewGuid(), TaxId=Id, Name="Current", IsTaxPayer=false, Archived=true,
            CreatedUtc=DateTime.UtcNow.AddDays(-1), UpdatedUtc=DateTime.UtcNow, Metadata=[
                new(){Key="rs.GE.Status",Value="აქტიური"},new(){Key="RS.ge.RegisteredSubject",Value="შპს"},
                new(){Key="RS.ge.Sequestration",Value="preserve"},new(){Key="other",Value="local"}]};
        CheckDecisions(check,client,result);
        var review = TaxpayerReview.ForClient(client,result);
        check(review.Rows.Count==9 && review.Rows.Count(r=>r.CanImport)==7 &&
            review.ApplyTo(client,[])==0 && client.Metadata.Count==4,"Review and empty selection have no side effects");
        client.Metadata[0].Value="Edited during preview";
        try {
            review.ApplyTo(client,[TaxpayerField.FullName,TaxpayerField.Status]);
            throw new Exception("Stale value overwritten");
        } catch(InvalidOperationException) { check(client.Name=="Current","Stale import leaves earlier selections untouched"); }
        client.TaxId="000000011";
        try { review.ApplyTo(client,[TaxpayerField.FullName]); throw new Exception("Stale ID accepted"); }
        catch (InvalidOperationException) { check(client.Name=="Current","Changing the ID invalidates a pending review"); }
        client.TaxId=Id;
        review=TaxpayerReview.ForClient(client,result);
        check(review.ApplyTo(client,[TaxpayerField.VatPayer,TaxpayerField.Status,TaxpayerField.Status,
            TaxpayerField.Sequestration,TaxpayerField.RegisteredSubject])==2,"Opt in by field, skip unchanged and missing values");
        check(client.Metadata.Count==5 && client.Metadata[0].Value=="პასიური" && client.Metadata[2].Value=="preserve" &&
            client.Metadata[3].Value=="local" && client.Name=="Current" && client.IsTaxPayer==false &&
            client.Archived,"Case-insensitive upsert preserves unrelated metadata, name and local flags");
        var list = new ClientList{Records=[client]};
        var restored = DirectoryStore.Parse<ClientList>(DirectoryStore.Encode(list)).Records.Single();
        check(restored.Metadata.Single(m=>m.Key=="RS.ge.VatPayer").Value=="კი","VAT metadata round trips through Clients V1");
        review = TaxpayerReview.ForClient(restored,result);
        check(review.ApplyTo(restored,Enum.GetValues<TaxpayerField>())==5 && restored.Name=="Example  LLC" &&
            restored.Metadata.Single(m=>m.Key=="RS.ge.StartDate").Value==result.StartDate &&
            TaxpayerReview.ForClient(restored,result).Rows.All(r=>!r.CanImport),"Import all remaining differences exactly once");
        var invoice = TaxpayerReview.ForInvoice(client.Name,result);
        try { invoice.ApplyTo(client,[TaxpayerField.FullName]); throw new Exception("Invoice changed the directory"); }
        catch (InvalidOperationException) { check(client.Name=="Current","Invoice comparison cannot write client records"); }
    }

    static void CheckDecisions(Action<bool,string> check,Client client,TaxpayerInfo info)
    {
        const TaxpayerChoice keep=TaxpayerChoice.Local, skip=TaxpayerChoice.NoChange, take=TaxpayerChoice.Registry;
        var review=TaxpayerReview.ForClient(client,info with { NonResident="  " });
        var decisions=new TaxpayerDecisions(review);
        void Verify(TaxpayerField field,params TaxpayerChoice[] options) =>
            check(Enum.GetValues<TaxpayerChoice>().Where(c=>decisions.Allows(field,c)).SequenceEqual(options),
                "Allowed RS.ge decisions for "+field);
        Verify(TaxpayerField.FullName,keep,skip,take);
        Verify(TaxpayerField.RegisteredSubject);
        Verify(TaxpayerField.Sequestration,keep);
        Verify(TaxpayerField.VatPayer,skip,take);
        Verify(TaxpayerField.NonResident);
        check(decisions.Count==0&&decisions.AvailableCount==7&&!decisions.Choose(TaxpayerField.Sequestration,take)&&
            !decisions.Choose(TaxpayerField.VatPayer,keep),"Empty sources cannot erase local data");
        check(decisions.Choose(TaxpayerField.Status,take)&&!decisions.Choose(TaxpayerField.Status,keep)&&
            decisions.RegistryFields.SequenceEqual([TaxpayerField.Status]),"Undo is required to reconsider a row");
        decisions.Undo(TaxpayerField.Status);
        check(decisions.Choose(TaxpayerField.Status,keep)&&decisions.RegistryFields.Length==0,"Undo then keep local");
        decisions.ChooseAll(take);
        check(decisions.Count==6&&decisions.RegistryFields.Length==6&&decisions[TaxpayerField.Sequestration]==null,
            "Registry for all stages only imports");
        decisions.ChooseAll(keep);
        check(decisions.Count==3&&decisions.RegistryFields.Length==0&&decisions[TaxpayerField.VatPayer]==null,
            "Local for all clears incompatible remote decisions");
        decisions.ChooseAll(skip);
        check(decisions.Count==6&&decisions.RegistryFields.Length==0&&decisions[TaxpayerField.Sequestration]==null,
            "No change for all never imports");
        check(client.Name=="Current"&&client.Metadata.Count==4&&client.Metadata[0].Value=="აქტიური",
            "Staging never mutates a client");
    }

    sealed class Response : HttpMessageHandler
    {
        public required string Body {get;set;}
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if(request.Method!=HttpMethod.Post||request.RequestUri?.AbsoluteUri!="https://xdata.rs.ge/TaxPayer/RSPublicInfo"||
                request.Content?.Headers.ContentType?.MediaType!="application/json"||
                await request.Content.ReadAsStringAsync(token)!="{\"IdentCode\":\"001234567\"}")
                throw new Exception("RS.ge request changed");
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(Body,Encoding.UTF8,"application/json")};
        }
    }
}
