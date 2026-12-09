using System;
using System.Threading.Tasks;
using TefIP;

// A checkout on the PDV: open the sale, add an item, charge it with Pix, register the payment and finalize.
var tefip = new TefIPClient("http://127.0.0.1:9050", "pdv", "senha-do-pdv", TimeSpan.FromSeconds(10));
var referenceId = "PEDIDO-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();

await tefip.Sale.PostAsync(new SaleData { CustomerName = "Maria" });
await tefip.SaleItem.PostAsync(new SaleItem("ITEM-1", "7891000100103", "Café", 2m, 7.50m, 15.00m));

var charge = await ChargeAsync(tefip, referenceId, 15.00m);
if (charge == ChargeResult.Unknown)
{
    // Neither cancel the sale nor charge again: the operator checks the terminal first.
    Console.WriteLine("Resultado desconhecido. Confira a transação " + referenceId + " no terminal antes de continuar.");
    return;
}

if (charge == ChargeResult.Refused)
{
    await tefip.SaleCancel.PostAsync(new SaleClosingOptions { Message = "Pagamento não aprovado" });
    return;
}

await tefip.SalePayment.PostAsync(new SalePayment("PGTO-1", 15.00m) { TPag = SalePaymentType.Pix, Description = "Pix" });
await tefip.SaleFinalize.PostAsync(new SaleClosingOptions { Message = "Obrigado!", MessageInterval = 3000 });
Console.WriteLine("Venda finalizada: " + referenceId);

static async Task<ChargeResult> ChargeAsync(TefIPClient tefip, string referenceId, decimal amount)
{
    try
    {
        var approval = await tefip.Transaction.PostAsync(
            new TransactionRequest(TransactionType.Pix, amount, referenceId),
            callerName: "Caixa 1",
            timeout: TimeSpan.FromMinutes(3));
        Console.WriteLine("Aprovado, NSU " + approval.Nsu);
        return ChargeResult.Paid;
    }
    catch (TefIPException exception) when (exception.OutcomeUnknown)
    {
        // The charge may have run: read what the terminal stored under this referenceId instead of charging again.
        return await ReadBackAsync(tefip, referenceId);
    }
    catch (TefIPRequestException exception)
    {
        Console.WriteLine("Cobrança recusada (" + exception.StatusCode + "): " + exception.Message);
        return ChargeResult.Refused;
    }
}

static async Task<ChargeResult> ReadBackAsync(TefIPClient tefip, string referenceId)
{
    try
    {
        var stored = await tefip.Transaction.GetAsync(referenceId);
        return stored.TransactionStatus switch
        {
            TransactionStatus.Paid => ChargeResult.Paid,
            TransactionStatus.Cancelled => ChargeResult.Refused,
            _ => ChargeResult.Unknown,
        };
    }
    catch (TefIPException)
    {
        return ChargeResult.Unknown;
    }
}

internal enum ChargeResult
{
    Paid,
    Refused,
    Unknown,
}
