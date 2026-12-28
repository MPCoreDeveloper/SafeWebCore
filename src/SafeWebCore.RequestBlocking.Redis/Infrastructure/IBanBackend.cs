namespace SafeWebCore.RequestBlocking.Redis.Infrastructure;

/// <summary>
/// The minimal Redis surface the ban store needs, so the store's logic can be tested without a Redis server.
/// </summary>
internal interface IBanBackend
{
    /// <summary>Returns <see langword="true"/> when the key exists.</summary>
    bool Exists(string key);

    /// <summary>
    /// Increments the key and applies <paramref name="timeToLive"/> when it was created by this call, atomically.
    /// </summary>
    /// <returns>The new counter value.</returns>
    long Increment(string key, TimeSpan timeToLive);

    /// <summary>Sets the key with a time to live.</summary>
    void Set(string key, TimeSpan timeToLive);

    /// <summary>Deletes the given keys.</summary>
    void Delete(params string[] keys);
}
