using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using TefIP.Endpoints;
using TefIP.Internal;
using TefIP.Transport;

namespace TefIP;

/// <summary>
/// The client of one TEF IP terminal. It holds no connection: each call opens and closes its own, so one instance can
/// be shared. Every method can throw <see cref="TefIPValidationException"/> before sending,
/// <see cref="TefIPRequestException"/> and <see cref="TefIPUnexpectedResponseException"/>.
/// </summary>
[DebuggerDisplay("{ToString(),nq}")]
public sealed class TefIPClient
{
    public const string DefaultBaseUrl = "http://127.0.0.1:9050";

    /// <param name="baseUrl">The terminal address, or a relay address with its path.</param>
    /// <param name="username">The Basic Auth user; sent only together with <paramref name="password"/>.</param>
    /// <param name="password">The Basic Auth password. It never appears in messages, <see cref="ToString"/> or the debugger.</param>
    /// <param name="timeout">
    /// The limit for each call, response body included. Charges, reversals and questions ignore it: they wait for a
    /// person and take only the timeout passed to the call. Without it, calls wait without limit.
    /// </param>
    /// <param name="headers">Extra headers sent with every request.</param>
    /// <param name="transport">How requests are sent; <see cref="HttpTransport"/> by default.</param>
    [SuppressMessage("Design", "CA1054", Justification = "The address is configuration text; it is validated here.")]
    public TefIPClient(
        string baseUrl = DefaultBaseUrl,
        string? username = null,
        string? password = null,
        TimeSpan? timeout = null,
        IReadOnlyDictionary<string, string>? headers = null,
        ITefIPTransport? transport = null)
    {
        var requester = new Requester(
            BaseUrl.Normalize(baseUrl),
            RequestHeaders.Build(username, password, headers),
            TimeLimit.Check(timeout, "timeout"),
            transport ?? new HttpTransport());
        Address = requester.BaseUrl;
        Transaction = new TransactionEndpoint(requester);
        Reversal = new ReversalEndpoint(requester);
        Card = new CardEndpoint(requester);
        Sale = new SaleEndpoint(requester);
        SaleItem = new SaleItemEndpoint(requester);
        SalePayment = new SalePaymentEndpoint(requester);
        SaleDiscount = new SaleAdjustmentEndpoint(requester, "/sale/discount");
        SaleAddition = new SaleAdjustmentEndpoint(requester, "/sale/addition");
        SaleFinalize = new SaleClosingEndpoint(requester, "/sale/finalize");
        SaleCancel = new SaleClosingEndpoint(requester, "/sale/cancel");
        Ask = new AskEndpoint(requester);
        AskForm = new AskFormEndpoint(requester);
        AskCancel = new CommandEndpoint(requester, "/ask/cancel");
        DisplayImage = new DisplayImageEndpoint(requester);
        DisplayText = new DisplayTextEndpoint(requester);
        DisplayCarousel = new DisplayCarouselEndpoint(requester);
        DisplayClear = new CommandEndpoint(requester, "/display/clear");
        DisplayPop = new CommandEndpoint(requester, "/display/pop");
        PrintImage = new PrintImageEndpoint(requester);
        PrintText = new PrintTextEndpoint(requester);
        PrintXml = new PrintDocumentEndpoint(requester, "/print/xml", Content.XmlText);
        PrintAcbr = new PrintDocumentEndpoint(requester, "/print/acbr", Content.PlainText);
        Log = new LogEndpoint(requester);
        Status = new StatusEndpoint(requester);
        Info = new InfoEndpoint(requester);
        Restart = new RestartEndpoint(requester);
        Notification = new NotificationEndpoint(requester);
    }

    /// <summary>The base URL without a trailing slash.</summary>
    public string Address { get; }

    public TransactionEndpoint Transaction { get; }

    public ReversalEndpoint Reversal { get; }

    public CardEndpoint Card { get; }

    public SaleEndpoint Sale { get; }

    public SaleItemEndpoint SaleItem { get; }

    public SalePaymentEndpoint SalePayment { get; }

    public SaleAdjustmentEndpoint SaleDiscount { get; }

    public SaleAdjustmentEndpoint SaleAddition { get; }

    public SaleClosingEndpoint SaleFinalize { get; }

    public SaleClosingEndpoint SaleCancel { get; }

    public AskEndpoint Ask { get; }

    public AskFormEndpoint AskForm { get; }

    public CommandEndpoint AskCancel { get; }

    public DisplayImageEndpoint DisplayImage { get; }

    public DisplayTextEndpoint DisplayText { get; }

    public DisplayCarouselEndpoint DisplayCarousel { get; }

    public CommandEndpoint DisplayClear { get; }

    public CommandEndpoint DisplayPop { get; }

    public PrintImageEndpoint PrintImage { get; }

    public PrintTextEndpoint PrintText { get; }

    public PrintDocumentEndpoint PrintXml { get; }

    public PrintDocumentEndpoint PrintAcbr { get; }

    public LogEndpoint Log { get; }

    public StatusEndpoint Status { get; }

    public InfoEndpoint Info { get; }

    public RestartEndpoint Restart { get; }

    public NotificationEndpoint Notification { get; }

    public override string ToString() => "TefIPClient " + Address;
}
