# SafeWebCore.RequestBlocking.Redis

Redis `IIpBanStore` for `SafeWebCore.RequestBlocking`.

**Current version:** 1.0.0

The default ban store lives in one process. Behind a load balancer, or across several sites, that means every
instance and every site has to learn about an attacker on its own. This package puts the store in Redis instead: one
shared key space, so **a ban issued on site A rejects the same address on site B**, and the auto-ban hit counter is
shared too.

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o => o.AllowOnlyNetherlands());
builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6379,abortConnect=false");

app.UseSafeWebCoreRequestBlocking();
```

---

## What it changes

- 🔗 **One decision for the whole cluster** — `RedisIpBanStore` implements `IIpBanStore`; every instance and every
  site reads and writes the same keys.
- ⚡ **Immediate cross-site detection** — a ban written by site A is visible to site B on its next (uncached) read.
  The attacker does not get a fresh, unguarded site.
- 📈 **A shared auto-ban counter** — noise against site A counts towards the threshold on site B, because
  `RecordSuspiciousHit` increments the same key.
- 🧠 **A short local cache** (2 seconds by default) so the per-request path does not call Redis every time.
- 🛟 **Fail-open by default** — an unreachable Redis never takes your site down; a throttled warning (EventId 5001)
  tells you it happened. `FailOpen = false` lets the failure surface instead.
- ✅ **Fail-fast validation** — an empty key prefix, a cache window over five minutes or a negative database index
  stops at startup.

---

## Install

```bash
dotnet add package SafeWebCore.RequestBlocking.Redis
```

Targets `net10.0` and `net11.0`.

---

## Registration

```csharp
// 1. You already have a ConnectionMultiplexer in DI (recommended: share it with your cache/session code)
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));
builder.Services.AddSafeWebCoreRequestBlockingRedisStore(o => o.KeyPrefix = "safewebcore:blocking:");

// 2. Or let the package own the connection (opened lazily on first use)
builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6379,abortConnect=false");

// 3. Or bind the store options from configuration
builder.Services.AddSafeWebCoreRequestBlockingRedisStore(builder.Configuration);
```

The registration removes whatever `IIpBanStore` was registered before, so the order relative to
`AddSafeWebCoreRequestBlocking` does not matter.

---

## The cross-site scenario

Two sites, one Redis, the same key prefix:

```csharp
// Site A (www.example.nl) and site B (shop.example.nl) — identical blocking configuration
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyNetherlands();
    o.AutoBan.Enabled = true;
    o.AutoBan.Threshold = 10;
    o.AutoBan.BanDuration = TimeSpan.FromHours(1);
});
builder.Services.AddSafeWebCoreRequestBlockingRedisStore(o => o.KeyPrefix = "safewebcore:blocking:");
```

| Time | Site A | Site B | Redis |
|------|--------|--------|-------|
| T+0 | scanner hits `/wp-admin`, blocked | — | `hits:{ip}` = 1 |
| T+30s | scanner keeps going | — | `hits:{ip}` = 10 → `ban:{ip}` (1 hour), hits deleted |
| T+31s | next request: `403`, reason `AutoBan` | next request: **`403`, reason `AutoBan`** | `ban:{ip}` exists |
| T+1h | ban expires | ban expires | key gone (Redis TTL) |

Site B did no detection of its own; it read the decision site A made. The shared key space is the entire feature.

> **Same prefix, same database.** If site A uses `safewebcore:blocking:` and site B uses `site-b:`, they do not share
> anything. Use one prefix per environment (production/staging) and the same Redis database (`Database`) everywhere.

---

## Keys

| Key | Written by | TTL | Purpose |
|-----|------------|-----|---------|
| `{prefix}ban:{ip}` | `Ban`, auto-ban threshold, the fraud bridge | `BanDuration` | The shared decision the middleware reads |
| `{prefix}hits:{ip}` | `RecordSuspiciousHit` | `AutoBan.Window` | The shared counter that triggers the ban |

Both use `INCR` + `PEXPIRE` in one Lua script for the counter and a plain `SET … PX` for the ban, so two instances
incrementing at the same moment cannot create a counter without an expiry. Addresses are normalised (an IPv4-mapped
IPv6 address uses the IPv4 key), so the same client cannot dodge a ban by changing address family.

Handy operations:

```bash
redis-cli --scan --pattern 'safewebcore:blocking:ban:*' | head
redis-cli TTL safewebcore:blocking:ban:203.0.113.7
redis-cli DEL safewebcore:blocking:ban:203.0.113.7     # release one address
```

---

## Options — `RedisBanStoreOptions`

Section `SafeWebCore:RequestBlocking:Redis`.

| Option | Default | Meaning |
|--------|---------|---------|
| `KeyPrefix` | `safewebcore:blocking:` | Key space shared by every site in the cluster |
| `LocalCacheDuration` | `00:00:02` | How long a decision is cached in-process; `00:00:00` reads Redis per request |
| `Database` | `null` | Redis database index; `null` uses the connection default |
| `MaxCachedAddresses` | `10000` | Bound of the local cache (fails open, never grows without limit) |
| `FailOpen` | `true` | `true`: an unreachable Redis allows traffic and logs a throttled warning. `false`: the failure surfaces |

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

### Cache versus consistency

A ban on another site becomes visible within `LocalCacheDuration`. With a two-second window the propagation delay is
negligible for brute-force and scanner traffic, and site B answers most requests without a Redis round trip. Set it to
zero when every request must see the latest decision — for example on a low-traffic admin site where latency does not
matter.

---

## Production notes

- **Availability of Redis is availability of the ban list.** Keep `FailOpen = true` (the default) unless you accept
  failing requests while Redis is down; the store isolates Redis timeouts and connection failures, logs one warning per
  30 seconds and keeps serving.
- **Use the same connection everywhere.** Share one `IConnectionMultiplexer` per process (it is thread-safe and pools
  connections); the package registers it as a singleton when you pass a configuration string.
- **Managed Redis, Sentinel or a cluster**: pass the provider's connection string (`ssl=true`, `abortConnect=false`,
  `connectTimeout=…`). `abortConnect=false` lets the application start before Redis is reachable, which is what you want
  in a rolling deploy.
- **Choose a namespace per environment.** `safewebcore:blocking:` in production, `safewebcore:blocking:staging:` in
  staging — never share keys between environments, or a staging test bans production visitors.
- **Memory is tiny.** Two small keys per attacking address, each with a TTL, so a scan of 100,000 addresses leaves at
  most a few MB until the TTLs expire.
- **The fraud bridge uses the same store.** `SafeWebCore.FraudDetection.RequestBlocking` calls `Ban`, so a fraud verdict
  on site A is a ban on site B as well — the two features compose without extra configuration.

---

## See also

- [`SafeWebCore.RequestBlocking`](../SafeWebCore.RequestBlocking/README.md) — the rules, the response shapes and the
  auto-ban.
- [`docs/recipes/block-attackers.md`](../../docs/recipes/block-attackers.md) — the incident playbook.
- Manual chapter 22 — request blocking, including this store.
