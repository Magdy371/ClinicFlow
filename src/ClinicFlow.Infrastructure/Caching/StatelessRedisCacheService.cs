using System.Text.Json;
using ClinicFlow.Application.Interfaces;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ClinicFlow.Infrastructure.Caching;

/// <summary>
/// Strictly stateless L2 Redis cache (no stale L1 in-process cache across horizontal pods).
/// Supports tag-based atomic invalidation via Redis Sets and graceful DB fallback if Redis is unavailable.
/// </summary>
public sealed class StatelessRedisCacheService(
    IConnectionMultiplexer? redis,
    ILogger<StatelessRedisCacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public async ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        TimeSpan? expiration = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        var ttl = expiration ?? TimeSpan.FromMinutes(5);

        if (redis is { IsConnected: true })
        {
            try
            {
                var db = redis.GetDatabase();
                var cached = await db.StringGetAsync(key);
                if (cached.HasValue)
                {
                    var deserialized = JsonSerializer.Deserialize<T>(cached.ToString(), JsonOpts);
                    if (deserialized is not null)
                        return deserialized;
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Redis GET failed for key {Key}; falling back to database.", key);
            }
        }

        var value = await factory(ct);

        if (redis is { IsConnected: true } && value is not null)
        {
            try
            {
                var db = redis.GetDatabase();
                var payload = JsonSerializer.Serialize(value, JsonOpts);
                await db.StringSetAsync(key, payload, ttl);

                if (tags is not null)
                {
                    var batch = db.CreateBatch();
                    var tasks = new List<Task>();
                    foreach (var tag in tags)
                    {
                        var tagKey = $"clinicflow:tag:{tag}";
                        tasks.Add(batch.SetAddAsync(tagKey, key));
                        tasks.Add(batch.KeyExpireAsync(tagKey, TimeSpan.FromHours(24)));
                    }
                    batch.Execute();
                    await Task.WhenAll(tasks);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Redis SET failed for key {Key}; continuing statelessly.", key);
            }
        }

        return value;
    }

    public async ValueTask RemoveAsync(string key, CancellationToken ct = default)
    {
        if (redis is not { IsConnected: true }) return;
        try { await redis.GetDatabase().KeyDeleteAsync(key); }
        catch (Exception ex) { logger.LogWarning(ex, "Redis DEL failed for key {Key}.", key); }
    }

    public async ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default)
    {
        if (redis is not { IsConnected: true }) return;
        try
        {
            var db = redis.GetDatabase();
            var tagKey = $"clinicflow:tag:{tag}";
            var members = await db.SetMembersAsync(tagKey);
            if (members.Length > 0)
            {
                var keys = members.Select(m => (RedisKey)m.ToString()).Append(tagKey).ToArray();
                await db.KeyDeleteAsync(keys);
            }
        }
        catch (Exception ex) { logger.LogWarning(ex, "Redis tag invalidation failed for tag {Tag}.", tag); }
    }
}
