using System;
using Xunit;

namespace TefIP.Testing.EndToEnd;

[AttributeUsage(AttributeTargets.Method)]
public sealed class RealTerminalFactAttribute : FactAttribute
{
    public RealTerminalFactAttribute(bool busy = false)
    {
        Busy = busy;
        if (RealTerminal.Url is null)
        {
            Skip = RealTerminal.UrlVariable + " is not set";
            return;
        }

        if (busy != RealTerminal.IsBusyRun)
        {
            Skip = busy ? "Runs only while the terminal is held busy (" + RealTerminal.BusyVariable + "=1)" : "Skipped while the terminal is held busy";
        }
    }

    public bool Busy { get; }
}
