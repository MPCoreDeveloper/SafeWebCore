# 23. SafeWebCore.RequestBlocking.Redis

Chapter 22 ends with a limitation: the default `InMemoryIpBanStore` lives in one process. Behind a load balancer that
means every instance keeps its own ban list, and across several sites every site has to detect the same attacker on its
own. This chapter is the companion package that removes that limitation: the ban list and the auto-ban counter move into
Redis, so the cluster makes **one** decision.

```bash
dotnet add package SafeWebCore.RequestBlocking.Redis
```

## Why a shared store, and not a shared rule

A rule is a statement about traffic ("only the Netherlands"); a ban is a statement about a **client**. Rules can be
evaluated anywhere, so every instance can apply them independently. A ban cannot: the moment site A decides that
`203.0.113.7` is hostile, that knowledge exists in exactly one place. Copying it per process means site B has to spend
its own requests, its own analysis and its own time to reach the same conclusion — if it reaches it at all before the
attacker finds an endpoint that answers.

One shared key space fixes both halves of the problem:

- **The decision is shared.** Site A writes `ban:{ip}`; site B reads it and rejects the next request without
  re-analysing anything.
- **The evidence is shared.** The auto-ban counter (`hits:{ip}`) is the same key on every site, so noise against site A
  counts towards the threshold on site B. An attacker who spreads a scan over five sites reaches the threshold five
  times faster.

## Registration

```csharp
using SafeWebCore.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Redis.Extensions;

builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyNetherlands();
    o.AutoBan.Enabled = true;
    o.AutoBan.Threshold = 10;
    o.AutoBan.BanDuration = TimeSpan.FromHours(1);
});

// Same prefix and database on every site in the cluster.
builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6380,ssl=true,abortConnect=false");

app.UseSafeWebCoreRequestBlocking();
```

| Overload | Use it when |
| --- | --- |
| `AddSafeWebCoreRequestBlockingRedisStore()` | You already registered an `IConnectionMultiplexer` (recommended: share it with your cache and session code) |
| `AddSafeWebCoreRequestBlockingRedisStore("…")` | The package may own the connection; it is opened lazily on first use |
| `AddSafeWebCoreRequestBlockingRedisStore(o => …)` | Configure the store and use the registered connection |
| `AddSafeWebCoreRequestBlockingRedisStore(configuration)` | Bind the store options from `SafeWebCore:RequestBlocking:Redis` |

Every overload **replaces** the store registered by `AddSafeWebCoreRequestBlocking`, so the order of the two calls does
not matter. The store is a singleton, and the `IConnectionMultiplexer` is registered as a singleton when you pass a
configuration string.

## The shared key space

Two keys per address, both with a time to live:

| Key | Written by | TTL | Read by |
| --- | --- | --- | --- |
| `{prefix}ban:{ip}` | `Ban(…)`, the auto-ban threshold, the fraud bridge | `BanDuration` | `IsBanned(…)` on every site |
| `{prefix}hits:{ip}` | `RecordSuspiciousHit(…)` | `AutoBan.Window` | The next `RecordSuspiciousHit` |

The counter is incremented and given its expiry in **one** Lua script:

```lua
local current = redis.call('INCR', KEYS[1])
if current == 1 then
  redis.call('PEXPIRE', KEYS[1], ARGV[1])
end
return current
```

That matters in a cluster: two instances incrementing at the same moment cannot leave a counter without an expiry, and
the read-modify-write never races. The ban itself is a plain `SET … PX`, so a second site writing the same ban is
harmless. `Unban(…)` deletes both keys.

Addresses are normalised before they become part of a key: an IPv4-mapped IPv6 address (`::ffff:203.0.113.7`) uses the
IPv4 key, so a client cannot dodge a ban by changing address family.

## One ban, two sites: the timeline

| Time | Site A | Site B | Redis |
| --- | --- | --- | --- |
| T+0 | scanner hits `/wp-admin`, blocked with `UserAgent` | — | `hits:{ip}` = 1 |
| T+30s | nine more hits | — | `hits:{ip}` = 10, then `ban:{ip}` (1 hour), hits deleted |
| T+31s | next request: `403`, reason `AutoBan` | next request: **`403`, reason `AutoBan`** | `ban:{ip}` exists |
| T+1h | ban expires by TTL | ban expires by TTL | both keys gone |

Site B never analysed the request: it read the decision site A already made. If site B has `UseHtmlPageForBrowsers`
enabled, its browser clients get the page while API calls still get the status code — the response shape stays a
per-site decision, only the ban is shared.

## Options — `RedisBanStoreOptions`

Section `SafeWebCore:RequestBlocking:Redis`.

| Option | Default | Meaning |
| --- | --- | --- |
| `KeyPrefix` | `safewebcore:blocking:` | The key space shared by every site. Must not be empty. |
| `LocalCacheDuration` | `00:00:02` | How long a decision is cached in this process. `00:00:00` reads Redis per request. Maximum five minutes. |
| `Database` | `null` | Redis database index; `null` uses the connection's default database. |
| `MaxCachedAddresses` | `10000` | Bound of the local cache. At the cap, expired entries are pruned; new decisions are not cached rather than growing without limit. |
| `FailOpen` | `true` | Whether a Redis failure allows traffic (`true`) or surfaces (`false`). |

