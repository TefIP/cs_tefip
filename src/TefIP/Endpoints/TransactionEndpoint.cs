using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/transaction</c>: charges and the transaction history.</summary>
public sealed class TransactionEndpoint
{
    private readonly Requester _requester;

    internal TransactionEndpoint(Requester requester) => _requester = requester;

    /// <summary>
    /// Charges once: never retried, never redirected, on a new connection. Without <paramref name="timeout"/> it waits
    /// for the customer without limit; the client's timeout does not apply. When it throws with
    /// <c>OutcomeUnknown</c>, never charge again before reading the transaction back by its reference id.
    /// </summary>
    /// <param name="callerName">Your integration's name, stored with the transaction: 1 to 64 of A-Z a-z 0-9 space . _ -.</param>
    public Task<TransactionResponse> PostAsync(
        TransactionRequest request,
        string? callerName = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var call = Call.Json(HttpMethod.Post, "/transaction", JsonBody.Object(request.Write), CallKind.MovesMoney)
            .WithHeaders(CallerName.Header(callerName));
        return _requester.JsonAsync(call, Read.Object(TransactionResponse.Read), timeout, cancellationToken);
    }

    public Task<TransactionRecord> GetAsync(string referenceId, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var call = new Call(HttpMethod.Get, "/transaction/" + PathSegment.Plain(referenceId, "referenceId"));
        return _requester.JsonAsync(call, Read.Object(TransactionRecord.Read), timeout, cancellationToken);
    }

    public Task<IReadOnlyList<TransactionRecord>> GetAllAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _requester.JsonAsync(new Call(HttpMethod.Get, "/transaction"), Read.List(TransactionRecord.Read), timeout, cancellationToken);
}
