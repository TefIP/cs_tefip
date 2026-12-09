using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary>A command without a body: <c>/ask/cancel</c>, <c>/display/clear</c> or <c>/display/pop</c>.</summary>
public sealed class CommandEndpoint
{
    private readonly Requester _requester;
    private readonly string _path;

    internal CommandEndpoint(Requester requester, string path)
    {
        _requester = requester;
        _path = path;
    }

    public Task<SuccessResponse> PostAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _requester.JsonAsync(new Call(HttpMethod.Post, _path), Read.Object(SuccessResponse.Read), timeout, cancellationToken);
}
