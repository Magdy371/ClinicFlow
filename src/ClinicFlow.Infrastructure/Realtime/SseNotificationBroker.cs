using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ClinicFlow.Infrastructure.Realtime;

public sealed class SseNotificationBroker(
    IConnectionMultiplexer? redis,
    ILogger<SseNotificationBroker> logger) : ISseNotificationBroker
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Channel<NotificationEventDto>>> _localSubscribers = new();

    public async Task PublishAsync(Guid clinicId, Guid patientId, NotificationEventDto evt, CancellationToken ct = default)
    {
        var channelName = CacheKeys.PatientSseChannel(clinicId, patientId);

        if (redis is { IsConnected: true })
        {
            try
            {
                var payload = JsonSerializer.Serialize(evt, JsonOpts);
                await redis.GetSubscriber().PublishAsync(RedisChannel.Literal(channelName), payload);
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Redis Pub/Sub publish failed on {Channel}; delivering locally.", channelName);
            }
        }

        DeliverLocally(channelName, evt);
    }

    public async IAsyncEnumerable<NotificationEventDto> SubscribeAsync(
        Guid clinicId, Guid patientId, [EnumeratorCancellation] CancellationToken ct)
    {
        var channelName = CacheKeys.PatientSseChannel(clinicId, patientId);
        var subId = Guid.NewGuid();
        var channel = Channel.CreateBounded<NotificationEventDto>(new BoundedChannelOptions(64)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        var bucket = _localSubscribers.GetOrAdd(channelName, _ => new());
        bucket[subId] = channel;

        ISubscriber? redisSub = null;
        Action<RedisChannel, RedisValue>? handler = null;

        if (redis is { IsConnected: true })
        {
            redisSub = redis.GetSubscriber();
            handler = (_, msg) =>
            {
                try
                {
                    var dto = JsonSerializer.Deserialize<NotificationEventDto>(msg.ToString(), JsonOpts);
                    if (dto is not null) channel.Writer.TryWrite(dto);
                }
                catch { }
            };
            await redisSub.SubscribeAsync(RedisChannel.Literal(channelName), handler);
        }

        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(ct))
            {
                yield return item;
            }
        }
        finally
        {
            bucket.TryRemove(subId, out _);
            channel.Writer.TryComplete();
            if (redisSub is not null && handler is not null)
            {
                try { await redisSub.UnsubscribeAsync(RedisChannel.Literal(channelName), handler); }
                catch { }
            }
        }
    }

    private void DeliverLocally(string channelName, NotificationEventDto evt)
    {
        if (!_localSubscribers.TryGetValue(channelName, out var bucket)) return;
        foreach (var ch in bucket.Values)
            ch.Writer.TryWrite(evt);
    }
}
