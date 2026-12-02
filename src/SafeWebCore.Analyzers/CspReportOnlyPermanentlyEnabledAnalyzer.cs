using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Analyzer that warns when <c>UseCspReportOnly = true</c> is set.
/// This is common during rollout but frequently left on permanently.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CspReportOnlyPermanentlyEnabledAnalyzer : DiagnosticAnalyzer
{
    private const string PropertyName = "UseCspReportOnly";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.CspReportOnlyPermanentlyEnabled);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        // A single registration covers assignments, object initializers and 'with' initializers:
        // every "UseCspReportOnly = true" is a SimpleAssignmentExpression node (identifier or
        // member-access form), so this catches both "options.UseCspReportOnly = true" and
        // "new NetSecureHeadersOptions { UseCspReportOnly = true }".
        context.RegisterSyntaxNodeAction(AnalyzeAssignment, SyntaxKind.SimpleAssignmentExpression);
    }

    private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (!string.Equals(
                SyntaxHelpers.GetAssignedMemberName(assignment.Left),
                PropertyName,
                StringComparison.Ordinal))
        {
            return;
        }

        if (assignment.Right is not LiteralExpressionSyntax literal ||
            !literal.IsKind(SyntaxKind.TrueLiteralExpression))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.CspReportOnlyPermanentlyEnabled,
            assignment.GetLocation()));
    }
}
