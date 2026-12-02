using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Minimal in-memory harness that compiles a source snippet and runs a single
/// <see cref="DiagnosticAnalyzer"/> over it. It deliberately does not use the
/// Microsoft.CodeAnalysis.Testing packages, which bind to xUnit 2.x and do not fit this
/// repository's xUnit v3 / Microsoft.Testing.Platform setup.
/// </summary>
internal static class AnalyzerTestHost
{
    private static readonly ImmutableArray<MetadataReference> References = BuildReferences();

    /// <summary>
    /// Compiles <paramref name="source"/> and returns the diagnostics the supplied
    /// <paramref name="analyzer"/> reports for it.
    /// </summary>
    public static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        CancellationToken cancellationToken)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken);

        var compilation = CSharpCompilation.Create(
            assemblyName: "SafeWebCore.AnalyzerTestAssembly",
            syntaxTrees: [syntaxTree],
            references: References,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var withAnalyzers = compilation.WithAnalyzers(ImmutableArray.Create(analyzer));
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken);
    }

    private static ImmutableArray<MetadataReference> BuildReferences()
    {
        // The trusted-platform-assembly list gives every framework reference the snippets may need
        // (System.Runtime, System.Collections, netstandard, ...) without naming each one.
        var trustedAssemblies = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES");
        if (string.IsNullOrEmpty(trustedAssemblies))
            return [];

        var builder = ImmutableArray.CreateBuilder<MetadataReference>();
        foreach (var path in trustedAssemblies.Split(Path.PathSeparator))
        {
            if (path.Length == 0)
                continue;

            builder.Add(MetadataReference.CreateFromFile(path));
        }

        return builder.ToImmutable();
    }
}
