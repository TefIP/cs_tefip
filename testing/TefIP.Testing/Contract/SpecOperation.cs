using System.Collections.Generic;
using System.Linq;
using Json.Schema;

namespace TefIP.Testing.Contract;

public sealed class SpecOperation(
    string method,
    string path,
    IReadOnlyDictionary<string, JsonSchema?> requestContent,
    bool bodyRequired,
    IReadOnlyList<string> queryParameters,
    IReadOnlyList<string> headerParameters)
{
    public string Method { get; } = method;

    public string Path { get; } = path;

    public IReadOnlyDictionary<string, JsonSchema?> RequestContent { get; } = requestContent;

    public bool BodyRequired { get; } = bodyRequired;

    public IReadOnlyList<string> QueryParameters { get; } = queryParameters;

    public IReadOnlyList<string> HeaderParameters { get; } = headerParameters;

    public int LiteralSegments => Segments(Path).Count(segment => !IsParameter(segment));

    public bool Matches(string method, string path)
    {
        if (method != Method)
        {
            return false;
        }

        var template = Segments(Path);
        var actual = Segments(path);
        return template.Length == actual.Length
            && template.Zip(actual, (expected, segment) => IsParameter(expected) ? segment.Length > 0 : expected == segment).All(match => match);
    }

    public override string ToString() => Method + " " + Path;

    private static bool IsParameter(string segment) => segment.Length > 0 && segment[0] == '{';

    private static string[] Segments(string path) => path.Substring(1).Split('/');
}
