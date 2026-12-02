using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Analyzer that warns when CSP <c>object-src</c> is set to a permissive value instead of
/// <c>'none'</c>. Covers both the options property (<c>ObjectSrc</c>) and the fluent
/// <c>.ObjectSrc(...)</c> builder call.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CspObjectSrcAnalyzer : DiagnosticAnalyzer
{
    private const string ObjectSrcMember = "ObjectSrc";
    private const string NoneSource = "'none'";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.CspObjectSrcNotNone);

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
                ObjectSrcMember,
                StringComparison.Ordinal))
        {
            return;
        }

        if (assignment.Right is LiteralExpressionSyntax literal &&
            literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            ReportIfPermissive(context, literal.Token.ValueText, assignment.GetLocation());
        }
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess ||
            !string.Equals(memberAccess.Name.Identifier.ValueText, ObjectSrcMember, StringComparison.Ordinal))
        {
            return;
        }

        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count != 1 ||
            arguments[0].Expression is not LiteralExpressionSyntax literal ||
            !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return;
        }

        ReportIfPermissive(context, literal.Token.ValueText, invocation.GetLocation());
    }

    private static void ReportIfPermissive(SyntaxNodeAnalysisContext context, string value, Location location)
    {
        if (string.IsNullOrWhiteSpace(value))
            return; // empty inherits/omits the directive, which is not a permissive override

        if (string.Equals(value.Trim(), NoneSource, StringComparison.Ordinal))
            return;

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.CspObjectSrcNotNone, location));
    }
}
