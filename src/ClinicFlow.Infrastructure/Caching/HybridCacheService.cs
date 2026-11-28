using ClinicFlow.Application.Interfaces;
using Microsoft.Extensions.Caching.Hybrid;

namespace ClinicFlow.Infrastructure.Caching;

/// <summary>
/// Two-tier L1 (in-process memory) + L2 (Redis) cache built on .NET 11 HybridCache
/// with built-in cache-stampede protection and tag-based invalidation.
/// </summary>
public sealed class HybridCacheService(HybridCache hybridCache) : ICacheService
{
    public ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        TimeSpan? expiration = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        var options = new HybridCacheEntryOptions
        {
            Expiration = expiration ?? TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromSeconds(30)
        };

        return hybridCache.GetOrCreateAsync(
            key,
            factory,
            options,
            tags,
            ct);
    }

    public ValueTask RemoveAsync(string key, CancellationToken ct = default)
        => hybridCache.RemoveAsync(key, ct);

    public ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default)
        => hybridCache.RemoveByTagAsync(tag, ct);
}
