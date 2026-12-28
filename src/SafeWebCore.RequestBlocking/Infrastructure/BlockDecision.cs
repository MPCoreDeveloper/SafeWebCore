using SafeWebCore.RequestBlocking.Models;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// The outcome of evaluating the blocking rules for one request.
/// </summary>
internal readonly struct BlockDecision
{
    private BlockDecision(BlockReason reason) => Reason = reason;

    /// <summary>Why the request was blocked, or <see cref="BlockReason.None"/>.</summary>
    public BlockReason Reason { get; }

    /// <summary><see langword="true"/> when the request must be rejected.</summary>
    public bool IsBlocked => Reason != BlockReason.None;

    /// <summary>A decision that lets the request through.</summary>
    public static BlockDecision Allow => default;

    /// <summary>Creates a blocking decision.</summary>
    /// <param name="reason">The reason to report.</param>
    /// <returns>The decision.</returns>
    public static BlockDecision Block(BlockReason reason) => new(reason);
}
