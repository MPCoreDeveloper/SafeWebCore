namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Case-insensitive wildcard matching for blocked path patterns, allocation-free on the hot path.
/// </summary>
/// <remarks>
/// <c>*</c> matches any sequence of characters (including <c>/</c>) and <c>?</c> matches exactly one
/// character, so <c>/wp-admin*</c>, <c>*.php</c> and <c>/admin/?.php</c> behave as expected.
/// </remarks>
internal static class WildcardMatcher
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="value"/> matches <paramref name="pattern"/>.
    /// </summary>
    /// <param name="value">The request path.</param>
    /// <param name="pattern">The configured pattern.</param>
    /// <returns><see langword="true"/> when the path matches.</returns>
    public static bool IsMatch(string? value, string pattern)
    {
        if (value is null)
        {
            return false;
        }

        if (pattern.Length == 0)
        {
            return value.Length == 0;
        }

        if (pattern.IndexOf('*') < 0 && pattern.IndexOf('?') < 0)
        {
            return string.Equals(value, pattern, StringComparison.OrdinalIgnoreCase);
        }

        int valueIndex = 0, patternIndex = 0, starIndex = -1, starValueIndex = 0;

        while (valueIndex < value.Length)
        {
            if (patternIndex < pattern.Length
                && (pattern[patternIndex] == '?'
                    || char.ToLowerInvariant(pattern[patternIndex]) == char.ToLowerInvariant(value[valueIndex])))
            {
                valueIndex++;
                patternIndex++;
            }
            else if (patternIndex < pattern.Length && pattern[patternIndex] == '*')
            {
                starIndex = patternIndex++;
                starValueIndex = valueIndex;
            }
            else if (starIndex >= 0)
            {
                patternIndex = starIndex + 1;
                valueIndex = ++starValueIndex;
            }
            else
            {
                return false;
            }
        }

        while (patternIndex < pattern.Length && pattern[patternIndex] == '*')
        {
            patternIndex++;
        }

        return patternIndex == pattern.Length;
    }
}
