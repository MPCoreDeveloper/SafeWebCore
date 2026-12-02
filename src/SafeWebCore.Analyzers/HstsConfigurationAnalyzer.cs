using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Analyzer that warns when <c>HstsValue</c> sets a <c>max-age</c> below the recommended minimum of
/// one year (31536000 seconds), which fails the HSTS preload requirement and weakens
/// protocol-downgrade protection.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HstsConfigurationAnalyzer : DiagnosticAnalyzer
{
    private const string HstsValueProperty = "HstsValue";
    private const string MaxAgeToken = "max-age=";
    private const int MinimumRecommendedMaxAgeSeconds = 31_536_000;

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.HstsMaxAgeTooShort);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        // A single registration covers assignment, object-initializer and 'with'-initializer forms:
        // every "HstsValue = ..." is a SimpleAssignmentExpression node.
        context.RegisterSyntaxNodeAction(AnalyzeAssignment, SyntaxKind.SimpleAssignmentExpression);
    }

    private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (!string.Equals(
                SyntaxHelpers.GetAssignedMemberName(assignment.Left),
                HstsValueProperty,
                StringComparison.Ordinal))
        {
            return;
        }

        if (assignment.Right is not LiteralExpressionSyntax literal ||
            !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return;
        }

        if (!TryGetMaxAgeSeconds(literal.Token.ValueText, out var seconds) ||
            seconds >= MinimumRecommendedMaxAgeSeconds)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.HstsMaxAgeTooShort,
            assignment.GetLocation(),
            seconds));
    }

    private static bool TryGetMaxAgeSeconds(string value, out int seconds)
    {
        seconds = 0;

        var index = value.IndexOf(MaxAgeToken, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return false;

        var start = index + MaxAgeToken.Length;
        while (start < value.Length && char.IsWhiteSpace(value[start]))
            start++;

        var end = start;
        while (end < value.Length && char.IsDigit(value[end]))
            end++;

        if (end == start)
            return false;

        return int.TryParse(
            value.Substring(start, end - start),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out seconds);
    }
}
