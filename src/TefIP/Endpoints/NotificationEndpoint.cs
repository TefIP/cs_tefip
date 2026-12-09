using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /notification</c>: a local notification on the terminal. Builds without notifications answer 501.</summary>
public sealed class NotificationEndpoint
{
    private readonly Requester _requester;

    internal NotificationEndpoint(Requester requester) => _requester = requester;

    public Task<SuccessResponse> PostAsync(NotificationRequest notification, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        if (notification is null)
        {
            throw new ArgumentNullException(nameof(notification));
        }

        var call = Call.Json(HttpMethod.Post, "/notification", JsonBody.Object(notification.Write));
        return _requester.JsonAsync(call, Read.Object(SuccessResponse.Read), timeout, cancellationToken);
    }
}
