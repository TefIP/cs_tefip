using System.Threading;
using System.Threading.Tasks;

namespace TefIP.Transport;

/// <summary>
/// Sends one HTTP request to the terminal. An implementation sends the request exactly once: it never retries,
/// never follows a redirect and never reuses a connection. A failed exchange is reported as a
/// <see cref="TefIPTransportException"/>, also while the body is read; a cancelled one as an
/// <see cref="System.OperationCanceledException"/>.
/// </summary>
public interface ITefIPTransport
{
    /// <summary>
    /// Sends the request and returns once the response headers arrive. The token cancels the sending and the wait
    /// for the headers; each read of <see cref="TransportResponse.Body"/> honors the token given to that read.
    /// </summary>
    Task<TransportResponse> SendAsync(TransportRequest request, CancellationToken cancellationToken);
}
