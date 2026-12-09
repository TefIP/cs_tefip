using TefIP.Internal;

namespace TefIP;

public sealed record SuccessResponse(string Message)
{
    internal static SuccessResponse Read(JsonFields json) => new(json.Text("message"));
}
