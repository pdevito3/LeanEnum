using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace LeanEnum.Analyzers;

/// <summary>
/// Finds code that gives a smart enum missing or unexpected members.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SmartEnumMemberAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor MemberInDerivedType = Error(
        "LE001",
        "A derived type declares a member of the smart enum",
        "'{0}' is not a reliable member of '{1}'. Move the field to '{1}'.",
        "The first lookup runs only the static constructor of the smart enum itself. A member that a derived type " +
        "declares is in the list only if other code used the derived type first.");

    private static readonly DiagnosticDescriptor LookupBeforeMembers = Error(
        "LE002",
        "A static initializer uses the smart enum before all members exist",
        "'{0}' runs before all members of '{1}' exist. Move this code below the last member, or run it later.",
        "The first lookup fixes the list of members. Members that are created after it are never in the list.");

    private static readonly DiagnosticDescriptor CreatedOutsideMemberField = Error(
        "LE003",
        "A smart enum instance is created outside a public static field",
        "Create instances of '{0}' only in the initializers of its public static fields, or in its static constructor",
        "Each instance that exists at the first lookup is a member. An instance that other code creates is in the " +
        "list, or not, as a result of timing.");

    private static readonly ImmutableHashSet<string> LookupNames = ImmutableHashSet.Create(
        "List", "FromName", "TryFromName", "FromValue", "TryFromValue", "FromValueToString", "TryFromValueToString",
        "DeserializeValue");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(MemberInDerivedType, LookupBeforeMembers, CreatedOutsideMemberField);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var smartEnum = start.Compilation.GetTypeByMetadataName("LeanEnum.SmartEnum`2");
            var smartFlagEnum = start.Compilation.GetTypeByMetadataName("LeanEnum.SmartFlagEnum`2");
            if (smartEnum is null || smartFlagEnum is null)
                return;

            var types = new SmartEnumTypes(smartEnum, smartFlagEnum);
            start.RegisterSymbolAction(symbol => ReportMemberInDerivedType(symbol, types), SymbolKind.Field);
            start.RegisterOperationAction(operation => ReportCreation(operation, types), OperationKind.ObjectCreation);
            start.RegisterSymbolStartAction(symbol => ReportEarlyLookups(symbol, types), SymbolKind.NamedType);
        });
    }

    private static DiagnosticDescriptor Error(string id, string title, string message, string description) =>
        new(id, title, message, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description);

    private static void ReportMemberInDerivedType(SymbolAnalysisContext context, SmartEnumTypes types)
    {
        var field = (IFieldSymbol)context.Symbol;
        if (IsMemberField(field, types) && !IsSame(types.FindEnum(field.Type), field.ContainingType))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                MemberInDerivedType, field.Locations[0], field.Name, types.FindEnum(field.Type)!.Name));
        }
    }

    private static void ReportCreation(OperationAnalysisContext context, SmartEnumTypes types)
    {
        if (types.FindEnum(context.Operation.Type) is not { } smartEnum)
            return;

        var isAllowed = !IsDeferred(context.Operation) && context.ContainingSymbol switch
        {
            // LE001 reports the field if it is in a derived type.
            IFieldSymbol field => IsMemberField(field, types),
            IMethodSymbol { MethodKind: MethodKind.StaticConstructor } method => IsSame(method.ContainingType, smartEnum),
            _ => false,
        };

        if (!isAllowed)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                CreatedOutsideMemberField, context.Operation.Syntax.GetLocation(), smartEnum.Name));
        }
    }

    private static void ReportEarlyLookups(SymbolStartAnalysisContext context, SmartEnumTypes types)
    {
        var smartEnum = (INamedTypeSymbol)context.Symbol;
        if (!IsSame(types.FindEnum(smartEnum), smartEnum))
            return;

        var lookups = new ConcurrentBag<(StaticPosition Position, IOperation Operation, string Name)>();
        var creations = new ConcurrentBag<StaticPosition>();
        var members = smartEnum.GetMembers();

        context.RegisterOperationAction(
            operation =>
            {
                if (IsDeferred(operation.Operation) ||
                    StaticPosition.Find(operation.ContainingSymbol, operation.Operation, members) is not { } position)
                {
                    return;
                }

                if (FindLookup(operation.Operation, types) is { } lookup)
                {
                    if (IsSame(lookup.ContainingType.TypeArguments[0], smartEnum))
                        lookups.Add((position, operation.Operation, lookup.Name));
                }
                else if (operation.Operation is IObjectCreationOperation &&
                    IsSame(types.FindEnum(operation.Operation.Type), smartEnum))
                {
                    creations.Add(position);
                }
            },
            OperationKind.ObjectCreation, OperationKind.Invocation, OperationKind.PropertyReference, OperationKind.Conversion);

        context.RegisterSymbolEndAction(end =>
        {
            foreach (var (position, operation, name) in lookups)
            {
                if (creations.Any(position.IsBeforeOrInSameInitializer))
                {
                    end.ReportDiagnostic(Diagnostic.Create(
                        LookupBeforeMembers, operation.Syntax.GetLocation(), name, smartEnum.Name));
                }
            }
        });
    }

    /// <summary>Gets the member of the base class that <paramref name="operation"/> uses, if it reads the list of members.</summary>
    private static ISymbol? FindLookup(IOperation operation, SmartEnumTypes types)
    {
        ISymbol? used = operation switch
        {
            IInvocationOperation invocation => invocation.TargetMethod,
            IPropertyReferenceOperation reference => reference.Property,
            IConversionOperation { OperatorMethod: { Name: WellKnownMemberNames.ExplicitConversionName } method } => method,
            _ => null,
        };

        return used is { IsStatic: true } && types.IsBase(used.ContainingType) &&
            (LookupNames.Contains(used.Name) || used.Name == WellKnownMemberNames.ExplicitConversionName)
                ? used
                : null;
    }

    private static bool IsMemberField(IFieldSymbol field, SmartEnumTypes types) =>
        field is { IsStatic: true, DeclaredAccessibility: Accessibility.Public } &&
        types.FindEnum(field.Type) is { } smartEnum &&
        IsSame(types.FindEnum(field.ContainingType), smartEnum);

    private static bool IsDeferred(IOperation operation)
    {
        for (var parent = operation.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
                return true;
        }

        return false;
    }

    private static bool IsSame(ITypeSymbol? left, ITypeSymbol? right) =>
        SymbolEqualityComparer.Default.Equals(left?.OriginalDefinition, right?.OriginalDefinition);

    private sealed class SmartEnumTypes
    {
        private readonly INamedTypeSymbol _smartEnum;
        private readonly INamedTypeSymbol _smartFlagEnum;

        public SmartEnumTypes(INamedTypeSymbol smartEnum, INamedTypeSymbol smartFlagEnum)
        {
            _smartEnum = smartEnum;
            _smartFlagEnum = smartFlagEnum;
        }

        public bool IsBase(INamedTypeSymbol type) => IsSame(type, _smartEnum) || IsSame(type, _smartFlagEnum);

        /// <summary>
        /// Gets the <c>TEnum</c> type argument of the smart enum that <paramref name="type"/> is, or is derived from.
        /// </summary>
        public INamedTypeSymbol? FindEnum(ITypeSymbol? type)
        {
            for (var current = type?.BaseType; current is not null; current = current.BaseType)
            {
                if (IsBase(current))
                    return current.TypeArguments[0] as INamedTypeSymbol;
            }

            return null;
        }
    }

    /// <summary>The place of an operation in the order in which the static initializers of a type run.</summary>
    private readonly struct StaticPosition
    {
        private readonly int _member;
        private readonly int _offset;

        private StaticPosition(int member, int offset)
        {
            _member = member;
            _offset = offset;
        }

        public static StaticPosition? Find(ISymbol container, IOperation operation, ImmutableArray<ISymbol> members) =>
            container switch
            {
                IFieldSymbol { IsStatic: true } or IPropertySymbol { IsStatic: true } when members.IndexOf(container) is >= 0 and var index =>
                    new StaticPosition(index, 0),
                IMethodSymbol { MethodKind: MethodKind.StaticConstructor } when members.Contains(container) =>
                    new StaticPosition(int.MaxValue, operation.Syntax.SpanStart),
                _ => null,
            };

        public bool IsBeforeOrInSameInitializer(StaticPosition other) =>
            other._member > _member || (other._member == _member && other._offset >= _offset);
    }
}
