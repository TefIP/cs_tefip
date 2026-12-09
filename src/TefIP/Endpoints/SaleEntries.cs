using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TefIP.Internal;

namespace TefIP.Endpoints;

internal sealed class SaleEntries(Requester requester, string path)
{
    internal static readonly HttpMethod Patch = new("PATCH");

    internal Task<T> PostAsync<T>(string id, Action<System.Text.Json.Utf8JsonWriter> write, Func<JsonFields, T> read, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        PathSegment.SaleEntryId(id);
        return requester.JsonAsync(Call.Json(HttpMethod.Post, path, JsonBody.Object(write)), Read.Object(read), timeout, cancellationToken);
    }

    internal Task<T> PatchAsync<T>(string id, Action<System.Text.Json.Utf8JsonWriter> write, Func<JsonFields, T> read, TimeSpan? timeout, CancellationToken cancellationToken) =>
        requester.JsonAsync(Call.Json(Patch, PathOf(id), JsonBody.Object(write)), Read.Object(read), timeout, cancellationToken);

    internal Task<SaleCoupon> DeleteAsync(string id, TimeSpan? timeout, CancellationToken cancellationToken) =>
        CouponAsync(new Call(HttpMethod.Delete, PathOf(id)), timeout, cancellationToken);

    internal Task<SaleCoupon> CancelAsync(string id, TimeSpan? timeout, CancellationToken cancellationToken) =>
        CouponAsync(new Call(HttpMethod.Post, PathOf(id) + "/cancel"), timeout, cancellationToken);

    internal Task<SaleCoupon> ClearAsync(TimeSpan? timeout, CancellationToken cancellationToken) =>
        CouponAsync(new Call(HttpMethod.Delete, path + "/clear"), timeout, cancellationToken);

    private string PathOf(string id) => path + "/" + PathSegment.SaleEntryId(id);

    private Task<SaleCoupon> CouponAsync(Call call, TimeSpan? timeout, CancellationToken cancellationToken) =>
        requester.JsonAsync(call, Read.Object(SaleCoupon.Read), timeout, cancellationToken);
}
