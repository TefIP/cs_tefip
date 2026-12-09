using System;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>A transaction in the terminal history. Older terminals leave out the fields they did not record.</summary>
/// <param name="ChargeIdentification">The caller name sent with the charge.</param>
/// <param name="ReversalIdentification">The caller name sent with the reversal.</param>
public sealed record TransactionRecord(
    string? ReferenceId,
    PaymentMethod Type,
    TransactionStatus TransactionStatus,
    InstallmentType InstallmentType,
    decimal Amount,
    int Installments,
    string? Nsu,
    string? Cnpj,
    string? CAut,
    string? TBand,
    string? TPag,
    string? Txid,
    string? Acquirer,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? CancelledAt,
    TransactionOrigin? ChargeOrigin,
    string? ChargeIdentification,
    TransactionOrigin? ReversalOrigin,
    string? ReversalIdentification,
    JsonElement? PaymentDetails,
    JsonElement? ReversalDetails)
{
    internal static TransactionRecord Read(JsonFields json) =>
        new(
            json.OptionalText("referenceId"),
            json.Enum("type", Wire.PaymentMethods),
            json.Enum("transactionStatus", Wire.TransactionStatuses),
            json.Enum("installmentType", Wire.InstallmentTypes),
            json.Number("amount"),
            json.Int32("installments"),
            json.OptionalText("nsu"),
            json.OptionalText("cnpj"),
            json.OptionalText("cAut"),
            json.OptionalText("tBand"),
            json.OptionalText("tPag"),
            json.OptionalText("txid"),
            json.OptionalText("acquirer"),
            json.OptionalUnixTime("createdAt"),
            json.OptionalUnixTime("updatedAt"),
            json.OptionalUnixTime("cancelledAt"),
            json.OptionalEnum("chargeOrigin", Wire.TransactionOrigins),
            json.OptionalText("chargeIdentification"),
            json.OptionalEnum("reversalOrigin", Wire.TransactionOrigins),
            json.OptionalText("reversalIdentification"),
            json.OptionalDetails("paymentDetails"),
            json.OptionalDetails("reversalDetails"));
}
