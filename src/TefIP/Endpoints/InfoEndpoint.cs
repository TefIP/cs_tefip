using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>GET /info</c>.</summary>
public sealed class InfoEndpoint
{
    private readonly Requester _requester;

    internal InfoEndpoint(Requester requester) => _requester = requester;

    public Task<TerminalInfo> GetAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _requester.JsonAsync(new Call(HttpMethod.Get, "/info"), Read.Object(TerminalInfo.Read), timeout, cancellationToken);
}
