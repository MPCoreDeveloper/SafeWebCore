using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Shared syntax helpers used by the SafeWebCore analyzers.
/// </summary>
internal static class SyntaxHelpers
{
    /// <summary>
    /// Returns the member name being assigned, supporting both the bare identifier form used inside
    /// object and <c>with</c> initializers (<c>Property = value</c>) and the member-access form
    /// (<c>instance.Property = value</c>).
    /// </summary>
    /// <param name="left">The left-hand side of an assignment expression.</param>
    /// <returns>The assigned member name, or an empty string when it cannot be determined.</returns>
    internal static string GetAssignedMemberName(ExpressionSyntax left) =>
        left switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            _ => string.Empty
        };
}
