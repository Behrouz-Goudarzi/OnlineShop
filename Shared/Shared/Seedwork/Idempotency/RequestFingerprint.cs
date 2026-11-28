using System.Security.Cryptography;
using System.Text;

namespace OnlineShop.Shared.Seedwork.Idempotency;

/// <summary>
/// D-21: an <c>Idempotency-Key</c> identifies one intent, not one URL. A replay with the same key
/// and the same body returns the original result; the same key with a different body is a client
/// bug (a retried request that was edited in flight) and must be refused with a conflict instead of
/// silently returning the first result. The fingerprint is a stable hash of the parts that decide
/// what the request means, so it survives JSON formatting differences such as property order.
/// </summary>
public static class RequestFingerprint
{
    /// <summary>
    /// Hashes the supplied parts, in the order they are given. A null and an empty part are
    /// deliberately distinct: "no coupon" and "an empty coupon code" are different requests.
    /// </summary>
    public static string Compute(params object?[] parts)
    {
        var builder = new StringBuilder();
        foreach (var part in parts)
        {
            if (part is null)
            {
                builder.Append("<null>");
            }
            else if (part is System.Collections.IEnumerable sequence and not string)
            {
                builder.Append('[');
                foreach (var item in sequence)
                {
                    builder.Append(item?.ToString() ?? "<null>");
                    builder.Append('|');
                }

                builder.Append(']');
            }
            else
            {
                builder.Append(part.ToString());
            }

            builder.Append('\u001f');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();
    }
}
