using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/sale/payment</c>: the payments shown on the sale. They record payments and charge nothing.</summary>
public sealed class SalePaymentEndpoint
{
    private readonly SaleEntries _entries;

    internal SalePaymentEndpoint(Requester requester) => _entries = new SaleEntries(requester, "/sale/payment");

    public Task<SalePayment> PostAsync(SalePayment payment, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.PostAsync(Required(payment).Id, payment.Write, SalePayment.Read, timeout, cancellationToken);

    public Task<SalePayment> PatchAsync(string id, SalePayment payment, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.PatchAsync(id, Required(payment).Write, SalePayment.Read, timeout, cancellationToken);

    public Task<SaleCoupon> DeleteAsync(string id, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.DeleteAsync(id, timeout, cancellationToken);

    public Task<SaleCoupon> ClearAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.ClearAsync(timeout, cancellationToken);

    private static SalePayment Required(SalePayment payment) => payment ?? throw new ArgumentNullException(nameof(payment));
}
