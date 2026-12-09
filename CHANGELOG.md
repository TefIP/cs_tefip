# Changelog

## 1.0.0

First release.

### Added
- `TefIPClient` with one property per endpoint group and `async` methods that take a per-call `timeout` and a `CancellationToken`
- `Transaction` (charge, query, history) and `Reversal`, with `callerName`
- `Card` order queue and `CardRequest` factories
- `Sale`, `SaleItem`, `SalePayment`, `SaleDiscount`, `SaleAddition`, `SaleFinalize`, `SaleCancel`
- `Ask`, `AskForm`, `AskCancel`, `Display*`, `Print*` (with `TextLine` builders), `Notification`
- `Status`, `Info`, `Restart`, `Log` (list, ZIP download, live stream as `IAsyncEnumerable`)
- Immutable records and enums for every fixed value; Unix seconds read as `DateTimeOffset`
- Exceptions `TefIPValidationException`, `TefIPRequestException` and `TefIPUnexpectedResponseException`, with `OutcomeUnknown`
- Positive BRL `decimal` amounts with at most 2 decimals, refused before sending, never rounded
- Charges and reversals sent once, without retry, redirect or connection reuse, ignoring the global timeout
- `HttpTransport` behind the `ITefIPTransport` interface
- Targets `netstandard2.0` and `net8.0`, with SourceLink and a symbol package
