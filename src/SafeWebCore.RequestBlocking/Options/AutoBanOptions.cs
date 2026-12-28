namespace SafeWebCore.RequestBlocking.Options;

/// <summary>
/// Auto-ban settings: after a number of blocked (or otherwise suspicious) requests within a window,
/// the client address itself is banned for a while, so a scanner costs one dictionary lookup per request
/// instead of a full rule evaluation.
/// </summary>
/// <remarks>
/// Disabled by default. Enable with <c>o.AutoBan.Enabled = true;</c> and tune the threshold for your traffic.
/// </remarks>
public sealed class AutoBanOptions
{
    /// <summary>
    /// Enables the auto-ban. Default: <see langword="false"/>.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Number of suspicious requests within <see cref="Window"/> that triggers a ban. Default: <c>10</c>.
    /// </summary>
    public int Threshold { get; set; } = 10;

    /// <summary>
    /// Sliding window in which suspicious requests are counted. Default: five minutes.
    /// </summary>
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How long a banned address stays blocked. Default: 30 minutes.
    /// </summary>
    public TimeSpan BanDuration { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// When <see langword="true"/>, every blocked request counts as a hit for the auto-ban. Default: <see langword="true"/>.
    /// </summary>
    public bool CountBlockedRequests { get; set; } = true;

    /// <summary>
    /// When <see langword="true"/>, responses in <see cref="SuspiciousStatusCodes"/> also count as a hit, so a
    /// scanner that only produces 404s is banned as well. Default: <see langword="false"/>.
    /// </summary>
    public bool CountSuspiciousStatusCodes { get; set; }

    /// <summary>
    /// Response status codes that count as suspicious when <see cref="CountSuspiciousStatusCodes"/> is enabled.
    /// Default: 401, 403 and 404.
    /// </summary>
    public List<int> SuspiciousStatusCodes { get; set; } =
    [
        Microsoft.AspNetCore.Http.StatusCodes.Status401Unauthorized,
        Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden,
        Microsoft.AspNetCore.Http.StatusCodes.Status404NotFound
    ];
}
