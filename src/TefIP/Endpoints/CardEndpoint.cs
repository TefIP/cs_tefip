using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/card</c>: the order queue. Orders never touch the acquirer through these calls.</summary>
public sealed class CardEndpoint
{
    private readonly Requester _requester;

    internal CardEndpoint(Requester requester) => _requester = requester;

    /// <summary>Queues an order. Sending the same request again returns the existing order.</summary>
    public Task<Card> PostAsync(CardRequest request, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return SendAsync(Call.Json(HttpMethod.Post, "/card", JsonBody.Object(request.Write)), timeout, cancellationToken);
    }

    public Task<Card> GetAsync(string referenceId, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        SendAsync(new Call(HttpMethod.Get, PathOf(referenceId)), timeout, cancellationToken);

    /// <summary>Cancels a pending order. The reference id stays taken.</summary>
    public Task<Card> DeleteAsync(string referenceId, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        SendAsync(new Call(HttpMethod.Delete, PathOf(referenceId)), timeout, cancellationToken);

    /// <summary>Marks a pending order as resolved outside the queue.</summary>
    public Task<Card> CompleteAsync(string referenceId, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        SendAsync(new Call(HttpMethod.Post, PathOf(referenceId) + "/complete"), timeout, cancellationToken);

    private static string PathOf(string referenceId) => "/card/" + PathSegment.Encoded(referenceId, "referenceId");

    private Task<Card> SendAsync(Call call, TimeSpan? timeout, CancellationToken cancellationToken) =>
        _requester.JsonAsync(call, Read.Object(Card.Read), timeout, cancellationToken);
}
