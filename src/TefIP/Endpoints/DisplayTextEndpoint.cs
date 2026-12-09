using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /display/text</c>: formatted lines full screen.</summary>
public sealed class DisplayTextEndpoint
{
    private readonly Requester _requester;

    internal DisplayTextEndpoint(Requester requester) => _requester = requester;

    public Task<SuccessResponse> PostAsync(DisplayTextRequest request, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var call = Call.Json(HttpMethod.Post, "/display/text", JsonBody.Object(request.Write));
        return _requester.JsonAsync(call, Read.Object(SuccessResponse.Read), timeout, cancellationToken);
    }
}
