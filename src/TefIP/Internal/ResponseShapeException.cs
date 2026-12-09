using System;
using System.Diagnostics.CodeAnalysis;

namespace TefIP.Internal;

[SuppressMessage("Design", "CA1064", Justification = "Never leaves the SDK: it becomes a TefIPUnexpectedResponseException.")]
internal sealed class ResponseShapeException(string message) : Exception(message);
