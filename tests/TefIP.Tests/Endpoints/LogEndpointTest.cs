using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Testing;
using TefIP.Testing.Fakes;
using TefIP.Testing.Fixtures;
using TefIP.Transport;
using Xunit;

namespace TefIP.Tests.Endpoints;

public sealed class LogEndpointTest
{
    [Fact]
    public async Task ReadsTheLogsWithoutAQueryWhenNothingFilters()
    {
        var transport = new FakeTransport().ReplyJson(LogFixtures.Entries);
        var entries = await Subject.Client(transport).Log.GetAllAsync();
        Assert.Equal("/logs", transport.LastTarget);
        Assert.Equal(new LogEntry(42, LogLevel.Error, LogSource.Http, "POST /transaction 500", "Exception: timeout", DateTimeOffset.FromUnixTimeSeconds(1704067200)), entries[0]);
        Assert.Null(entries[1].Details);
        Assert.Equal(LogSource.Relay, entries[1].Source);
    }

    [Fact]
    public async Task SendsEveryFilterInUtc()
    {
        var transport = new FakeTransport().ReplyJson("[]");
        var filter = new LogFilter
        {
            Level = LogLevel.Warning,
            Source = LogSource.App,
            DateFrom = new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.FromHours(-3)),
            DateTo = new DateTimeOffset(2026, 1, 1, 23, 59, 59, 999, TimeSpan.Zero),
            Limit = 100,
        };
        await Subject.Client(transport).Log.GetAllAsync(filter, "falha & ação", includeDetails: false);
        Assert.Equal(
            "/logs?level=warning&source=app&dateFrom=2026-01-01T12%3A00%3A00.000Z&dateTo=2026-01-01T23%3A59%3A59.999Z&limit=100&search=falha%20%26%20a%C3%A7%C3%A3o&includeDetails=false",
            transport.LastTarget);
    }

    [Fact]
    public void RefusesALimitBelowOne()
    {
        Assert.Throws<TefIPValidationException>(() => new LogFilter { Limit = 0 });
    }

    [Fact]
    public async Task DownloadsTheZipBytesWithTheFilter()
    {
        byte[] zip = [0x50, 0x4B, 0x03, 0x04];
        var transport = new FakeTransport().ReplyBytes([zip, [0x00]]);
        var bytes = await Subject.Client(transport).Log.DownloadZipAsync(new LogFilter { Source = LogSource.Http });
        Assert.Equal("/logs/zip/download?source=http", transport.LastTarget);
        Assert.Equal([0x50, 0x4B, 0x03, 0x04, 0x00], bytes);
    }

    [Fact]
    public async Task StreamsEntriesSplitAcrossChunksAndSkipsComments()
    {
        var event1 = LogFixtures.FirstEvent + "\n\n";
        var transport = new FakeTransport().ReplyChunks(
        [
            LogFixtures.Padding() + "\n",
            event1.Substring(0, 20),
            event1.Substring(20),
            LogFixtures.Heartbeat + "\r\n\r\n",
            LogFixtures.Padding() + "\n" + LogFixtures.SecondEvent + "\n\n",
        ]);
        var entries = await Collect(Subject.Client(transport).Log.StreamAsync());
        Assert.Equal("/logs/stream", transport.LastTarget);
        Assert.Equal([1L, 2L], entries.ConvertAll(entry => entry.Id));
        Assert.Equal("Ação", entries[1].Message);
        Assert.Equal(LogLevel.Warning, entries[1].Level);
    }

    [Fact]
    public async Task KeepsStreamingPastTheConfiguredTimeout()
    {
        var transport = new FakeTransport().HangAfter([LogFixtures.FirstEvent + "\n"]);
        var client = Subject.Client(transport, timeout: TimeSpan.FromMilliseconds(50));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(400));
        var entries = new List<LogEntry>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var entry in client.Log.StreamAsync(cancellationToken: cancellation.Token))
            {
                entries.Add(entry);
            }
        });
        Assert.Single(entries);
    }

    [Fact]
    public async Task AppliesTheTimeoutWhileWaitingForTheStreamHeaders()
    {
        var transport = new FakeTransport().Hang();
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Collect(Subject.Client(transport).Log.StreamAsync(TimeSpan.FromMilliseconds(100))));
        Assert.Equal("The request timed out after 0.1 seconds", exception.Message);
    }

    [Fact]
    public async Task EndsWithOperationCanceledExceptionWhenCancelledBeforeTheHeaders()
    {
        var transport = new FakeTransport().Hang();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Collect(Subject.Client(transport).Log.StreamAsync(cancellationToken: cancellation.Token)));
    }

    [Fact]
    public async Task ThrowsTefIPRequestExceptionWhenTheStreamDrops()
    {
        var transport = new FakeTransport().DropAfter([LogFixtures.FirstEvent + "\n"], new TefIPTransportException("Connection reset"));
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Collect(Subject.Client(transport).Log.StreamAsync()));
        Assert.Equal(TefIPRequestException.Unreachable, exception.StatusCode);
    }

    [Fact]
    public async Task ThrowsTefIPUnexpectedResponseExceptionForAnEventItCannotRead()
    {
        var transport = new FakeTransport().ReplyChunks([LogFixtures.BrokenEvent + "\n"]);
        await Assert.ThrowsAsync<TefIPUnexpectedResponseException>(() => Collect(Subject.Client(transport).Log.StreamAsync()));
    }

    [Fact]
    public async Task ThrowsTefIPRequestExceptionWhenTheStreamIsRefused()
    {
        var transport = new FakeTransport().ReplyText("Unauthorized", 401);
        var exception = await Assert.ThrowsAsync<TefIPRequestException>(() => Collect(Subject.Client(transport).Log.StreamAsync()));
        Assert.Equal(401, exception.StatusCode);
    }

    private static async Task<List<LogEntry>> Collect(IAsyncEnumerable<LogEntry> stream)
    {
        var entries = new List<LogEntry>();
        await foreach (var entry in stream)
        {
            entries.Add(entry);
        }

        return entries;
    }
}
