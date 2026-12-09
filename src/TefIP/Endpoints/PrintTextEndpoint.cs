using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /print/text</c>: a receipt built from formatted lines.</summary>
public sealed class PrintTextEndpoint
{
    private readonly Requester _requester;

    internal PrintTextEndpoint(Requester requester) => _requester = requester;

    public Task<SuccessResponse> PostAsync(IReadOnlyList<TextLine> lines, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var call = Call.Json(HttpMethod.Post, "/print/text", JsonBody.Value(writer => TextLine.WriteAll(writer, lines)));
        return _requester.JsonAsync(call, Read.Object(SuccessResponse.Read), timeout, cancellationToken);
    }
}
