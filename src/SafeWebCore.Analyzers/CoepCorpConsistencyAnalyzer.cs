using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Analyzer that warns when <c>Cross-Origin-Embedder-Policy</c> requires CORP while
/// <c>Cross-Origin-Resource-Policy</c> is explicitly disabled or cleared: every cross-origin subresource
/// that does not send a CORP header will then be blocked.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CoepCorpConsistencyAnalyzer : DiagnosticAnalyzer
{
    private const string CoepValueProperty = "CoepValue";
    private const string CorpEnabledProperty = "EnableCorp";
    private const string CorpValueProperty = "CorpValue";
    private const string RequireCorpToken = "require-corp";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.CoepRequiresCorp);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            // Thread-safe collection because EnableConcurrentExecution is on.
            var coepLocations = new ConcurrentBag<Location>();
            int corpDisabled = 0;
            int corpReEnabled = 0;
            int corpValueCleared = 0;

            compilationContext.RegisterSyntaxNodeAction(syntaxContext =>
            {
                var assignment = (AssignmentExpressionSyntax)syntaxContext.Node;
                if (assignment.Right is not LiteralExpressionSyntax literal)
                {
                    return;
                }

                var memberName = SyntaxHelpers.GetAssignedMemberName(assignment.Left);

                if (string.Equals(memberName, CoepValueProperty, StringComparison.Ordinal))
                {
                    if (literal.IsKind(SyntaxKind.StringLiteralExpression)
                        && literal.Token.ValueText.Contains(RequireCorpToken, StringComparison.OrdinalIgnoreCase))
                    {
                        coepLocations.Add(assignment.GetLocation());
                    }

                    return;
                }

                if (string.Equals(memberName, CorpValueProperty, StringComparison.Ordinal))
                {
                    if (literal.IsKind(SyntaxKind.StringLiteralExpression)
                        && string.IsNullOrWhiteSpace(literal.Token.ValueText))
                    {
                        Interlocked.Exchange(ref corpValueCleared, 1);
                    }

                    return;
                }

                var isBooleanLiteral = literal.IsKind(SyntaxKind.TrueLiteralExpression)
                    || literal.IsKind(SyntaxKind.FalseLiteralExpression);

                if (!string.Equals(memberName, CorpEnabledProperty, StringComparison.Ordinal) || !isBooleanLiteral)
                {
                    return;
                }

                if (literal.IsKind(SyntaxKind.TrueLiteralExpression))
                {
                    Interlocked.Exchange(ref corpReEnabled, 1);
                }
                else
                {
                    Interlocked.Exchange(ref corpDisabled, 1);
                }
            }, SyntaxKind.SimpleAssignmentExpression);

            compilationContext.RegisterCompilationEndAction(endContext =>
            {
                if (coepLocations.IsEmpty)
                {
                    return;
                }

                var disabledAndNotReEnabled = corpDisabled == 1 && corpReEnabled == 0;
                if (!disabledAndNotReEnabled && corpValueCleared == 0)
                {
                    return;
                }

                foreach (var location in coepLocations)
                {
                    endContext.ReportDiagnostic(
                        Diagnostic.Create(DiagnosticDescriptors.CoepRequiresCorp, location));
                }
            });
        });
    }
}
