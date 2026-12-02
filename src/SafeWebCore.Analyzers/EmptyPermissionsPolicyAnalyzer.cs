using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Analyzer that warns when <c>PermissionsPolicyValue</c> is assigned an empty or whitespace string: the
/// header is still emitted, but it denies no browser feature.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EmptyPermissionsPolicyAnalyzer : DiagnosticAnalyzer
{
    private const string PermissionsPolicyValueProperty = "PermissionsPolicyValue";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.EmptyPermissionsPolicy);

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
                PermissionsPolicyValueProperty,
                StringComparison.Ordinal))
        {
            return;
        }

        if (assignment.Right is not LiteralExpressionSyntax literal ||
            !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(literal.Token.ValueText))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.EmptyPermissionsPolicy,
            assignment.GetLocation()));
    }
}
