using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /ask/form</c>: several questions on one screen.</summary>
public sealed class AskFormEndpoint
{
    private readonly Requester _requester;

    internal AskFormEndpoint(Requester requester) => _requester = requester;

    /// <summary>Waits for the answers, one per question in the same order. Only a timeout given here applies.</summary>
    public Task<IReadOnlyList<Answer>> PostAsync(AskFormRequest form, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        if (form is null)
        {
            throw new ArgumentNullException(nameof(form));
        }

        var call = Call.Json(HttpMethod.Post, "/ask/form", JsonBody.Object(form.Write), CallKind.WaitsForPerson);
        return _requester.JsonAsync(call, Read.List(Answer.Read), timeout, cancellationToken);
    }
}
