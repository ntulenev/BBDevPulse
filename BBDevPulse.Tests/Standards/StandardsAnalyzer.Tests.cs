using System.Collections.Immutable;

using BBDevPulse.Analyzers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BBDevPulse.Tests.Standards;

public sealed class StandardsAnalyzerTests
{
    [Theory]
    [InlineData("internal class Missing { }", "BBD001")]
    [InlineData("internal struct Missing { }", "BBD001")]
    [InlineData("internal enum Missing { Value }", "BBD001")]
    [InlineData("internal delegate void Missing();", "BBD001")]
    [InlineData("internal class Container { private class Missing { } }", "BBD001")]
    [InlineData("internal class Container { public void Missing() { } }", "BBD001")]
    [InlineData("internal class Container { public Container() { } }", "BBD001")]
    [InlineData("/// <summary> </summary>\ninternal class Empty { }", "BBD001")]
    [InlineData("/// <inheritdoc />\ninternal class Empty { }", "BBD001")]
    [InlineData("/// <summary>A range.</summary>\ninternal record Range(int Count);", "BBD002")]
    [InlineData("""
        internal class Container
        {
            /// <summary>Accepts a count.</summary>
            /// <param name="count"> </param>
            public void Accept(int count) { }
        }
        """, "BBD002")]
    [InlineData("""
        internal class Container
        {
            /// <summary>Accepts a count.</summary>
            /// <param name="wrong">Count to accept.</param>
            public void Accept(int count) { }
        }
        """, "BBD002")]
    [InlineData("""
        internal class Container
        {
            /// <summary>Accepts a count.</summary>
            /// <param name="count">Count to accept.</param>
            /// <param name="count">Duplicate count.</param>
            public void Accept(int count) { }
        }
        """, "BBD002")]
    [InlineData("""
        internal class Container
        {
        /// <summary>Misaligned documentation.</summary>
            public void Run() { }
        }
        """, "BBD003")]
    [InlineData("""
        /// <summary>Text starts on the opening line
        /// and continues on another line.</summary>
        internal class Container { }
        """, "BBD003")]
    [InlineData("""
        /// <summary>
        /// An intentionally long comment exceeds the configured documentation line limit and must be wrapped.
        /// </summary>
        internal class Container { }
        """, "BBD003")]
    [InlineData("""
        internal class Consumer
        {
            public Consumer(Microsoft.Extensions.Configuration.IConfiguration source) { }
        }
        """, "BBD004")]
    [InlineData("""
        internal class Consumer
        {
            private string? Read() => System.Environment.GetEnvironmentVariable("SETTING");
        }
        """, "BBD004")]
    [InlineData("""
        internal class Container
        {
            private int _count;
            public void Run() { }
        }
        """, "BBD006")]
    [InlineData("internal class Container { private int Limit() => 42; }", "BBD007")]
    [InlineData("internal class Container { private char Separator() => ';'; }", "BBD007")]
    [InlineData("""
        internal class Container
        {
            private System.Uri Endpoint() => new("https://example.test/");
        }
        """, "BBD007")]
    public async Task RejectsViolations(string source, string diagnosticId)
    {
        var diagnostics = await AnalyzeAsync(source);
        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == diagnosticId);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "AD0001");
    }

    [Fact]
    public async Task AcceptsDocumentedTypesMethodsRecordsAndInheritedContracts()
    {
        const string source = """
            /// <summary>Counts accepted values.</summary>
            internal interface ICounter
            {
                /// <summary>Accepts a count.</summary>
                /// <param name="count">Number of values to accept.</param>
                void Accept(int count);
            }
            /// <summary>Tracks values accepted by a caller.</summary>
            internal sealed class Counter : ICounter
            {
                /// <inheritdoc />
                public void Accept(int count) { }
                /// <summary>
                /// Initializes the counter with an explicitly supplied count.
                /// </summary>
                /// <param name="count">Initial count.</param>
                public Counter(int count) { }
            }
            /// <summary>A named range boundary.</summary>
            /// <param name="Count">Number of values in the range.</param>
            internal record Range(int Count);
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ExemptsTestsFromDocumentationButStillChecksFieldOrder()
    {
        const string source = """
            internal class Example
            {
                private int _count;
                public void Check(int count) { }
            }
            """;
        var diagnostics = await AnalyzeAsync(source, isTestProject: true);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id is
            "BBD001" or "BBD002" or "BBD003");
        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "BBD006");
    }

    [Fact]
    public async Task AllowsConfigurationAtTopLevelAndInDiRegistration()
    {
        const string source = """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            var builder = new ConfigurationBuilder();
            builder.Build();
            internal static class Registration
            {
                internal static IServiceCollection AddFeature(
                    this IServiceCollection services, IConfiguration configuration)
                {
                    _ = configuration.GetSection("Feature");
                    return services;
                }
            }
            """;
        var diagnostics = await AnalyzeAsync(source, outputKind: OutputKind.ConsoleApplication);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "BBD004");
    }

    [Theory]
    [InlineData("ILogger? logger = null", "", "")]
    [InlineData("ILogger logger", "_logger = logger;", "")]
    [InlineData("ILogger logger", "_logger = logger; ArgumentNullException.ThrowIfNull(logger);", "")]
    [InlineData("ILogger logger", "if (logger != null) { _logger = logger; }", "")]
    [InlineData("ILogger logger", "StartWork(); ArgumentNullException.ThrowIfNull(logger);", "private void StartWork() { }")]
    public async Task RejectsNullableOptionalUnguardedAndLateLoggerValidation(
        string parameter, string body, string members)
    {
        var source = $$"""
            using System;
            using Microsoft.Extensions.Logging;
            internal class Consumer
            {
                public Consumer({{parameter}}) { {{body}} }
                {{members}}
                private readonly ILogger? _logger;
            }
            """;
        Assert.Contains(await AnalyzeAsync(source), diagnostic => diagnostic.Id == "BBD005");
    }

    [Fact]
    public async Task AcceptsLoggerGuardAndDelegationToValidatingConstructor()
    {
        const string source = """
            using System;
            using Microsoft.Extensions.Logging;
            internal class Consumer
            {
                public Consumer(ILogger logger) : this(logger, true) { }
                public Consumer(ILogger logger, bool enabled)
                {
                    ArgumentNullException.ThrowIfNull(logger);
                    _logger = logger;
                }
                private readonly ILogger _logger;
            }
            """;
        Assert.DoesNotContain(await AnalyzeAsync(source), diagnostic =>
            diagnostic.Id is "BBD005" or "AD0001");
    }

    [Theory]
    [InlineData("NullLogger.Instance")]
    [InlineData("NullLogger<Consumer>.Instance")]
    [InlineData("NullLoggerFactory.Instance.CreateLogger(\"test\")")]
    public async Task RejectsNullLoggerSubstitutesIncludingInTests(string logger)
    {
        var source = $$"""
            using Microsoft.Extensions.Logging;
            using Microsoft.Extensions.Logging.Abstractions;
            internal class Consumer
            {
                private ILogger Create() => {{logger}};
            }
            """;
        Assert.Contains(await AnalyzeAsync(source, isTestProject: true), diagnostic =>
            diagnostic.Id == "BBD005");
    }

    [Theory]
    [InlineData("provider.GetRequiredService<ILogger<Consumer>>()", false)]
    [InlineData("provider.GetService<ILogger<Consumer>>()!", true)]
    [InlineData("new LoggerFactory().CreateLogger<Consumer>()", true)]
    public async Task RequiresDiLoggerResolutionAtManualComposition(
        string logger, bool rejected)
    {
        var source = $$"""
            using System;
            using Microsoft.Extensions.Logging;
            using Microsoft.Extensions.DependencyInjection;
            internal class Consumer
            {
                public Consumer(ILogger<Consumer> logger)
                {
                    ArgumentNullException.ThrowIfNull(logger);
                }
            }
            internal static class Factory
            {
                internal static Consumer Create(IServiceProvider provider) =>
                    new({{logger}});
            }
            """;
        var diagnostics = await AnalyzeAsync(source);
        Assert.Equal(rejected, diagnostics.Any(diagnostic => diagnostic.Id == "BBD005"));
    }

    [Fact]
    public async Task DoesNotCrashOnArrayGenericOrUnresolvedParameters()
    {
        const string source = """
            internal class Example<T>
            {
                public void Accept(string[] values, T value, UnknownType missing) { }
            }
            """;
        Assert.DoesNotContain(await AnalyzeAsync(source), diagnostic =>
            diagnostic.Id == "AD0001");
    }

    [Fact]
    public async Task IgnoresGeneratedCode()
    {
        var diagnostics = await AnalyzeAsync(
            "// <auto-generated/>\ninternal class Generated { public void Run(int x) { } }");
        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task AcceptsNamedLiteralValuesAndReadableTestInputs()
    {
        const string source = """
            /// <summary>Provides a named retry limit.</summary>
            internal class Example
            {
                private int Limit()
                {
                    const int retries = 42;
                    var backwardsOffset = -30;
                    return retries + backwardsOffset;
                }
            }
            """;
        Assert.Empty(await AnalyzeAsync(source));
        Assert.Empty(await AnalyzeAsync(
            "internal class Fixture { private int Expected() => 42; }",
            isTestProject: true));
    }

    [Fact]
    public async Task RejectsLoggerUseInPrimaryConstructors()
    {
        const string source = """
            using Microsoft.Extensions.Logging;
            internal class Consumer(ILogger logger) { }
            """;
        Assert.Contains(await AnalyzeAsync(source), diagnostic => diagnostic.Id == "BBD005");
    }

    [Fact]
    public async Task ChecksTheReceivingConstructorWhenLoggerIsForwarded()
    {
        const string source = """
            using Microsoft.Extensions.Logging;
            internal class Consumer
            {
                public Consumer(ILogger logger) : this(logger, true) { }
                public Consumer(ILogger logger, bool enabled) { _logger = logger; }
                private readonly ILogger _logger;
            }
            """;
        Assert.Single((await AnalyzeAsync(source)).Where(diagnostic =>
            diagnostic.Id == "BBD005"));
    }

    [Fact]
    public async Task AnalyzerSourceSatisfiesItsOwnRules()
    {
        var source = await File.ReadAllTextAsync(Path.Combine(
            AppContext.BaseDirectory, "AnalyzerSource", "StandardsAnalyzer.cs"));
        Assert.Empty(await AnalyzeAsync(source));
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string source, bool isTestProject = false,
        OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary)
    {
        var tree = CSharpSyntaxTree.ParseText(source,
            new CSharpParseOptions(LanguageVersion.Latest,
                DocumentationMode.Diagnose), path: "Example.cs");
        var options = new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty,
            new TestOptionsProvider(isTestProject));
        var compilation = CSharpCompilation.Create("AnalyzerContract", [tree], References,
            new CSharpCompilationOptions(outputKind,
                nullableContextOptions: NullableContextOptions.Enable));
        return await compilation.WithAnalyzers([new StandardsAnalyzer()], options)
            .GetAnalyzerDiagnosticsAsync();
    }

    private sealed class TestOptionsProvider(bool isTestProject) :
        AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } =
            new TestOptions(isTestProject);
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) =>
            new TestOptions(false);
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) =>
            new TestOptions(false);
    }

    private sealed class TestOptions(bool isTestProject) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, out string value)
        {
            value = key switch
            {
                "build_property.IsTestProject" => isTestProject ? "true" : "false",
                "max_line_length" => "90",
                _ => ""
            };
            return value.Length > 0;
        }
    }

    private static readonly ImmutableArray<MetadataReference> References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Concat(new[]
        {
            typeof(IConfiguration).Assembly.Location,
            typeof(ILogger).Assembly.Location,
            typeof(ServiceCollection).Assembly.Location,
            typeof(ServiceProviderServiceExtensions).Assembly.Location,
            typeof(LoggerFactory).Assembly.Location,
            typeof(CSharpCompilation).Assembly.Location,
            typeof(DiagnosticAnalyzer).Assembly.Location
        })
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .ToImmutableArray();
}
