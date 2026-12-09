using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/logs</c>: the terminal logs.</summary>
public sealed class LogEndpoint
{
    private const string DataPrefix = "data:";
    private readonly Requester _requester;

    internal LogEndpoint(Requester requester) => _requester = requester;

    /// <param name="search">Matches part of the message or details, ignoring case.</param>
    /// <param name="includeDetails">Leave out the details of each entry when <see langword="false"/>.</param>
    public Task<IReadOnlyList<LogEntry>> GetAllAsync(
        LogFilter? filter = null,
        string? search = null,
        bool? includeDetails = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var details = includeDetails is { } include ? (include ? "true" : "false") : null;
        var call = new Call(HttpMethod.Get, "/logs").WithQuery([.. (filter ?? new LogFilter()).Query(), ("search", search), ("includeDetails", details)]);
        return _requester.JsonAsync(call, Read.List(LogEntry.Read), timeout, cancellationToken);
    }

    /// <summary>The logs as a ZIP file holding one .log file.</summary>
    public Task<byte[]> DownloadZipAsync(LogFilter? filter = null, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        var call = new Call(HttpMethod.Get, "/logs/zip/download").WithQuery((filter ?? new LogFilter()).Query());
        return _requester.BytesAsync(call, timeout, cancellationToken);
    }

    /// <summary>
    /// Every new log entry while the connection stays open. The timeout covers only the wait for the response
    /// headers. Stop it with <paramref name="cancellationToken"/>, which ends the enumeration with
    /// <see cref="OperationCanceledException"/>.
    /// </summary>
    public async IAsyncEnumerable<LogEntry> StreamAsync(TimeSpan? timeout = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var lines = _requester.LinesAsync(new Call(HttpMethod.Get, "/logs/stream"), timeout, cancellationToken);
        await foreach (var line in lines.ConfigureAwait(false))
        {
            if (line.StartsWith(DataPrefix, StringComparison.Ordinal))
            {
                yield return Decode(line.Substring(DataPrefix.Length).TrimStart(' '));
            }
        }
    }

    private static LogEntry Decode(string data)
    {
        try
        {
            using var document = JsonDocument.Parse(data);
            return LogEntry.Read(JsonFields.Of(document.RootElement, "event"));
        }
        catch (Exception exception) when (exception is JsonException or ResponseShapeException or ArgumentOutOfRangeException)
        {
            throw new TefIPUnexpectedResponseException(exception.Message, false, exception);
        }
    }
}
