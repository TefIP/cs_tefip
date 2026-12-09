using System.Collections.Generic;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>Several questions on one screen. The answers come back in the same order.</summary>
public sealed record AskFormRequest(IReadOnlyList<AskQuestion> Questions, AskParameters? Parameters = null)
{
    internal void Write(Utf8JsonWriter writer)
    {
        (Parameters ?? new AskParameters()).Write(writer);
        writer.WriteList("questions", Questions, static (itemWriter, question) => question.Write(itemWriter));
    }
}
