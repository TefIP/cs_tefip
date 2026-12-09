using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>POST /print/xml</c> (an NF-e or NFC-e XML, printed as a DANFE) or <c>POST /print/acbr</c> (an ACBr layout).</summary>
public sealed class PrintDocumentEndpoint
{
    private readonly Requester _requester;
    private readonly string _path;
    private readonly string _contentType;

    internal PrintDocumentEndpoint(Requester requester, string path, string contentType)
    {
        _requester = requester;
        _path = path;
        _contentType = contentType;
    }

    public Task<SuccessResponse> PostAsync(string document, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var call = Call.Raw(HttpMethod.Post, _path, Content.Utf8(document, "document"), _contentType);
        return _requester.JsonAsync(call, Read.Object(SuccessResponse.Read), timeout, cancellationToken);
    }
}
