<a name="readme-top"></a>

<h1 align="center">CS_TEFIP</h1>

<br />

<p align="center">
  C# SDK for communicating with TEF IP terminals, enabling transactions, printing, and display management.
  <br />
  <a href="https://github.com/TefIP/cs_tefip#how-to-use"><strong>Explore the docs</strong></a>
  <br />
  <br />
  <a href="https://github.com/TefIP/cs_tefip/issues">Report Bug</a>
  ·
  <a href="https://github.com/TefIP/cs_tefip/pulls">Request Feature</a>
</p>

<br>

<div align='center'>

[![NuGet](https://img.shields.io/nuget/v/TefIP.Sdk.svg?style=plastic)](https://www.nuget.org/packages/TefIP.Sdk)
[![Version](https://img.shields.io/github/v/release/TefIP/cs_tefip?style=plastic)](https://github.com/TefIP/cs_tefip/releases)
[![CI](https://img.shields.io/github/actions/workflow/status/TefIP/cs_tefip/ci.yml?branch=main&label=CI&style=plastic)](https://github.com/TefIP/cs_tefip/actions)
[![.NET](https://img.shields.io/badge/.NET-netstandard2.0%20%7C%20net8.0-512bd4?style=plastic)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

</div>

<br>

---

<details>
  <summary>Table of Contents</summary>
  <ol>
    <li><a href="#about-the-project">About The Project</a></li>
    <li><a href="#platform-support">Platform Support</a></li>
    <li><a href="#getting-started">Getting Started</a></li>
    <li><a href="#how-to-use">How to Use</a></li>
    <li><a href="#features">Features</a></li>
    <li><a href="#contributing">Contributing</a></li>
    <li><a href="#contact">Contact</a></li>
  </ol>
</details>

---

## About The Project

`TefIP.Sdk` is a C# SDK for interacting with [TEF IP](https://www.tefip.com.br) payment terminals. It provides a structured way to:

* Perform transactions (PIX, credit, debit, money, and food, meal and fuel vouchers) and reversals
* Query transaction status and terminal info
* Queue orders for the operator to run on the terminal
* Manage the sale screen: items, payments, discounts, additions, finalization, and cancellation
* Display text, images, and carousels on the terminal
* Print text, images, XML, or ACBr content
* Ask user input through terminal questions
* Read, download and stream logs, and send local notifications to the terminal

Every call is `async` and takes a `CancellationToken`. Requests and responses are immutable records with enums for every fixed value, and the SDK never retries a request on its own. Its only dependency is `System.Text.Json`, and only on `netstandard2.0`.

<i>This project is distributed under the MIT License. See `LICENSE` for more information.</i>

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

## Platform Support

| .NET 8+ | .NET Framework 4.8 | Other `netstandard2.0` runtimes |
|:-------:|:------------------:|:-------------------------------:|
| ✅ tested (`net8.0`) | ✅ tested (`netstandard2.0`) | not tested |

The package ships `net8.0` and `netstandard2.0` builds, and the test suite runs on .NET 8 and on .NET Framework 4.8. Other runtimes that load `netstandard2.0` (.NET Framework 4.6.2 to 4.7.2, .NET Core 2.0+, .NET 5 to 7) should work but are not tested. The HTTP layer sits behind the `TefIP.Transport.ITefIPTransport` interface, so it can be replaced (for example in tests) without touching the rest of the SDK.

### Where your application runs

The terminal serves its API on the local network. An application on the same network (a PDV on the shop's computer) calls it directly, for example `http://127.0.0.1:9050` when the terminal runs on the same machine.

An application hosted in the cloud cannot reach a terminal inside the shop's network. Use the TEF IP command relay instead: enable **Comunicação remota** on the terminal and pass the relay address shown there as the base URL. The path is kept:

```csharp
var tefip = new TefIPClient("https://relay.example.com/t/<terminal-code>", "pdv", "senha-do-pdv");
```

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

## Getting Started

```bash
dotnet add package TefIP.Sdk
```

```csharp
using System;
using TefIP;

var tefip = new TefIPClient(
    baseUrl: "http://127.0.0.1:9050",
    username: "pdv",
    password: "senha-do-pdv",
    timeout: TimeSpan.FromSeconds(10));

var status = await tefip.Status.GetAsync();
```

| Option | Default | Notes |
|--------|---------|-------|
| `baseUrl` | `http://127.0.0.1:9050` | `http` or `https`; a path is kept; credentials, query and fragment are refused |
| `username`, `password` | none | Basic Auth, sent only when both are set |
| `timeout` | none | Applies to every call except charge, reversal and questions |
| `headers` | none | Extra headers for every request |
| `transport` | `HttpTransport` | Any `TefIP.Transport.ITefIPTransport` |

`new HttpTransport(handler => ...)` configures the `HttpClientHandler` of each request, for example to trust a private certificate authority on an HTTPS terminal. Redirects stay off whatever the callback sets.

One `TefIPClient` can be shared by the whole application: it holds no connection, and each call opens and closes its own.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

## How to Use

Every endpoint is a property of `TefIPClient` with methods named after the HTTP verb: `tefip.Transaction.PostAsync(...)`. Every method takes an optional `timeout` and a `CancellationToken` as its last arguments. A full flow is in [`example/Checkout/Program.cs`](example/Checkout/Program.cs).

### Money safety (read before charging)

* A charge (`Transaction.PostAsync`) and a reversal (`Reversal.PostAsync`) are sent **exactly once**: no retry, no redirect is followed and a new connection is opened every time.
* They ignore the global `timeout` and wait as long as the terminal takes. Pass `timeout:` in the call only if you really want to give up earlier, and know that giving up does not cancel the charge on the terminal. Cancelling the token after the request was sent has the same effect.
* When the result is not known, the exception has `OutcomeUnknown == true`: network failure, timeout, cancellation after sending, unreadable success response, HTTP 408 and 5xx (a 503 from a proxy or relay included). The only 503 treated as known is the terminal's own busy answer, `{"code":503,"message":...}`. **When the outcome is unknown, never charge again**: read `Transaction.GetAsync(referenceId)` and decide from the stored row.
* Always send your own `referenceId`, so a charge can be looked up and the terminal refuses a second charge with the same one.
* Amounts are BRL as `decimal`, positive, with at most 2 decimals. Anything else is refused before sending; the SDK never rounds a value and writes the exact number to the JSON body.
* The password and the `Authorization` header never appear in exception messages, `ToString()` or the debugger view. A `TransactionRequest` shows only its type. The terminal's own error text is kept in the exception (`Message`, `ResponseBody`): review it before writing it to a log.

### Error Handling

All exceptions derive from `TefIPException`, which carries `OutcomeUnknown`.

| Exception | When | Properties |
|-----------|------|------------|
| `TefIPValidationException` | The request was refused before sending (field and expected shape in the message) | none |
| `TefIPRequestException` | The terminal answered with an error, or could not be reached | `StatusCode` (`-1` when unreachable), `ResponseBody`, `OutcomeUnknown` |
| `TefIPUnexpectedResponseException` | The answer could not be read (not JSON, missing field, wrong type, unknown enum value) | `OutcomeUnknown` |

```csharp
try
{
    await tefip.Transaction.PostAsync(request);
}
catch (TefIPException exception) when (exception.OutcomeUnknown)
{
    // do not charge again: check tefip.Transaction.GetAsync(referenceId)
}
catch (TefIPRequestException exception)
{
    Console.WriteLine($"{exception.StatusCode}: {exception.Message}");
}
```

A `401` comes as plain text and the payment `403` has no `code`, so the HTTP status is always in `StatusCode`. A token cancelled before the call throws `OperationCanceledException` without sending anything.

### Transactions

```csharp
var response = await tefip.Transaction.PostAsync(
    new TransactionRequest(TransactionType.Credit, 150.90m, "PEDIDO-1001", installments: 3, installmentType: InstallmentType.Seller),
    callerName: "Caixa 1",
    timeout: TimeSpan.FromMinutes(3));

var transaction = await tefip.Transaction.GetAsync("PEDIDO-1001");
var history = await tefip.Transaction.GetAllAsync();
await tefip.Reversal.PostAsync("PEDIDO-1001", callerName: "Gerente");
```

* `referenceId` must be non-empty, without spaces, accents, `/ ? # %`.
* `callerName` (sent as `X-Caller-Name`) is 1 to 64 characters of letters, digits, space, `.`, `_` and `-`.
* Dates (`CreatedAt`, `UpdatedAt`, `CancelledAt`) are `DateTimeOffset` in UTC.
* `details` takes any JSON-serializable values and comes back as a `JsonElement`.

### Order Queue (Card)

Orders wait on the terminal until the operator runs them. Their `referenceId` may hold any text up to 64 characters; the SDK percent-encodes it in the path.

```csharp
var card = await tefip.Card.PostAsync(CardRequest.Payment("Mesa 12/A", 89.90m, description: "Mesa 12"));
card = await tefip.Card.GetAsync("Mesa 12/A");
await tefip.Card.DeleteAsync("Mesa 12/A");
await tefip.Card.CompleteAsync("Mesa 12/A");
```

Factories: `Payment`, `ReversalOfCard`, `ReversalOfTransaction`, `PrintText`, `PrintImage`, `PrintXml`, `PrintAcbr`, `Ask`, `AskForm`, `Notification`, `DisplayText`, `DisplayImage`. A payment with an installment plan needs `paymentType`. Posting the same order again returns the stored card. Queuing a payment charges nothing, so `Card` calls follow the global `timeout`.

### Sale

```csharp
await tefip.Sale.PostAsync(new SaleData { CustomerName = "Maria" });
await tefip.SaleItem.PostAsync(new SaleItem("ITEM-1", "789", "Café", 2m, 7.50m, 15.00m));
await tefip.SaleDiscount.PostAsync(new SaleAdjustment("DESC-1", 1.00m));
var coupon = await tefip.Sale.GetAsync();
await tefip.SaleFinalize.PostAsync(new SaleClosingOptions { Message = "Obrigado!" });
```

`SaleItem`, `SalePayment`, `SaleDiscount` and `SaleAddition` have `PostAsync`, `PatchAsync`, `DeleteAsync` and `ClearAsync`; `SaleItem` also has `CancelAsync`. Adding or changing an entry returns the stored entry; removing returns the whole coupon. An entry id cannot be `clear`, because that path removes every entry.

### Printing and display

```csharp
await tefip.PrintText.PostAsync(new[]
{
    TextLine.Text("TEF IP", new TextStyle { Bold = true, Alignment = TextAlignment.Center }),
    TextLine.Columns(new TextCell("Café", 70), new TextCell("R$ 15,00", 30, new TextStyle { Alignment = TextAlignment.Right })),
    TextLine.Divider(),
    TextLine.QrCode("https://www.tefip.com.br"),
});
await tefip.PrintImage.PostAsync(logoPng);
await tefip.PrintXml.PostAsync(danfeXml);
await tefip.PrintAcbr.PostAsync(acbrText);

await tefip.DisplayText.PostAsync(new DisplayTextRequest(new[] { TextLine.Text("Bem-vindo") }));
await tefip.DisplayImage.PostAsync(bannerPng, showCloseButton: false);
await tefip.DisplayImage.PostSourceAsync(new DisplayImageRequest("https://example.com/banner.png"));
await tefip.DisplayCarousel.PostAsync(new DisplayCarouselRequest(new[] { "https://example.com/1.png" }) { IntervalMs = 3000 });
await tefip.DisplayPop.PostAsync();
await tefip.DisplayClear.PostAsync();
```

`TextLine` also builds `Jump` (blank lines) and `Table` (a header row and item rows). `PrintXml` sends the DANFE as `application/text` and `PrintAcbr` as `text/plain`, both in UTF-8.

### Ask

```csharp
var answer = await tefip.Ask.PostAsync(new AskRequest(new AskQuestion { Question = "CPF na nota?", Type = QuestionType.Cpf }));
Console.WriteLine(answer.DisplayValue);
```

Questions wait for the operator, so like charges they ignore the global `timeout`. `AskForm` asks several questions at once and returns one `Answer` per question; `AskCancel` closes the open question, and the waiting call ends with status 499.

### Terminal, logs and notifications

```csharp
var status = await tefip.Status.GetAsync();
var info = await tefip.Info.GetAsync();
await tefip.Restart.PostAsync();
await tefip.Notification.PostAsync(new NotificationRequest("Pedido", "Novo pedido na mesa 12"));

var logs = await tefip.Log.GetAllAsync(new LogFilter { Level = LogLevel.Error, Limit = 50 }, search: "transaction");
var zip = await tefip.Log.DownloadZipAsync(new LogFilter { DateFrom = DateTimeOffset.UtcNow.AddDays(-1) });

using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(5));
await foreach (var entry in tefip.Log.StreamAsync(timeout: TimeSpan.FromSeconds(10), cancellationToken: stop.Token))
{
    Console.WriteLine(entry.Message);
}
```

The stream `timeout` covers only the start of the response; the stream itself runs until you `break` or cancel the token, which ends the loop with `OperationCanceledException`.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

## Features

| Area | Members |
|------|---------|
| Transactions | `Transaction.PostAsync`, `Transaction.GetAsync`, `Transaction.GetAllAsync`, `Reversal.PostAsync` |
| Order queue | `Card.PostAsync`, `Card.GetAsync`, `Card.DeleteAsync`, `Card.CompleteAsync` |
| Sale | `Sale`, `SaleItem`, `SalePayment`, `SaleDiscount`, `SaleAddition`, `SaleFinalize`, `SaleCancel` |
| Questions | `Ask`, `AskForm`, `AskCancel` |
| Display | `DisplayImage`, `DisplayText`, `DisplayCarousel`, `DisplayClear`, `DisplayPop` |
| Printing | `PrintImage`, `PrintText`, `PrintXml`, `PrintAcbr` |
| Logs | `Log.GetAllAsync`, `Log.DownloadZipAsync`, `Log.StreamAsync` |
| Terminal | `Status`, `Info`, `Restart`, `Notification` |

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

## Contributing

Contributions are welcome. Fork the repo, create a branch, commit, and submit a pull request. Commit titles use [gitmoji](https://gitmoji.dev/) and versions follow [Semantic Versioning](https://semver.org/).

```bash
dotnet build TefIP.sln
dotnet format TefIP.sln --verify-no-changes
dotnet test TefIP.sln
pwsh scripts/sync-spec.ps1   # refresh the API spec from the sibling ../tefip repository
```

The end-to-end tests run only when `TEFIP_E2E_URL` points at a test terminal (with `TEFIP_E2E_USERNAME` and `TEFIP_E2E_PASSWORD`), and they refuse port 9050.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---

## Contact

* GitHub: [TEF IP](https://github.com/TefIP)
* Website: https://www.djsystem.com.br

<p align="right">(<a href="#readme-top">back to top</a>)</p>

---


## Maintained by

<p align="center">
  <a href="https://www.djsystem.com.br/">
    <img src="https://avatars.githubusercontent.com/u/85188542?s=200&v=4" />
    <p align="center">Built and maintained by DJSYSTEM.</p>
  </a>
</p>

<p align="right">(<a href="#readme-top">back to top</a>)</p>
