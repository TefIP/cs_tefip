using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /display/image</c>: an image full screen.</summary>
public sealed class DisplayImageEndpoint
{
    private const string Path = "/display/image";
    private readonly Requester _requester;

    internal DisplayImageEndpoint(Requester requester) => _requester = requester;

    /// <summary>Sends the image bytes (PNG or JPG).</summary>
    public Task<SuccessResponse> PostAsync(byte[] image, bool showCloseButton = true, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var call = Call.Raw(HttpMethod.Post, Path, Content.NonEmpty(image, "image"), Content.OctetStream)
            .WithQuery(("showCloseButton", showCloseButton ? null : "false"));
        return SendAsync(call, timeout, cancellationToken);
    }

    /// <summary>Sends a URL for the terminal to download, or a base64 image.</summary>
    public Task<SuccessResponse> PostSourceAsync(DisplayImageRequest request, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        return SendAsync(Call.Json(HttpMethod.Post, Path, JsonBody.Object(request.Write)), timeout, cancellationToken);
    }

    private Task<SuccessResponse> SendAsync(Call call, TimeSpan? timeout, CancellationToken cancellationToken) =>
        _requester.JsonAsync(call, Read.Object(SuccessResponse.Read), timeout, cancellationToken);
}
