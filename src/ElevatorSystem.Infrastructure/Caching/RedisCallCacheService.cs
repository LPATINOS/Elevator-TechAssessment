using System.Text.Json;
using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using Microsoft.Extensions.Caching.Distributed;

namespace ElevatorSystem.Infrastructure.Caching;

/// <summary>
/// Redis implementation of the call cache service.
/// Provides distributed caching for elevator calls.
/// </summary>
public sealed class RedisCallCacheService : ICallCacheService
{
    private readonly IDistributedCache _cache;
    private const string CallKeyPrefix = "call:";
    private const string PendingCallsKey = "calls:pending";
    private static readonly TimeSpan DefaultExpiration = TimeSpan.FromHours(1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public RedisCallCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task SetCallAsync(ElevatorCall call, CancellationToken cancellationToken = default)
    {
        var key = $"{CallKeyPrefix}{call.Id}";
        var json = JsonSerializer.Serialize(call, JsonOptions);

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = DefaultExpiration
        };

        await _cache.SetStringAsync(key, json, options, cancellationToken);

        // Also add to pending calls set if not completed
        if (!call.IsCompleted)
        {
            await AddToPendingSetAsync(call.Id, cancellationToken);
        }
    }

    public async Task<ElevatorCall?> GetCallAsync(Guid callId, CancellationToken cancellationToken = default)
    {
        var key = $"{CallKeyPrefix}{callId}";
        var json = await _cache.GetStringAsync(key, cancellationToken);

        if (string.IsNullOrEmpty(json))
            return null;

        return JsonSerializer.Deserialize<ElevatorCall>(json, JsonOptions);
    }

    public async Task RemoveCallAsync(Guid callId, CancellationToken cancellationToken = default)
    {
        var key = $"{CallKeyPrefix}{callId}";
        await _cache.RemoveAsync(key, cancellationToken);
        await RemoveFromPendingSetAsync(callId, cancellationToken);
    }

    public async Task<IReadOnlyList<ElevatorCall>> GetPendingCallsAsync(CancellationToken cancellationToken = default)
    {
        var pendingIdsJson = await _cache.GetStringAsync(PendingCallsKey, cancellationToken);

        if (string.IsNullOrEmpty(pendingIdsJson))
            return [];

        var pendingIds = JsonSerializer.Deserialize<List<Guid>>(pendingIdsJson, JsonOptions) ?? [];

        if (pendingIds.Count == 0)
            return [];

        // Fetch all calls in parallel to avoid N+1 problem
        var fetchTasks = pendingIds.Select(id => GetCallAsync(id, cancellationToken));
        var results = await Task.WhenAll(fetchTasks);

        // Filter out null and completed calls
        return results
            .Where(call => call is not null && !call.IsCompleted)
            .Cast<ElevatorCall>()
            .ToList();
    }

    private async Task AddToPendingSetAsync(Guid callId, CancellationToken cancellationToken)
    {
        var pendingIdsJson = await _cache.GetStringAsync(PendingCallsKey, cancellationToken);
        var pendingIds = string.IsNullOrEmpty(pendingIdsJson)
            ? new List<Guid>()
            : JsonSerializer.Deserialize<List<Guid>>(pendingIdsJson, JsonOptions) ?? [];

        if (!pendingIds.Contains(callId))
        {
            pendingIds.Add(callId);
            var json = JsonSerializer.Serialize(pendingIds, JsonOptions);
            await _cache.SetStringAsync(PendingCallsKey, json, cancellationToken);
        }
    }

    private async Task RemoveFromPendingSetAsync(Guid callId, CancellationToken cancellationToken)
    {
        var pendingIdsJson = await _cache.GetStringAsync(PendingCallsKey, cancellationToken);

        if (string.IsNullOrEmpty(pendingIdsJson))
            return;

        var pendingIds = JsonSerializer.Deserialize<List<Guid>>(pendingIdsJson, JsonOptions) ?? [];
        if (pendingIds.Remove(callId))
        {
            var json = JsonSerializer.Serialize(pendingIds, JsonOptions);
            await _cache.SetStringAsync(PendingCallsKey, json, cancellationToken);
        }
    }
}
