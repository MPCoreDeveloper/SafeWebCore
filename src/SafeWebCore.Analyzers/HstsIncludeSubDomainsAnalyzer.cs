using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Analyzer that warns when <c>HstsValue</c> sets a <c>max-age</c> but omits the <c>includeSubDomains</c>
/// directive, which leaves every subdomain unprotected and fails the HSTS preload requirement.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HstsIncludeSubDomainsAnalyzer : DiagnosticAnalyzer
{
    private const string HstsValueProperty = "HstsValue";
    private const string MaxAgeToken = "max-age=";
    private const string IncludeSubDomainsToken = "includeSubDomains";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.HstsWithoutIncludeSubDomains);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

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

        var value = literal.Token.ValueText;
        if (!value.Contains(MaxAgeToken, StringComparison.OrdinalIgnoreCase) ||
            value.Contains(IncludeSubDomainsToken, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.HstsWithoutIncludeSubDomains,
            assignment.GetLocation()));
    }
}
