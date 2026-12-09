using System;
using System.Collections.Generic;
using System.Text.Json;

namespace TefIP.Internal;

internal static class Read
{
    internal static Func<JsonElement, T> Object<T>(Func<JsonFields, T> read) => element => read(JsonFields.Of(element));

    internal static Func<JsonElement, IReadOnlyList<T>> List<T>(Func<JsonFields, T> read) => element => JsonFields.ListOf(element, read);
}
