using System;

namespace TefIP.Testing.EndToEnd;

public static class RealTerminal
{
    public const string UrlVariable = "TEFIP_E2E_URL";
    public const string UsernameVariable = "TEFIP_E2E_USERNAME";
    public const string PasswordVariable = "TEFIP_E2E_PASSWORD";
    public const string BusyVariable = "TEFIP_E2E_BUSY";
    public const int ForbiddenPort = 9050;

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static string? Url => Environment.GetEnvironmentVariable(UrlVariable) is { Length: > 0 } url ? url : null;

    public static bool IsBusyRun => Environment.GetEnvironmentVariable(BusyVariable) == "1";

    public static TefIPClient Client() => new(Checked(Url!), Environment.GetEnvironmentVariable(UsernameVariable), Environment.GetEnvironmentVariable(PasswordVariable), Timeout);

    public static TefIPClient AnonymousClient() => new(Checked(Url!), timeout: Timeout);

    public static string Checked(string url)
    {
        var port = new Uri(url).Port;
        if (port == ForbiddenPort)
        {
            throw new InvalidOperationException($"The end-to-end tests never run against port {ForbiddenPort}: that is the TEF IP of this machine");
        }

        return url;
    }
}
