using System.Text.Json;

namespace TefIP;

public sealed record AskRequest(AskQuestion Question, AskParameters? Parameters = null)
{
    internal void Write(Utf8JsonWriter writer)
    {
        (Parameters ?? new AskParameters()).Write(writer);
        writer.WritePropertyName("question");
        Question.Write(writer);
    }
}
