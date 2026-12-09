using System;
using System.Collections.Generic;

namespace TefIP.Internal;

internal sealed class WireValues<TEnum>
    where TEnum : struct, Enum
{
    private readonly Dictionary<TEnum, string> _wireByValue = [];
    private readonly Dictionary<string, TEnum> _valueByWire = new(StringComparer.Ordinal);

    internal WireValues(params (TEnum Value, string Wire)[] pairs)
    {
        foreach (var (value, wire) in pairs)
        {
            _wireByValue.Add(value, wire);
            _valueByWire.Add(wire, value);
        }
    }

    internal string Wire(TEnum value, string field) =>
        _wireByValue.TryGetValue(value, out var wire)
            ? wire
            : throw new TefIPValidationException($"{field} must be a defined {typeof(TEnum).Name}");

    internal bool TryParse(string wire, out TEnum value) => _valueByWire.TryGetValue(wire, out value);
}
