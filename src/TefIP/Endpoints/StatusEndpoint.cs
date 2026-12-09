using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>GET /status</c>.</summary>
public sealed class StatusEndpoint
{
    private readonly Requester _requester;

    internal StatusEndpoint(Requester requester) => _requester = requester;

    public Task<TerminalStatus> GetAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _requester.JsonAsync(new Call(HttpMethod.Get, "/status"), Read.Object(TerminalStatus.Read), timeout, cancellationToken);
}
