using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /ask</c>: one question for the operator.</summary>
public sealed class AskEndpoint
{
    private readonly Requester _requester;

    internal AskEndpoint(Requester requester) => _requester = requester;

    /// <summary>
    /// Waits for the operator's answer. Without <paramref name="timeout"/> it waits without limit; the client's timeout
    /// does not apply. A cancel on the terminal or through <c>AskCancel</c> answers 499.
    /// </summary>
    public Task<Answer> PostAsync(AskRequest request, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var call = Call.Json(HttpMethod.Post, "/ask", JsonBody.Object(request.Write), CallKind.WaitsForPerson);
        return _requester.JsonAsync(call, Read.Object(Answer.Read), timeout, cancellationToken);
    }
}