```json
{
  "SafeWebCore": {
    "RequestBlocking": {
      "Redis": {
        "KeyPrefix": "safewebcore:blocking:",
        "LocalCacheDuration": "00:00:02",
        "Database": 0,
        "FailOpen": true
      }
    }
  }
}
```

Validation runs at startup: an empty prefix (which would write bare keys into your database), a cache window outside
0–5 minutes, a negative database index or a cache size below one stops the application instead of being discovered
during an incident.

## The local cache, and what it costs

`IsBanned` is called for every request while the auto-ban is enabled. Going to Redis each time would add a round trip to
the hot path, so the store caches each decision for `LocalCacheDuration` — two seconds by default.

| `LocalCacheDuration` | Redis calls | Cross-site propagation |
| --- | --- | --- |
| `00:00:00` | one per request | immediate |
| `00:00:02` (default) | one per address per two seconds | within two seconds |
| `00:00:30` | one per address per 30 seconds | within 30 seconds |

Two seconds is the balance this chapter recommends: a brute-force or scanner run produces far more than one request per
two seconds, so the cache removes almost all Redis traffic while an attacker still hits the shared ban within the first
seconds. Sites with little traffic and a latency budget can set it to zero; sites that must never block on Redis can
raise it. Writes are never cached: `Ban`, a threshold hit and `Unban` update the shared state **and** the local entry
immediately, so an operator who releases an address does not wait for the cache.

## When Redis is unavailable

Redis is an availability dependency the moment it holds the ban list, so the store has an explicit policy:

| `FailOpen` | Behaviour on a Redis timeout or connection failure |
| --- | --- |
| `true` (default) | The decision is "not banned", the request continues, and one `Warning` (EventId 5001) is logged per 30 seconds. Your site keeps serving; you lose the shared ban until Redis returns. |
| `false` | The failure surfaces (`RedisTimeoutException` / `RedisConnectionException`), the request fails, and the shared ban stays authoritative. Choose this only when failing closed is the lesser risk. |

Only Redis failures are isolated: `RedisException`, `TimeoutException` and `ObjectDisposedException`. Any other
exception is a bug in the store or the backend and always surfaces — the policy is not a blanket `catch`.

## Production notes

- **One namespace per environment.** `safewebcore:blocking:` in production and `safewebcore:blocking:staging:` in
  staging. Sharing a prefix across environments means a staging test bans production visitors.
- **One connection per process.** `IConnectionMultiplexer` is thread-safe and pools connections; register it once and
  let the cache, session and blocking code share it.
- **Managed Redis, Sentinel, cluster.** Pass the provider's connection string with `ssl=true` and
  `abortConnect=false`; the latter lets the application start before Redis is reachable, which is what a rolling deploy
  needs. The store uses a single database index, and the keys of one address land on one shard in a Redis Cluster, so no
  cross-slot operations are involved.
- **Memory is small and bounded.** Two keys per attacking address, each with a TTL: a 100,000-address scan leaves a few
  megabytes that disappear as the TTLs expire. Nothing needs a manual clean-up.
- **Latency.** One `EXISTS` (or `INCR` on a hit) per address per cache window, on an in-memory database — typically well
  under a millisecond inside the same network. Measure it like any other dependency.
- **The fraud bridge composes with it.** `SafeWebCore.FraudDetection.RequestBlocking` calls `IIpBanStore.Ban`, so a
  fraud verdict on site A is a ban on site B with no extra configuration.

## Operating it

```bash
# Who is banned right now (cluster-wide)?
redis-cli --scan --pattern 'safewebcore:blocking:ban:*' | head -20

# How long does one address still have?
redis-cli TTL 'safewebcore:blocking:ban:203.0.113.7'

# Release one address without waiting for the TTL
redis-cli DEL 'safewebcore:blocking:ban:203.0.113.7'
```

The same operations exist in code through `IIpBanStore.Unban(ipAddress)`, which is what an admin endpoint or a support
runbook calls. A ban written by the fraud bridge and a ban written by the auto-ban are indistinguishable in Redis, which
is intentional: operators release an address, not a feature.

## When not to use this package

- **One instance, one site.** `InMemoryIpBanStore` is faster (no network) and needs no infrastructure.
- **No Redis in the stack.** Adding Redis only for bans means adding a stateful dependency to your availability budget;
  an edge WAF with its own ban list may be the better answer.
- **You need geographic distribution with local writes.** Redis replication is asynchronous; a ban written in eu-west
  may take a moment to reach us-east. For most attack traffic that is fine, but do not build a hard consistency
  guarantee on it.

**A default is a promise.** The defaults in this chapter — the prefix, the two-second cache, fail-open — are part of the
compatibility contract described in Chapter 18. Changing them is a breaking change, not a tuning decision.
