namespace TefIP.Testing.Fixtures;

public static class LogFixtures
{
    public const string Entries = """
        [{"id":42,"level":"error","source":"http","message":"POST /transaction 500","details":"Exception: timeout","createdAt":1704067200},
        {"id":43,"level":"info","source":"relay","message":"ok","createdAt":1704067205}]
        """;

    public const string FirstEvent = """data: {"id":1,"level":"info","source":"http","message":"POST /transaction 200","details":null,"createdAt":1704067200}""";

    public const string SecondEvent = """data:{"id":2,"level":"warning","source":"app","message":"Ação","createdAt":1704067205}""";

    public const string BrokenEvent = "data: {\"id\":";

    public const string Heartbeat = ": heartbeat";

    public static string Padding() => ":" + new string(' ', 1500);

    public static LogFilter Filter() => new()
    {
        Level = LogLevel.Error,
        Source = LogSource.Http,
        DateFrom = new System.DateTimeOffset(2026, 1, 1, 0, 0, 0, System.TimeSpan.Zero),
        DateTo = new System.DateTimeOffset(2026, 1, 2, 0, 0, 0, System.TimeSpan.Zero),
        Limit = 50,
    };
}
