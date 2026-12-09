using TefIP.Internal;

namespace TefIP;

/// <param name="Value">The typed text, or the id of the chosen option as text.</param>
/// <param name="DisplayValue">What the operator saw. Only queued questions return it; otherwise it repeats <paramref name="Value"/>.</param>
public sealed record Answer(long Id, string Value, string DisplayValue)
{
    internal static Answer Read(JsonFields json)
    {
        var value = json.Text("value");
        return new Answer(json.Integer("id"), value, json.OptionalText("displayValue") ?? value);
    }
}
