using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /transaction/{referenceId}/reversal</c>.</summary>
public sealed class ReversalEndpoint
{
    private readonly Requester _requester;

    internal ReversalEndpoint(Requester requester) => _requester = requester;

    /// <summary>
    /// Reverses once, with the same guarantees as a charge: no retry, no redirect, no global timeout. When it throws
    /// with <c>OutcomeUnknown</c>, read the transaction back before trying again.
    /// </summary>
    public Task<TransactionResponse> PostAsync(
        string referenceId,
        string? callerName = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var path = "/transaction/" + PathSegment.Plain(referenceId, "referenceId") + "/reversal";
        var call = new Call(HttpMethod.Post, path, CallKind.MovesMoney).WithHeaders(CallerName.Header(callerName));
        return _requester.JsonAsync(call, Read.Object(TransactionResponse.Read), timeout, cancellationToken);
    }
}
