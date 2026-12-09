using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

/// <summary><c>/sale/item</c>: the items of the open sale.</summary>
public sealed class SaleItemEndpoint
{
    private readonly SaleEntries _entries;

    internal SaleItemEndpoint(Requester requester) => _entries = new SaleEntries(requester, "/sale/item");

    public Task<SaleItem> PostAsync(SaleItem item, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.PostAsync(Required(item).Id, item.Write, SaleItem.Read, timeout, cancellationToken);

    /// <summary>Replaces the whole item; the id in the path wins over the one in <paramref name="item"/>.</summary>
    public Task<SaleItem> PatchAsync(string id, SaleItem item, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.PatchAsync(id, Required(item).Write, SaleItem.Read, timeout, cancellationToken);

    public Task<SaleCoupon> DeleteAsync(string id, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.DeleteAsync(id, timeout, cancellationToken);

    /// <summary>Keeps the item on the coupon, marked as canceled.</summary>
    public Task<SaleCoupon> CancelAsync(string id, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.CancelAsync(id, timeout, cancellationToken);

    public Task<SaleCoupon> ClearAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        _entries.ClearAsync(timeout, cancellationToken);

    private static SaleItem Required(SaleItem item) => item ?? throw new ArgumentNullException(nameof(item));
}
