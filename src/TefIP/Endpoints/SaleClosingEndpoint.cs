using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/sale/finalize</c> or <c>/sale/cancel</c>: closes the open sale and shows the result screen.</summary>
public sealed class SaleClosingEndpoint
{
    private readonly Requester _requester;
    private readonly string _path;

    internal SaleClosingEndpoint(Requester requester, string path)
    {
        _requester = requester;
        _path = path;
    }

    /// <summary>Answers right away, without waiting for the result screen.</summary>
    public Task<SuccessResponse> PostAsync(SaleClosingOptions? options = null, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var call = options is null
            ? new Call(HttpMethod.Post, _path)
            : Call.Json(HttpMethod.Post, _path, JsonBody.Object(options.Write));
        return _requester.JsonAsync(call, Read.Object(SuccessResponse.Read), timeout, cancellationToken);
    }
}
