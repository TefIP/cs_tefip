using System;
using System.Collections.Generic;
using TefIP.Testing.Fakes;

namespace TefIP.Testing;

public static class Subject
{
    public const string BaseUrl = "http://127.0.0.1:9050";

    public static TefIPClient Client(
        FakeTransport transport,
        string baseUrl = BaseUrl,
        string? username = null,
        string? password = null,
        TimeSpan? timeout = null,
        IReadOnlyDictionary<string, string>? headers = null) =>
        new(baseUrl, username, password, timeout, headers, transport);
}
