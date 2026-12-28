using System.Globalization;
using StackExchange.Redis;

namespace SafeWebCore.RequestBlocking.Redis.Infrastructure;

/// <summary>
/// The Redis implementation of <see cref="IBanBackend"/>: plain keys with a TTL, plus one Lua script so the hit
/// counter and its expiry are set in a single round trip.
/// </summary>
/// <remarks>
/// The script is what makes the auto-ban correct across a cluster: two instances incrementing the same key never
/// create a counter without an expiry, and the count is read and incremented atomically.
/// </remarks>
internal sealed class StackExchangeRedisBanBackend : IBanBackend
{
    /// <summary>
    /// Increments the hit counter and sets its expiry only when the key was created, in one atomic step.
    /// </summary>
    internal const string IncrementScript =
        "local current = redis.call('INCR', KEYS[1])\n" +
        "if current == 1 then\n" +
        "  redis.call('PEXPIRE', KEYS[1], ARGV[1])\n" +
        "end\n" +
        "return current";

    private readonly IDatabase _database;

    /// <summary>
    /// Creates the backend for a Redis database.
    /// </summary>
    /// <param name="database">The database to write to.</param>
    public StackExchangeRedisBanBackend(IDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);

        _database = database;
    }

    /// <inheritdoc />
    public bool Exists(string key) => _database.KeyExists(key);

    /// <inheritdoc />
    public long Increment(string key, TimeSpan timeToLive)
    {
        var milliseconds = (long)timeToLive.TotalMilliseconds;
        var result = _database.ScriptEvaluate(
            IncrementScript,
            [new RedisKey(key)],
            [new RedisValue(milliseconds.ToString(CultureInfo.InvariantCulture))]);

        return (long)result;
    }

    /// <inheritdoc />
    public void Set(string key, TimeSpan timeToLive) => _ = _database.StringSet(key, "1", timeToLive);

    /// <inheritdoc />
    public void Delete(params string[] keys)
    {
        if (keys.Length == 0)
        {
            return;
        }

        var redisKeys = new RedisKey[keys.Length];
        for (var index = 0; index < keys.Length; index++)
        {
            redisKeys[index] = keys[index];
        }

        _ = _database.KeyDelete(redisKeys);
    }
}
