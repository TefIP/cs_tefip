using System;

namespace TefIP.Internal;

internal static class BaseUrl
{
    internal static string Normalize(string? baseUrl)
    {
        var valid = Uri.TryCreate(baseUrl, UriKind.Absolute, out var url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
            && url.Host.Length > 0
            && url.UserInfo.Length == 0
            && url.Query.Length == 0
            && url.Fragment.Length == 0;
        if (!valid)
        {
            throw new TefIPValidationException("baseUrl must be an http or https URL with a host and no credentials, query or fragment");
        }

        return url!.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }
}
