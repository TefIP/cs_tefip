# cs_tefip

C# SDK (`TefIP.Sdk` on NuGet) for communicating with TEF IP payment terminals over HTTP.

## Code style
- Methods: 4-20 lines. Split if longer.
- Files: under 500 lines. Split by responsibility.
- One thing per method, one responsibility per type (SRP).
- Names: specific and unique. Avoid `Data`, `Handler`, `Manager`.
- Types: explicit. Nullable reference types on, no `dynamic`, no `object` where a type exists. JSON is read through
  `Internal.JsonFields` and written with `Utf8JsonWriter`, never through reflection-based serialization of models.
- Fixed values are enums mapped to the wire in `Internal.Wire`. Models are immutable records (or sealed classes with
  factories when a field set depends on the kind, as `CardRequest` and `TextLine`).
- No code duplication. Extract shared logic into an internal type or method.
- Early returns over nested ifs. Max 2 levels of indentation.
- Exception messages name the field and the expected shape, never the received value.
- `TreatWarningsAsErrors`, `AnalysisLevel latest-all`, `dotnet format` clean. Suppress an analyzer only in
  `.editorconfig` (with the reason obvious from the rule) or with `[SuppressMessage]` and a `Justification`.
- One code path for `netstandard2.0` and `net8.0`; `#if NET` only where an API is missing on `netstandard2.0`.

## Comments
- No narrative comments in code. Name things instead. XML docs only where the type does not say enough (units,
  defaults, money behavior).

## Tests
- TDD: Red, Green, Refactor. No production code without a failing test first; a bug fix starts with a regression test.
- Every public member gets a test. Test names are English sentences in PascalCase (`SendsTheChargeOnce`).
- Fakes and fixtures never live inside a test file: fixtures in `testing/TefIP.Testing/Fixtures/`, fakes in
  `testing/TefIP.Testing/Fakes/`.
- External I/O is faked through `TefIP.Testing.Fakes.FakeTransport`; `HttpTransport` is tested against
  `TefIP.Testing.Server.LocalServer` on a free `127.0.0.1` port.
- Tests run on `net8.0` everywhere and also on `net48` on Windows.
- Tests must be F.I.R.S.T: fast, independent, repeatable, self-validating, timely.

## Dependencies
- Production: none on `net8.0`; only `System.Text.Json` on `netstandard2.0`. Never add a runtime package.
- Inject dependencies through the constructor. HTTP goes through `TefIP.Transport.ITefIPTransport`.

## Structure
```
src/TefIP/
├── TefIPClient.cs   # client: one property per endpoint group
├── Endpoints/       # one class per endpoint family (TefIP.Endpoints)
├── Enums/           # enums of the API
├── Exceptions/      # TefIPException, TefIPValidationException, TefIPRequestException, TefIPUnexpectedResponseException
├── Internal/        # Requester, Call, StatusError, JsonFields, Wire, PathSegment, ChargeAmount... (not public API)
├── Models/          # request and response records, by area
└── Transport/       # ITefIPTransport, HttpTransport, TransportRequest, TransportResponse
testing/TefIP.Testing/  # fakes, fixtures, local server, contract and end-to-end helpers (dev only)
tests/TefIP.Tests/      # unit, contract (Contract/) and end-to-end (EndToEnd/) tests
example/Checkout/       # console checkout: sale, Pix charge, unknown outcome, finalize
scripts/sync-spec.ps1   # copies the spec from ../tefip
```

## Logging
- The SDK does not log. Never put the password, the `Authorization` header or charge data in an exception message,
  `ToString()`, `DebuggerDisplay` or anything a caller may log. The message of a foreign exception is not copied.

## Project Overview

- **Package**: `TefIP.Sdk`, namespace `TefIP`, `netstandard2.0` + `net8.0`, MIT, DJSYSTEM.
- **Server**: the TEF IP app, sibling repo `../tefip`. Its contract is `specs/openapi.bundle.yaml`, copied to
  `tests/TefIP.Tests/Contract/openapi.bundle.yaml` by `scripts/sync-spec.ps1`. When the spec and the server code
  disagree, the server code (`lib/src/api/`) wins.
- **Version**: `<Version>` in `src/TefIP/TefIP.csproj`.

## Commands

```bash
dotnet build TefIP.sln
dotnet format TefIP.sln --verify-no-changes
dotnet test TefIP.sln                          # net8.0, plus net48 on Windows
dotnet test TefIP.sln -f net8.0 --filter "FullyQualifiedName~Contract"
dotnet pack src/TefIP/TefIP.csproj -c Release -o artifacts -p:ContinuousIntegrationBuild=true
pwsh scripts/sync-spec.ps1
```

## Architecture

`TefIPClient` builds one `Internal.Requester` (base URL, headers, global timeout, transport) and hands it to every
endpoint. An endpoint builds an `Internal.Call` (method, path, query, headers, body, content type and a `CallKind`:
`Query`, `MovesMoney` or `WaitsForPerson`) and asks the requester for `JsonAsync`, `BytesAsync` or `LinesAsync`.

- Status 2xx is success. Anything else becomes `TefIPRequestException` through `Internal.StatusError`.
- Response JSON is read through `Internal.JsonFields`; a missing field, a wrong type or an unknown enum value becomes
  `TefIPUnexpectedResponseException`.
