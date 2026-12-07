using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BBDevPulse.Analyzers;

/// <summary>
/// Enforces the repository's documentation, dependency and C# maintenance contracts.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StandardsAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => _rules;

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeDeclaration,
            SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration, SyntaxKind.EnumDeclaration,
            SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration,
            SyntaxKind.DelegateDeclaration, SyntaxKind.MethodDeclaration,
            SyntaxKind.ConstructorDeclaration, SyntaxKind.OperatorDeclaration,
            SyntaxKind.ConversionOperatorDeclaration, SyntaxKind.PropertyDeclaration,
            SyntaxKind.IndexerDeclaration, SyntaxKind.FieldDeclaration,
            SyntaxKind.EnumMemberDeclaration, SyntaxKind.EventDeclaration,
            SyntaxKind.EventFieldDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeFieldOrder,
            SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeConfiguration,
            SyntaxKind.IdentifierName, SyntaxKind.GenericName);
        context.RegisterSyntaxNodeAction(AnalyzeLoggerParameter, SyntaxKind.Parameter);
        context.RegisterSyntaxNodeAction(AnalyzeLoggerConstruction,
            SyntaxKind.ObjectCreationExpression, SyntaxKind.ImplicitObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeLiteral,
            SyntaxKind.NumericLiteralExpression, SyntaxKind.CharacterLiteralExpression,
            SyntaxKind.StringLiteralExpression);
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (IsTestProject(context))
        {
            return;
        }

        var node = context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(node,
            context.CancellationToken);
        var documentation = node.GetLeadingTrivia()
            .Select(trivia => trivia.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>().FirstOrDefault();
        var required = node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax ||
            symbol is IMethodSymbol { DeclaredAccessibility: Accessibility.Public };
        if (documentation is null)
        {
            if (required)
            {
                Report(context, _documentationRule, node, symbol?.Name ?? node.Kind().ToString());
            }

            return;
        }

        var elements = documentation.DescendantNodes().OfType<XmlElementSyntax>()
            .ToArray();
        var inherited = documentation.DescendantNodes().OfType<XmlEmptyElementSyntax>()
            .Any(element => element.Name.LocalName.ValueText == "inheritdoc") ||
            elements.Any(element => element.StartTag.Name.LocalName.ValueText == "inheritdoc");
        if (inherited && !HasInheritedContract(symbol))
        {
            Report(context, _documentationRule, node, symbol?.Name ?? "declaration");
        }
        if (!inherited && !elements.Any(element =>
            element.StartTag.Name.LocalName.ValueText == "summary" &&
            HasContent(element)))
        {
            Report(context, _documentationRule, node, symbol?.Name ?? "declaration");
        }

        if (!inherited)
        {
            var parameters = symbol switch
            {
                IMethodSymbol method => method.Parameters,
                IPropertySymbol property => property.Parameters,
                INamedTypeSymbol type when node is DelegateDeclarationSyntax =>
                    type.DelegateInvokeMethod!.Parameters,
                INamedTypeSymbol when node is TypeDeclarationSyntax declaration =>
                    GetPrimaryParameters(context, declaration),
                _ => ImmutableArray<IParameterSymbol>.Empty
            };
            foreach (var parameter in parameters)
            {
                var matching = elements.Where(element =>
                    element.StartTag.Name.LocalName.ValueText == "param" &&
                    element.StartTag.Attributes.OfType<XmlNameAttributeSyntax>()
                        .Any(attribute => attribute.Identifier.Identifier.ValueText ==
                            parameter.Name)).ToArray();
                if (matching.Length != 1 || !HasContent(matching[0]))
                {
                    Report(context, _parameterRule, node, parameter.Name);
                }
            }
        }

        AnalyzeDocumentationLayout(context, documentation, elements);
    }

    private static bool HasInheritedContract(ISymbol? symbol)
    {
        if (symbol is IMethodSymbol { IsOverride: true } or
            IPropertySymbol { IsOverride: true } or IEventSymbol { IsOverride: true })
        {
            return true;
        }

        if (symbol is INamedTypeSymbol type)
        {
            return type.AllInterfaces.Length > 0 ||
                type.BaseType is { SpecialType: not SpecialType.System_Object };
        }

        return symbol?.ContainingType is { } containingType &&
            containingType.AllInterfaces.SelectMany(contract => contract.GetMembers())
                .Any(member => SymbolEqualityComparer.Default.Equals(
                    containingType.FindImplementationForInterfaceMember(member), symbol));
    }

    private static ImmutableArray<IParameterSymbol> GetPrimaryParameters(
        SyntaxNodeAnalysisContext context, TypeDeclarationSyntax declaration)
    {
        return declaration.ParameterList is null
            ? ImmutableArray<IParameterSymbol>.Empty
            : declaration.ParameterList.Parameters.Select(parameter =>
                context.SemanticModel.GetDeclaredSymbol(parameter,
                    context.CancellationToken)).OfType<IParameterSymbol>().ToImmutableArray();
    }

    private static bool HasContent(XmlElementSyntax element) =>
        element.Content.Any(content => content is XmlEmptyElementSyntax ||
            content is XmlElementSyntax || content is XmlTextSyntax text &&
            text.TextTokens.Any(token =>
                !string.IsNullOrWhiteSpace(token.ValueText.Replace("///", ""))));

    private static void AnalyzeDocumentationLayout(SyntaxNodeAnalysisContext context,
        DocumentationCommentTriviaSyntax documentation, XmlElementSyntax[] elements)
    {
        var text = context.Node.SyntaxTree.GetText(context.CancellationToken);
        var declarationLine = text.Lines.GetLineFromPosition(context.Node.SpanStart);
        var indent = context.Node.SpanStart - declarationLine.Start;
        var options = context.Options.AnalyzerConfigOptionsProvider
            .GetOptions(context.Node.SyntaxTree);
        var limit = options.TryGetValue("max_line_length", out var configured) &&
            int.TryParse(configured, out var length) ? length : DEFAULT_LINE_LENGTH;
        var firstLine = text.Lines.GetLineFromPosition(documentation.FullSpan.Start)
            .LineNumber;
        for (var index = firstLine; index < declarationLine.LineNumber; index++)
        {
            var line = text.Lines[index].ToString();
            var marker = line.IndexOf("///", StringComparison.Ordinal);
            if (marker >= 0 && (marker != indent || line.Length > limit))
            {
                context.ReportDiagnostic(Diagnostic.Create(_layoutRule,
                    Location.Create(context.Node.SyntaxTree, text.Lines[index].Span)));
            }
        }

        foreach (var element in elements)
        {
            var start = text.Lines.GetLineFromPosition(element.StartTag.SpanStart);
            var end = text.Lines.GetLineFromPosition(element.EndTag.SpanStart);
            if (start.LineNumber == end.LineNumber)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(text.ToString(
                    Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(
                        element.StartTag.Span.End, start.End))) ||
                text.ToString(Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(
                    end.Start, element.EndTag.SpanStart)).Trim() != "///")
            {
                Report(context, _layoutRule, element);
            }
        }
    }

    private static void AnalyzeFieldOrder(SyntaxNodeAnalysisContext context)
    {
        var members = ((TypeDeclarationSyntax)context.Node).Members;
        for (var index = 0; index < members.Count; index++)
        {
            if (members[index] is FieldDeclarationSyntax &&
                members.Skip(index + 1).Any(member => member is not FieldDeclarationSyntax))
            {
                Report(context, _orderRule, members[index]);
            }
        }
    }

    private static void AnalyzeConfiguration(SyntaxNodeAnalysisContext context)
    {
        var symbol = context.SemanticModel.GetSymbolInfo(context.Node,
            context.CancellationToken).Symbol;
        var type = symbol as INamedTypeSymbol;
        if (type?.ContainingNamespace.ToDisplayString() == LOGGING_ABSTRACTIONS_NAMESPACE &&
            type.Name is "NullLogger" or "NullLoggerFactory")
        {
            Report(context, _loggerRule, context.Node, "NullLogger substitutions are forbidden");
        }

        if (IsTestProject(context) || IsCompositionRoot(context.Node, context.SemanticModel))
        {
            return;
        }

        if (type?.ContainingNamespace.ToDisplayString() == CONFIGURATION_NAMESPACE &&
            (type.Name.StartsWith("IConfiguration", StringComparison.Ordinal) ||
                type.Name.StartsWith("Configuration", StringComparison.Ordinal)) ||
            symbol is IMethodSymbol { Name: "GetEnvironmentVariable" } method &&
                method.ContainingType.ToDisplayString() == "System.Environment")
        {
            Report(context, _configurationRule, context.Node);
        }
    }

    private static bool IsCompositionRoot(SyntaxNode node, SemanticModel model)
    {
        if (node.Ancestors().Any(ancestor => ancestor is GlobalStatementSyntax))
        {
            return true;
        }

        var method = node.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
        return method is not null &&
            method.Modifiers.Any(SyntaxKind.StaticKeyword) &&
            method.ParameterList.Parameters.Any(parameter =>
                model.GetDeclaredSymbol(parameter)?.Type.ToDisplayString() ==
                    "Microsoft.Extensions.DependencyInjection.IServiceCollection");
    }

    private static void AnalyzeLoggerParameter(SyntaxNodeAnalysisContext context)
    {
        var node = (ParameterSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(node,
                context.CancellationToken) is not IParameterSymbol parameter ||
            !IsLogger(parameter.Type))
        {
            return;
        }

        if (node.Default is not null ||
            parameter.NullableAnnotation == NullableAnnotation.Annotated)
        {
            Report(context, _loggerRule, node, "loggers must be required and non-nullable");
        }

        if (node.Parent?.Parent is TypeDeclarationSyntax)
        {
            Report(context, _loggerRule, node, "validate loggers in an explicit constructor");
            return;
        }

        if (node.Parent?.Parent is not BaseMethodDeclarationSyntax declaration)
        {
            return;
        }

        if (declaration is ConstructorDeclarationSyntax { Initializer: { } initializer })
        {
            var forwarding = initializer.IsKind(SyntaxKind.ThisConstructorInitializer) &&
                initializer.ArgumentList.Arguments.Any(argument =>
                    argument.Expression is IdentifierNameSyntax identifier &&
                    SymbolEqualityComparer.Default.Equals(
                        context.SemanticModel.GetSymbolInfo(identifier).Symbol, parameter));
            if (forwarding)
            {
                // Every receiving constructor is checked independently.
                return;
            }

            if (initializer.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Any(identifier => SymbolEqualityComparer.Default.Equals(
                    context.SemanticModel.GetSymbolInfo(identifier).Symbol, parameter)))
            {
                Report(context, _loggerRule, node, "validate loggers before initializer work");
                return;
            }
        }

        var body = declaration.Body;
        if (body is null)
        {
            if (declaration.ExpressionBody is not null)
            {
                Report(context, _loggerRule, node, "validate loggers with ThrowIfNull first");
            }

            return;
        }

        foreach (var statement in body.Statements)
        {
            if (statement is ExpressionStatementSyntax
                { Expression: InvocationExpressionSyntax invocation } &&
                context.SemanticModel.GetSymbolInfo(invocation).Symbol is
                    IMethodSymbol { Name: "ThrowIfNull" } guard &&
                guard.ContainingType.ToDisplayString() == "System.ArgumentNullException" &&
                invocation.ArgumentList.Arguments.FirstOrDefault()?.Expression is
                    IdentifierNameSyntax argument)
            {
                if (SymbolEqualityComparer.Default.Equals(
                    context.SemanticModel.GetSymbolInfo(argument).Symbol, parameter))
                {
                    return;
                }

                continue;
            }

            Report(context, _loggerRule, node, "validate loggers with ThrowIfNull before use");
            return;
        }

        Report(context, _loggerRule, node, "validate loggers with ThrowIfNull first");
    }

    private static void AnalyzeLoggerConstruction(SyntaxNodeAnalysisContext context)
    {
        if (IsTestProject(context) ||
            context.SemanticModel.GetOperation(context.Node, context.CancellationToken) is not
                Microsoft.CodeAnalysis.Operations.IObjectCreationOperation creation)
        {
            return;
        }

        foreach (var argument in creation.Arguments)
        {
            if (argument.Parameter is not { Type: { } type } || !IsLogger(type))
            {
                continue;
            }

            var value = argument.Value;
            while (value is Microsoft.CodeAnalysis.Operations.IConversionOperation conversion)
            {
                value = conversion.Operand;
            }

            if (value is Microsoft.CodeAnalysis.Operations.IParameterReferenceOperation)
            {
                continue;
            }

            if (value is Microsoft.CodeAnalysis.Operations.ILocalReferenceOperation local &&
                local.Local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is
                    VariableDeclaratorSyntax { Initializer.Value: { } expression })
            {
                value = context.SemanticModel.GetOperation(expression,
                    context.CancellationToken)!;
            }

            if (value is not Microsoft.CodeAnalysis.Operations.IInvocationOperation
                { TargetMethod.Name: "GetRequiredService" } resolve ||
                resolve.TargetMethod.ContainingType.ToDisplayString() !=
                    "Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions")
            {
                Report(context, _loggerRule, argument.Syntax,
                    "resolve manually composed loggers with GetRequiredService");
            }
        }
    }

    private static bool IsLogger(ITypeSymbol type) =>
        type.ContainingNamespace?.ToDisplayString() == LOGGING_NAMESPACE &&
            type.Name == "ILogger" ||
        type.AllInterfaces.Any(contract =>
            contract.ContainingNamespace.ToDisplayString() == LOGGING_NAMESPACE &&
            contract.Name == "ILogger");

    private static void AnalyzeLiteral(SyntaxNodeAnalysisContext context)
    {
        if (IsTestProject(context))
        {
            return;
        }

        var literal = (LiteralExpressionSyntax)context.Node;
        // Declarations already give values a name; attributes and enum values are contracts.
        if (literal.Ancestors().Any(node => node is AttributeSyntax or
            EnumMemberDeclarationSyntax or ParameterSyntax or FieldDeclarationSyntax) ||
            literal.Ancestors().OfType<PropertyDeclarationSyntax>()
                .Any(property => property.Initializer?.Span.Contains(literal.Span) == true) ||
            literal.Ancestors().OfType<VariableDeclaratorSyntax>()
                .Any(variable => variable.Initializer?.Value == literal ||
                    literal.Parent is PrefixUnaryExpressionSyntax unary &&
                    variable.Initializer?.Value == unary))
        {
            return;
        }

        if (literal.IsKind(SyntaxKind.NumericLiteralExpression) &&
            double.TryParse(literal.Token.ValueText, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var number) &&
            number != 0 && number != 1 ||
            literal.IsKind(SyntaxKind.CharacterLiteralExpression) ||
            literal.IsKind(SyntaxKind.StringLiteralExpression) &&
                IsProtocolLiteral(literal.Token.ValueText))
        {
            Report(context, _literalRule, literal, literal.Token.Text);
        }
    }

    private static bool IsProtocolLiteral(string value) =>
        value.StartsWith(HTTPS_SCHEME_PREFIX, StringComparison.Ordinal) ||
        value.StartsWith(HTTP_SCHEME_PREFIX, StringComparison.Ordinal) ||
        _protocolLiterals.Contains(value) || value.Contains(YEAR_FORMAT_MARKER);

    private static bool IsTestProject(SyntaxNodeAnalysisContext context) =>
        context.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(
            "build_property.IsTestProject", out var value) &&
        string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static void Report(SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor rule, SyntaxNode node, params object[] arguments) =>
        context.ReportDiagnostic(Diagnostic.Create(rule, node.GetLocation(), arguments));

    private static DiagnosticDescriptor Rule(string id, string title, string message) =>
        new(id, title, message, "RepositoryStandards", DiagnosticSeverity.Error, true);

    private const int DEFAULT_LINE_LENGTH = 90;
    private const string HTTPS_SCHEME_PREFIX = "https://";
    private const string HTTP_SCHEME_PREFIX = "http://";
    private const string YEAR_FORMAT_MARKER = "yyyy";
    private static readonly ImmutableHashSet<string> _protocolLiterals =
        ImmutableHashSet.Create(StringComparer.Ordinal,
            "application/json", "text/html", "Basic", "Retry-After",
            "r", "N", "N0", "F1", "F2");
    private const string CONFIGURATION_NAMESPACE = "Microsoft.Extensions.Configuration";
    private const string LOGGING_NAMESPACE = "Microsoft.Extensions.Logging";
    private const string LOGGING_ABSTRACTIONS_NAMESPACE =
        "Microsoft.Extensions.Logging.Abstractions";
    private static readonly DiagnosticDescriptor _documentationRule = Rule("BBD001",
        "Document handwritten contracts", "Add a meaningful XML summary to '{0}'");
    private static readonly DiagnosticDescriptor _parameterRule = Rule("BBD002",
        "Document every parameter", "Add one non-empty param entry for '{0}'");
    private static readonly DiagnosticDescriptor _layoutRule = Rule("BBD003",
        "Format XML documentation", "Align and wrap XML documentation; isolate multiline tags");
    private static readonly DiagnosticDescriptor _configurationRule = Rule("BBD004",
        "Read configuration at composition", "Read raw configuration only at composition or DI registration");
    private static readonly DiagnosticDescriptor _loggerRule = Rule("BBD005",
        "Require configured loggers", "Invalid logger contract: {0}");
    private static readonly DiagnosticDescriptor _orderRule = Rule("BBD006",
        "Place fields last", "Move constants and fields after all other members, preserving initializer order");
    private static readonly DiagnosticDescriptor _literalRule = Rule("BBD007",
        "Name technical literals", "Give technical literal {0} a name that explains its purpose");
    private static readonly ImmutableArray<DiagnosticDescriptor> _rules =
        ImmutableArray.Create(_documentationRule, _parameterRule, _layoutRule,
            _configurationRule, _loggerRule, _orderRule, _literalRule);
}
