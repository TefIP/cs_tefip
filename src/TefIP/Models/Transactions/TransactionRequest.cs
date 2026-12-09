using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>A charge. The amount, reference id and details stay out of <see cref="ToString"/>.</summary>
public sealed record TransactionRequest
{
    /// <param name="type">The payment type.</param>
    /// <param name="amount">BRL, positive, at most 2 decimals. It is sent exactly as given, never rounded.</param>
    /// <param name="referenceId">Your id for the charge, used later to read it back or reverse it. Letters, digits and - . _ ~ ! $ &amp; ' ( ) * + , ; = : @ only.</param>
    /// <param name="installments">1 or more.</param>
    /// <param name="installmentType">Who pays the interest of an installment plan.</param>
    /// <param name="details">Extra parameters for the acquirer.</param>
    public TransactionRequest(
        TransactionType type,
        decimal amount,
        string? referenceId = null,
        int installments = 1,
        InstallmentType installmentType = InstallmentType.Single,
        IReadOnlyDictionary<string, object?>? details = null)
    {
        Wire.TransactionTypes.Wire(type, "type");
        Wire.InstallmentTypes.Wire(installmentType, "installmentType");
        if (installments < 1)
        {
            throw new TefIPValidationException("installments must be 1 or more");
        }

        Type = type;
        Amount = ChargeAmount.Check(amount, "amount");
        ReferenceId = referenceId is null ? null : PathSegment.Plain(referenceId, "referenceId");
        Installments = installments;
        InstallmentType = installmentType;
        Details = JsonDetails.From(details, "details");
    }

    public TransactionType Type { get; }

    public decimal Amount { get; }

    public string? ReferenceId { get; }

    public int Installments { get; }

    public InstallmentType InstallmentType { get; }

    public JsonElement? Details { get; }

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteString("tPag", Wire.TransactionTypes.Wire(Type, "type"));
        writer.WriteNumber("amount", Amount);
        writer.WriteNumber("installments", Installments);
        writer.WriteString("installmentType", Wire.InstallmentTypes.Wire(InstallmentType, "installmentType"));
        writer.WriteOptional("referenceId", ReferenceId);
        writer.WriteOptional("details", Details);
    }

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Type = ").Append(Type);
        return true;
    }
}