- A transport failure becomes `TefIPRequestException` with `StatusCode = -1`. A token cancelled before sending throws
  `OperationCanceledException`; cancelled after sending, `TefIPRequestException`.

## Money rules (do not weaken)

- Charge (`POST /transaction`) and reversal (`POST /transaction/{referenceId}/reversal`) are `MovesMoney`: sent once,
  no retry, no redirect, no connection reuse (`HttpTransport` opens a new `HttpClient` per request with
  `Connection: close` and `AllowAutoRedirect = false`).
- `OutcomeUnknown = true` only for those two calls, on transport failure, timeout, cancellation after sending,
  unreadable 2xx or 2xx without the transaction, HTTP 408 and 5xx. The only known 503 is the terminal's busy body
  `{"code":503,"message":...}` with an integer `code`; a proxy or relay 503 is unknown.
- Charge, reversal, ask and askForm ignore the global timeout; only a timeout passed in the call applies.
- Amounts: positive BRL `decimal`, at most 2 decimals, below 100000000000, refused before sending, never rounded
  (`Internal.ChargeAmount`), written as the exact JSON number.
- `/transaction` `referenceId` is a plain path segment (no space, accent, `/ ? # %`); `/card` `referenceId` is
  percent-encoded (not empty, `.` or `..`). `callerName` (`X-Caller-Name`) is 1-64 of `A-Za-z0-9 ._-`. A sale entry
  id cannot be `clear`.

## Endpoints

| Property | Methods | Route |
|----------|---------|-------|
| `Transaction` | `PostAsync`, `GetAsync`, `GetAllAsync` | `/transaction` |
| `Reversal` | `PostAsync` | `/transaction/{referenceId}/reversal` |
| `Card` | `PostAsync`, `GetAsync`, `DeleteAsync`, `CompleteAsync` | `/card` |
| `Sale` | `GetAsync`, `PostAsync`, `PatchAsync`, `ClearAsync` | `/sale` |
| `SaleItem` | `PostAsync`, `PatchAsync`, `DeleteAsync`, `CancelAsync`, `ClearAsync` | `/sale/item` |
| `SalePayment`, `SaleDiscount`, `SaleAddition` | `PostAsync`, `PatchAsync`, `DeleteAsync`, `ClearAsync` | `/sale/payment`, `/sale/discount`, `/sale/addition` |
| `SaleFinalize`, `SaleCancel` | `PostAsync` | `/sale/finalize`, `/sale/cancel` |
| `Ask`, `AskForm`, `AskCancel` | `PostAsync` | `/ask`, `/ask/form`, `/ask/cancel` |
| `DisplayImage` | `PostAsync` (bytes), `PostSourceAsync` (URL or base64) | `/display/image` |
| `DisplayText`, `DisplayCarousel`, `DisplayClear`, `DisplayPop` | `PostAsync` | `/display/*` |
| `PrintImage`, `PrintText`, `PrintXml`, `PrintAcbr` | `PostAsync` | `/print/*` |
| `Log` | `GetAllAsync`, `DownloadZipAsync`, `StreamAsync` | `/logs`, `/logs/zip/download`, `/logs/stream` |
| `Status`, `Info` | `GetAsync` | `/status`, `/info` |
| `Restart`, `Notification` | `PostAsync` | `/restart`, `/notification` |

Content types: JSON by default; `/print/xml` `application/text`; `/print/acbr` `text/plain`; images
`application/octet-stream`. Dates arrive as Unix seconds and become `DateTimeOffset` (UTC). `/logs/stream` is SSE
with padding and heartbeat comments, read line by line.

## Adding an endpoint

1. Run `scripts/sync-spec.ps1`; read the operation in the spec and in the server resource.
2. Fixture in `testing/TefIP.Testing/Fixtures/`, failing test in `tests/TefIP.Tests/Endpoints/`.
3. Model in `src/TefIP/Models/<Area>/` (`Read(JsonFields)` and/or `Write(Utf8JsonWriter)` without nulls), wire
   values in `Internal/Wire.cs`, endpoint in `src/TefIP/Endpoints/`, property in `TefIPClient`.
4. Add the call to `testing/TefIP.Testing/Contract/ContractCalls.cs`; `ContractTest` fails while an operation of the
   spec has no call, or when a request does not match its path, method, content type, query or body schema.
5. Build, `dotnet format --verify-no-changes`, `dotnet test`.

## End-to-end test

`tests/TefIP.Tests/EndToEnd/RealServerTest.cs` runs only when `TEFIP_E2E_URL` is set (with `TEFIP_E2E_USERNAME` and
`TEFIP_E2E_PASSWORD`) and refuses port 9050. `TEFIP_E2E_BUSY=1` runs only the busy test, for a server held busy by
the harness. Point it at a TEF IP server started for the test (loopback, in-memory database, simulated acquirer),
never at a terminal in use, never with real charges. The main run charges once and reverses once.

## Git

- Commit only when asked. One title line, `:emoji: type: summary` in English (`:sparkles: add: log stream`), no
  body, no co-author.
- Never rewrite history or force-push without being asked.
- SemVer. Release: update `CHANGELOG.md` and `<Version>`, run the checks, then tag `vX.Y.Z` and push the tag; publish
  to NuGet only when asked.
