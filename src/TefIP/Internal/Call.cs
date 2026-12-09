using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;

namespace TefIP.Internal;

internal enum CallKind
{
    Query,
    MovesMoney,
    WaitsForPerson,
}

internal sealed class Call
{
    private static readonly IReadOnlyDictionary<string, string> NoHeaders = new Dictionary<string, string>();

    internal Call(HttpMethod method, string path, CallKind kind = CallKind.Query)
    {
        Method = method;
        Path = path;
        Kind = kind;
    }

    internal HttpMethod Method { get; }

    internal string Path { get; }

    internal CallKind Kind { get; }

    internal string Query { get; private init; } = "";

    internal byte[]? Content { get; private init; }

    internal string? ContentType { get; private init; }

    internal IReadOnlyDictionary<string, string> Headers { get; private init; } = NoHeaders;

    internal bool MovesMoney => Kind == CallKind.MovesMoney;

    internal static Call Json(HttpMethod method, string path, byte[] body, CallKind kind = CallKind.Query) =>
        new(method, path, kind) { Content = body, ContentType = JsonBody.ContentType };

    internal static Call Raw(HttpMethod method, string path, byte[] body, string contentType) =>
        new(method, path) { Content = body, ContentType = contentType };

    internal Call WithHeaders(IReadOnlyDictionary<string, string> headers) =>
        new(Method, Path, Kind) { Query = Query, Content = Content, ContentType = ContentType, Headers = headers };

    internal Call WithQuery(params (string Name, string? Value)[] parameters)
    {
        var pairs = parameters
            .Where(parameter => parameter.Value is not null)
            .Select(parameter => parameter.Name + "=" + Uri.EscapeDataString(parameter.Value!))
            .ToList();
        var query = pairs.Count == 0 ? "" : "?" + string.Join("&", pairs);
        return new(Method, Path, Kind) { Query = query, Content = Content, ContentType = ContentType, Headers = Headers };
    }
}
