using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/sale</c>: the sale shown to the customer.</summary>
public sealed class SaleEndpoint
{
    private readonly Requester _requester;

    internal SaleEndpoint(Requester requester) => _requester = requester;

    public Task<SaleCoupon> GetAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        SendAsync(new Call(HttpMethod.Get, "/sale"), timeout, cancellationToken);

    /// <summary>Opens a sale. The terminal answers 409 while another sale is open.</summary>
    public Task<SaleCoupon> PostAsync(SaleData? sale = null, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        SendAsync(Call.Json(HttpMethod.Post, "/sale", JsonBody.Object((sale ?? new SaleData()).Write)), timeout, cancellationToken);

    public Task<SaleCoupon> PatchAsync(SaleData sale, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        if (sale is null)
        {
            throw new ArgumentNullException(nameof(sale));
        }

        return SendAsync(Call.Json(SaleEntries.Patch, "/sale", JsonBody.Object(sale.Write)), timeout, cancellationToken);
    }

    /// <summary>Removes every item, payment, discount and addition of the open sale.</summary>
    public Task<SaleCoupon> ClearAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        SendAsync(new Call(HttpMethod.Delete, "/sale/clear"), timeout, cancellationToken);

    private Task<SaleCoupon> SendAsync(Call call, TimeSpan? timeout, CancellationToken cancellationToken) =>
        _requester.JsonAsync(call, Read.Object(SaleCoupon.Read), timeout, cancellationToken);
}
