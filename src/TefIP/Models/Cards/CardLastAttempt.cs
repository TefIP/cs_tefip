using System;
using TefIP.Internal;

namespace TefIP;

/// <param name="Message">Why it failed or stopped, as a fixed TEF IP text in Portuguese.</param>
public sealed record CardLastAttempt(string AttemptId, CardAttemptOutcome Outcome, string? Message, DateTimeOffset? FinishedAt)
{
    internal static CardLastAttempt Read(JsonFields json) =>
        new(
            json.Text("attemptId"),
            json.Enum("outcome", Wire.CardAttemptOutcomes),
            json.OptionalText("message"),
            json.OptionalUnixTime("finishedAt"));
}
