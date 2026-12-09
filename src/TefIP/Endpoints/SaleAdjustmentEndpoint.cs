using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/sale/discount</c> or <c>/sale/addition</c>: discounts or additions on the whole sale.</summary>
public sealed class SaleAdjustmentEndpoint
{
    private readonly SaleEntries _entries;

    internal SaleAdjustmentEndpoint(Requester requester, string path) => _entries = new SaleEntries(requester, path);

    public Task<SaleAdjustment> PostAsync(SaleAdjustment adjustment, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.PostAsync(Required(adjustment).Id, adjustment.Write, SaleAdjustment.Read, timeout, cancellationToken);

    public Task<SaleAdjustment> PatchAsync(string id, SaleAdjustment adjustment, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.PatchAsync(id, Required(adjustment).Write, SaleAdjustment.Read, timeout, cancellationToken);

    public Task<SaleCoupon> DeleteAsync(string id, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.DeleteAsync(id, timeout, cancellationToken);

    public Task<SaleCoupon> ClearAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.ClearAsync(timeout, cancellationToken);

    private static SaleAdjustment Required(SaleAdjustment adjustment) => adjustment ?? throw new ArgumentNullException(nameof(adjustment));
}
