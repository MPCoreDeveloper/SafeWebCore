using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Analyzer that warns when <c>Cross-Origin-Opener-Policy</c> is explicitly set to the permissive
/// <c>unsafe-none</c>, both through the <c>CoopValue</c> options property and the fluent
/// <c>CoopUnsafeNone()</c> builder call.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CoopUnsafeNoneAnalyzer : DiagnosticAnalyzer
{
    private const string CoopValueProperty = "CoopValue";
    private const string CoopUnsafeNoneMethod = "CoopUnsafeNone";
    private const string UnsafeNoneValue = "unsafe-none";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.CoopUnsafeNone);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(AnalyzeAssignment, SyntaxKind.SimpleAssignmentExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (!string.Equals(
                SyntaxHelpers.GetAssignedMemberName(assignment.Left),
                CoopValueProperty,
                StringComparison.Ordinal))
        {
            return;
        }

        if (assignment.Right is not LiteralExpressionSyntax literal ||
            !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return;
        }

        if (!string.Equals(literal.Token.ValueText.Trim(), UnsafeNoneValue, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.CoopUnsafeNone,
            assignment.GetLocation()));
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess ||
            !string.Equals(memberAccess.Name.Identifier.ValueText, CoopUnsafeNoneMethod, StringComparison.Ordinal))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.CoopUnsafeNone,
            invocation.GetLocation()));
    }
}
