using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /restart</c>: restarts the app on an Android terminal and answers before it closes.</summary>
public sealed class RestartEndpoint
{
    private readonly Requester _requester;

    internal RestartEndpoint(Requester requester) => _requester = requester;

    public Task<TerminalStatus> PostAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _requester.JsonAsync(new Call(HttpMethod.Post, "/restart"), Read.Object(TerminalStatus.Read), timeout, cancellationToken);
}
