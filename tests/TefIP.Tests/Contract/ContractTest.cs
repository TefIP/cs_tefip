using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Json.Schema;
using TefIP.Testing.Contract;
using TefIP.Transport;
using Xunit;

namespace TefIP.Tests.Contract;

public sealed class ContractTest
{
    private static readonly OpenApiSpec Spec = OpenApiSpec.Load();

    public static TheoryData<string> CallNames => new(ContractCalls.All.Select(call => call.Name));

    [Fact]
    public async Task CallsEveryOperationOfTheSpec()
    {
        var sent = new List<TransportRequest>();
        foreach (var call in ContractCalls.All)
        {
            sent.AddRange((await call.RunAsync()).Requests);
        }

        var missing = Spec.Operations.Where(operation => !sent.Any(request => Spec.Find(request.Method.Method, request.Url.AbsolutePath) == operation));
        Assert.Empty(missing.Select(operation => operation.ToString()));
        Assert.Equal(50, Spec.Operations.Count);
    }

    [Theory]
    [MemberData(nameof(CallNames))]
    public async Task SendsARequestTheSpecDescribes(string name)
    {
        var request = (await ContractCalls.All.Single(call => call.Name == name).RunAsync()).Requests.Single();
        var operation = Spec.Find(request.Method.Method, request.Url.AbsolutePath);
        Assert.True(operation is not null, request.Method.Method + " " + request.Url.AbsolutePath + " is not in the spec");
        AssertBody(operation!, request);
        Assert.Empty(QueryNames(request).Except(operation!.QueryParameters));
        Assert.Empty(request.Headers.Keys.Except(["Authorization"], StringComparer.OrdinalIgnoreCase).Except(operation.HeaderParameters, StringComparer.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("POST", "/transaction", """{"tPag":"17","amount":"10.50","installments":1,"installmentType":"single"}""")]
    [InlineData("POST", "/transaction", """{"tPag":"77","amount":10.5,"installments":1,"installmentType":"single"}""")]
    [InlineData("POST", "/card", """{"referenceId":"R-1","type":"payment","payload":{"amount":10.5,"installmentType":"single","installments":"1"}}""")]
    [InlineData("POST", "/sale/item", """{"id":"ITEM-1"}""")]
    [InlineData("POST", "/display/text", """{"content":[{"line":{"content":"Olá"}}],"backgroundcolour":"white"}""")]
    public void RejectsABodyTheSpecDoesNotDescribe(string method, string path, string json)
    {
        var schema = Spec.Find(method, path)!.RequestContent["application/json"]!;
        using var body = JsonDocument.Parse(json);
        Assert.False(schema.Evaluate(body.RootElement).IsValid);
    }

    [Fact]
    public void ReadsTheContentTypesTheTerminalAccepts()
    {
        Assert.Equal(["application/text"], Spec.Find("POST", "/print/xml")!.RequestContent.Keys);
        Assert.Equal(["text/plain"], Spec.Find("POST", "/print/acbr")!.RequestContent.Keys);
        Assert.Equal(["application/octet-stream", "application/json"], Spec.Find("POST", "/display/image")!.RequestContent.Keys);
        Assert.Equal("/sale/item/clear", Spec.Find("DELETE", "/sale/item/clear")!.Path);
        Assert.Equal("/sale/item/{itemId}", Spec.Find("DELETE", "/sale/item/ITEM-1")!.Path);
        Assert.Null(Spec.Find("POST", "/transaction/PDV-1/reversal/"));
        Assert.True(Spec.Find("POST", "/card")!.BodyRequired);
        Assert.False(Spec.Find("POST", "/sale/finalize")!.BodyRequired);
    }

    private static void AssertBody(SpecOperation operation, TransportRequest request)
    {
        if (request.Content is not { } content)
        {
            Assert.Null(request.ContentType);
            Assert.False(operation.BodyRequired, operation + " requires a body");
            return;
        }

        Assert.True(operation.RequestContent.TryGetValue(request.ContentType!, out var schema), request.ContentType + " is not a request content type of " + operation);
        if (schema is null)
        {
            return;
        }

        using var body = JsonDocument.Parse(content);
        var result = schema.Evaluate(body.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(result.IsValid, operation + " body does not match the spec: " + Describe(result) + "\n" + body.RootElement.GetRawText());
    }

    private static string Describe(EvaluationResults result) =>
        string.Join("; ", (result.Details ?? []).Where(detail => detail.Errors is { Count: > 0 }).SelectMany(detail =>
            detail.Errors!.Select(error => detail.InstanceLocation + " " + error.Key + ": " + error.Value)));

    private static IEnumerable<string> QueryNames(TransportRequest request) =>
        request.Url.Query.TrimStart('?').Split(['&'], StringSplitOptions.RemoveEmptyEntries).Select(pair => WebUtility.UrlDecode(pair.Split('=')[0]));
}
