using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /print/image</c>.</summary>
public sealed class PrintImageEndpoint
{
    private readonly Requester _requester;

    internal PrintImageEndpoint(Requester requester) => _requester = requester;

    /// <summary>Prints the image bytes (PNG or JPG).</summary>
    public Task<SuccessResponse> PostAsync(byte[] image, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var call = Call.Raw(HttpMethod.Post, "/print/image", Content.NonEmpty(image, "image"), Content.OctetStream);
        return _requester.JsonAsync(call, Read.Object(SuccessResponse.Read), timeout, cancellationToken);
    }
}
