using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>
/// An order queued on the terminal for the operator to run. Build it with one of the static methods. The payload
/// (amounts, texts, images) stays out of <see cref="ToString"/>.
/// </summary>
public sealed class CardRequest
{
    private const int LongestReferenceId = 64;
    private const int LongestDescription = 80;
    private readonly Action<Utf8JsonWriter> _writePayload;

    private CardRequest(string referenceId, CardType type, string? description, Action<Utf8JsonWriter> writePayload)
    {
        if (referenceId is null)
        {
            throw new TefIPValidationException("referenceId must be non-empty and not \".\" or \"..\"");
        }

        PathSegment.Encoded(referenceId, "referenceId");
        if (referenceId.Length > LongestReferenceId)
        {
            throw new TefIPValidationException("referenceId must have at most 64 characters");
        }

        if (description is { Length: > LongestDescription })
        {
            throw new TefIPValidationException("description must have at most 80 characters");
        }

        ReferenceId = referenceId;
        Type = type;
        Description = description;
        _writePayload = writePayload;
    }

    /// <summary>Your id for the order: it reads, cancels and completes it later, and sending it again returns the same order.</summary>
    public string ReferenceId { get; }

    public CardType Type { get; }

    /// <summary>The text the operator sees on the order, at most 80 characters.</summary>
    public string? Description { get; }

    /// <summary>A charge run by the operator.</summary>
    /// <param name="amount">BRL, positive, at most 2 decimals. It is sent exactly as given, never rounded.</param>
    /// <param name="paymentType">Leave it out to let the operator choose; required with an installment plan.</param>
    public static CardRequest Payment(
        string referenceId,
        decimal amount,
        CardPaymentType? paymentType = null,
        int installments = 1,
        InstallmentType installmentType = InstallmentType.Single,
        IReadOnlyDictionary<string, object?>? details = null,
        string? description = null)
    {
        var checkedAmount = ChargeAmount.Check(amount, "payload.amount");
        var tPag = paymentType is { } type ? Wire.CardPaymentTypes.Wire(type, "paymentType") : null;
        var installmentWire = Wire.InstallmentTypes.Wire(installmentType, "installmentType");
        if (installments < 1)
        {
            throw new TefIPValidationException("installments must be 1 or more");
        }

        if (installmentType != InstallmentType.Single && tPag is null)
        {
            throw new TefIPValidationException("paymentType is required with installmentType " + installmentWire);
        }

        var detailsJson = JsonDetails.From(details, "details");
        return new CardRequest(referenceId, CardType.Payment, description, writer =>
        {
            writer.WriteNumber("amount", checkedAmount);
            writer.WriteOptional("tPag", tPag);
            writer.WriteNumber("installments", installments);
            writer.WriteString("installmentType", installmentWire);
            writer.WriteOptional("details", detailsJson);
        });
    }

    /// <summary>Reverses the charge of a completed payment order of this terminal.</summary>
    public static CardRequest ReversalOfCard(string referenceId, string cardReferenceId, string? description = null) =>
        new(referenceId, CardType.Reversal, description, Text("cardReferenceId", NonEmpty(cardReferenceId, "cardReferenceId")));

    /// <summary>Reverses the transaction of this terminal with this reference id.</summary>
    public static CardRequest ReversalOfTransaction(string referenceId, string transactionReferenceId, string? description = null) =>
        new(referenceId, CardType.Reversal, description, Text("transactionReferenceId", NonEmpty(transactionReferenceId, "transactionReferenceId")));

    public static CardRequest PrintText(string referenceId, IReadOnlyList<TextLine> lines, string? description = null) =>
        new(referenceId, CardType.PrintText, description, writer =>
        {
            writer.WritePropertyName("content");
            TextLine.WriteAll(writer, lines);
        });

    public static CardRequest PrintImage(string referenceId, byte[] image, string? description = null)
    {
        var base64 = Convert.ToBase64String(image is { Length: > 0 } ? image : throw new TefIPValidationException("image must not be empty"));
        return new(referenceId, CardType.PrintImage, description, Text("image", base64));
    }

    /// <param name="xml">The NF-e or NFC-e XML; the terminal prints the DANFE.</param>
    public static CardRequest PrintXml(string referenceId, string xml, string? description = null) =>
        new(referenceId, CardType.PrintXml, description, Text("xml", NonEmpty(xml, "xml")));

    /// <param name="content">An ACBr layout.</param>
    public static CardRequest PrintAcbr(string referenceId, string content, string? description = null) =>
        new(referenceId, CardType.PrintAcbr, description, Text("content", NonEmpty(content, "content")));

    public static CardRequest Ask(string referenceId, AskRequest request, string? description = null) =>
        new(referenceId, CardType.Ask, description, Payload(request, "request").Write);

    public static CardRequest AskForm(string referenceId, AskFormRequest form, string? description = null) =>
        new(referenceId, CardType.AskForm, description, Payload(form, "form").Write);

    public static CardRequest Notification(string referenceId, NotificationRequest notification, string? description = null) =>
        new(referenceId, CardType.Notification, description, Payload(notification, "notification").Write);

    public static CardRequest DisplayText(string referenceId, DisplayTextRequest text, string? description = null) =>
        new(referenceId, CardType.DisplayText, description, Payload(text, "text").Write);

    public static CardRequest DisplayImage(string referenceId, DisplayImageRequest image, string? description = null) =>
        new(referenceId, CardType.DisplayImage, description, Payload(image, "image").Write);

    public override string ToString()
    {
        var text = new StringBuilder("CardRequest { Type = ");
        return text.Append(Type).Append(" }").ToString();
    }

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteString("referenceId", ReferenceId);
        writer.WriteString("type", Wire.CardTypes.Wire(Type, "type"));
        writer.WriteOptional("description", Description);
        writer.WriteObject("payload", _writePayload);
    }

    private static Action<Utf8JsonWriter> Text(string name, string value) => writer => writer.WriteString(name, value);

    private static string NonEmpty(string value, string field) =>
        string.IsNullOrEmpty(value) ? throw new TefIPValidationException($"{field} must not be empty") : value;

    private static T Payload<T>(T payload, string field)
        where T : class =>
        payload ?? throw new TefIPValidationException($"{field} must not be null");
}
