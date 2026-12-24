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
        "Create a member of '{0}' in the initializer of one of its public static fields. Create other instances with 'CreateNonMember'.",
        "Each instance that exists at the first lookup is a member. An instance that other code creates is in the " +
        "list, or not, as a result of timing. The static constructor of the enum can also create an instance if it " +
        "assigns it to a public static field.");

    private const string CreateNonMember = "CreateNonMember";

    // Each of these completes the list of members.
    private static readonly ImmutableHashSet<string> LookupNames = ImmutableHashSet.Create(
        "List", "FromName", "TryFromName", "FromValue", "TryFromValue", "FromValueToString", "TryFromValueToString",
        "DeserializeValue", CreateNonMember);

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

            var usesByEnum = new ConcurrentDictionary<ISymbol, ConcurrentBag<Use>>(SymbolEqualityComparer.Default);
            start.RegisterSymbolStartAction(symbol => AnalyzeUses(symbol, types, usesByEnum), SymbolKind.NamedType);
        });
    }

    private static DiagnosticDescriptor Error(string id, string title, string message, string description) =>
        new(id, title, message, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description);

    private static void ReportMemberInDerivedType(SymbolAnalysisContext context, SmartEnumTypes types)
    {
        var field = (IFieldSymbol)context.Symbol;
        if (types.FindEnumOfMember(field) is { } smartEnum && !IsSame(smartEnum, field.ContainingType))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                MemberInDerivedType, field.Locations[0], field.Name, smartEnum.Name));
        }
    }

    private static void ReportCreation(OperationAnalysisContext context, SmartEnumTypes types)
    {
        if (types.FindEnum(context.Operation.Type) is { } smartEnum &&
            !CanCreate(context.Operation, context.ContainingSymbol, smartEnum, types) &&
            // ReportFactories reports the result of a factory method, because it depends on the callers.
            !IsFactoryResult(context.Operation, context.ContainingSymbol, smartEnum))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                CreatedOutsideMemberField, context.Operation.Syntax.GetLocation(), smartEnum.Name));
        }
    }

    /// <summary>Gets whether the place of <paramref name="operation"/> permits a new instance of the enum.</summary>
    private static bool CanCreate(
        IOperation operation, ISymbol container, INamedTypeSymbol smartEnum, SmartEnumTypes types) =>
        (operation as IMethodReferenceOperation ?? FindFunction(operation), container) switch
        {
            // LE001 reports the field if it is in a derived type.
            (null, IFieldSymbol field) => IsSame(types.FindEnumOfMember(field), smartEnum),
            (null, IMethodSymbol { MethodKind: MethodKind.StaticConstructor }) =>
                IsSame(container.ContainingType, smartEnum) &&
                FindTargets(operation).OfType<IFieldReferenceOperation>()
                    .Any(target => IsSame(types.FindEnumOfMember(target.Field), smartEnum)),
            ({ Parent: IDelegateCreationOperation { Parent: IArgumentOperation { Parent: IInvocationOperation call } } }, _) =>
                call.TargetMethod.Name == CreateNonMember &&
                types.IsBase(call.TargetMethod.ContainingType) &&
                IsSame(call.TargetMethod.ContainingType.TypeArguments[0], smartEnum),
            _ => false,
        };

    /// <summary>Gets whether a private static method of the enum returns <paramref name="operation"/>.</summary>
    private static bool IsFactoryResult(IOperation operation, ISymbol container, INamedTypeSymbol smartEnum) =>
        container is IMethodSymbol { MethodKind: MethodKind.Ordinary, IsStatic: true, DeclaredAccessibility: Accessibility.Private } &&
        IsSame(container.ContainingType, smartEnum) &&
        FindFunction(operation) is null &&
        FindResult(operation).Parent is IReturnOperation { Kind: OperationKind.Return };

    /// <summary>Gets each target that a chain of assignments or a deconstruction gives <paramref name="value"/> to.</summary>
    private static IEnumerable<IOperation> FindTargets(IOperation value)
    {
        value = FindResult(value);
        return value.Parent switch
        {
            IAssignmentOperation assignment and not ICompoundAssignmentOperation =>
                FindTargets(assignment).Prepend(assignment.Target),
            ITupleOperation tuple =>
                // The tuples have different lengths while the code does not compile.
                FindTargets(tuple).OfType<ITupleOperation>()
                    .SelectMany(target => target.Elements.Skip(tuple.Elements.IndexOf(value)).Take(1)),
            _ => Enumerable.Empty<IOperation>(),
        };
    }

    /// <summary>Gets the outermost expression that has <paramref name="value"/> as its result.</summary>
    private static IOperation FindResult(IOperation value)
    {
        while (value.Parent is IConversionOperation { OperatorMethod: null } or IConditionalOperation or ICoalesceOperation
                or ISwitchExpressionArmOperation ||
            (value.Parent is ISwitchExpressionOperation switchExpression && switchExpression.Value != value))
        {
            value = value.Parent;
        }

        return value;
    }

    private static void AnalyzeUses(
        SymbolStartAnalysisContext context, SmartEnumTypes types, ConcurrentDictionary<ISymbol, ConcurrentBag<Use>> usesByEnum)
    {
        // A nested type can call the private methods of the enum. The compiler analyzes it before the enum ends.
        var smartEnum = (INamedTypeSymbol)context.Symbol;
        while (smartEnum is not null && !IsSame(types.FindEnum(smartEnum), smartEnum))
            smartEnum = smartEnum.ContainingType;

        if (smartEnum is null)
            return;

        var uses = usesByEnum.GetOrAdd(smartEnum, _ => new ConcurrentBag<Use>());
        context.RegisterOperationAction(
            operation =>
            {
                if (Use.Find(operation.Operation, operation.ContainingSymbol, smartEnum, types) is { } use)
                    uses.Add(use);
            },
            OperationKind.ObjectCreation, OperationKind.Invocation, OperationKind.PropertyReference,
            OperationKind.Conversion, OperationKind.MethodReference);

        if (!IsSame(context.Symbol as INamedTypeSymbol, smartEnum))
            return;

        context.RegisterSymbolEndAction(end =>
        {
            ReportEarlyLookups(end, smartEnum, uses);
            ReportFactories(end, smartEnum, uses, types);
        });
    }

    private static void ReportEarlyLookups(
        SymbolAnalysisContext context, INamedTypeSymbol smartEnum, IReadOnlyCollection<Use> uses)
    {
        var direct = uses.Where(use => !use.IsDeferred && use.Operation is not IMethodReferenceOperation).ToList();
        var lookups = WithCallers(direct, use => use.IsLookup);
        var creations = WithCallers(direct, use => use.IsCreation);

        var members = smartEnum.GetMembers();
        var createdAt = creations.Select(use => StaticPosition.Find(use, members)).OfType<StaticPosition>().ToList();

        foreach (var lookup in lookups)
        {
            if (StaticPosition.Find(lookup, members) is { } position && createdAt.Exists(position.IsBeforeOrInSameInitializer))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    LookupBeforeMembers, lookup.Operation.Syntax.GetLocation(), lookup.DisplayName, smartEnum.Name));
            }
        }
    }

    /// <summary>Gets the uses that match, and the uses of a method that contains one of them, directly or not.</summary>
    private static List<Use> WithCallers(IReadOnlyCollection<Use> uses, Func<Use, bool> isMatch)
    {
        var methods = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        int count;
        do
        {
            count = methods.Count;
            methods.UnionWith(uses.Where(IsMatchOrCaller).Select(use => use.Container).ToList());
        }
        while (methods.Count > count);

        return uses.Where(IsMatchOrCaller).ToList();

        bool IsMatchOrCaller(Use use) => isMatch(use) || use.Methods.Any(methods.Contains);
    }

    private static void ReportFactories(
        SymbolAnalysisContext context, INamedTypeSymbol smartEnum, IReadOnlyCollection<Use> uses, SmartEnumTypes types)
    {
        var usedElsewhere = new HashSet<ISymbol>(
            uses.Where(use => !CanCreate(use.Operation, use.Container, smartEnum, types)).SelectMany(use => use.Methods),
            SymbolEqualityComparer.Default);

        foreach (var use in uses)
        {
            if (use.IsCreation && usedElsewhere.Contains(use.Container) && IsFactoryResult(use.Operation, use.Container, smartEnum))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    CreatedOutsideMemberField, use.Operation.Syntax.GetLocation(), smartEnum.Name));
            }
        }
    }

    /// <summary>Gets the nearest lambda or local function that contains <paramref name="operation"/>.</summary>
    private static IOperation? FindFunction(IOperation operation)
    {
        var parent = operation.Parent;
        while (parent is not (null or IAnonymousFunctionOperation or ILocalFunctionOperation))
            parent = parent.Parent;

        return parent;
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

        /// <summary>Gets the smart enum that <paramref name="field"/> is a member of.</summary>
        public INamedTypeSymbol? FindEnumOfMember(IFieldSymbol field) =>
            field is { IsStatic: true, DeclaredAccessibility: Accessibility.Public } &&
            FindEnum(field.Type) is { } smartEnum &&
            IsSame(FindEnum(field.ContainingType), smartEnum)
                ? smartEnum
                : null;
    }

    /// <summary>A call, a property access or an object creation in the code of a smart enum.</summary>
    private sealed class Use
    {
        private Use(IOperation operation, ISymbol container, IEnumerable<IMethodSymbol> methods)
        {
            Operation = operation;
            Container = container;
            Methods = methods.Select(method => method.OriginalDefinition).ToImmutableArray();
            IsDeferred = FindFunction(operation) is not null;
        }

        public IOperation Operation { get; }

        /// <summary>Gets the method, field or property that contains the operation.</summary>
        public ISymbol Container { get; }

        /// <summary>Gets the methods that the operation calls, at least one.</summary>
        public ImmutableArray<IMethodSymbol> Methods { get; }

        /// <summary>Gets whether a lambda or a local function contains the operation, so that it can run later.</summary>
        public bool IsDeferred { get; }

        public bool IsLookup { get; private set; }

        public bool IsCreation { get; private set; }

        public string DisplayName => Methods[0].MethodKind == MethodKind.Constructor
            ? "new " + Methods[0].ContainingType.Name
            : (Methods[0].AssociatedSymbol ?? Methods[0]).Name;

        public static Use? Find(IOperation operation, ISymbol container, INamedTypeSymbol smartEnum, SmartEnumTypes types)
        {
            var methods = FindMethods(operation).ToImmutableArray();
            if (methods.IsEmpty || IsInNameof(operation))
                return null;

            var method = methods[0];
            return new Use(operation, container, methods)
            {
                IsCreation = operation is IObjectCreationOperation && IsSame(types.FindEnum(operation.Type), smartEnum),
                IsLookup = method.IsStatic &&
                    types.IsBase(method.ContainingType) &&
                    IsSame(method.ContainingType.TypeArguments[0], smartEnum) &&
                    (method.MethodKind == MethodKind.Conversion
                        ? method.Name == WellKnownMemberNames.ExplicitConversionName
                        : LookupNames.Contains((method.AssociatedSymbol ?? method).Name)),
            };
        }

        private static IEnumerable<IMethodSymbol> FindMethods(IOperation operation)
        {
            IMethodSymbol?[] methods = operation switch
            {
                IObjectCreationOperation creation => new[] { creation.Constructor },
                IInvocationOperation invocation => new[] { invocation.TargetMethod },
                IMethodReferenceOperation reference => new[] { reference.Method },
                IConversionOperation conversion => new[] { conversion.OperatorMethod },
                IPropertyReferenceOperation { Property: var property } => operation.Parent switch
                {
                    ISimpleAssignmentOperation assignment when assignment.Target == operation => new[] { property.SetMethod },
                    IAssignmentOperation assignment when assignment.Target == operation => new[] { property.GetMethod, property.SetMethod },
                    IIncrementOrDecrementOperation => new[] { property.GetMethod, property.SetMethod },
                    _ => new[] { property.GetMethod },
                },
                _ => Array.Empty<IMethodSymbol>(),
            };
            return methods.OfType<IMethodSymbol>();
        }

        private static bool IsInNameof(IOperation operation)
        {
            var parent = operation.Parent;
            while (parent is not (null or INameOfOperation))
                parent = parent.Parent;

            return parent is not null;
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

        public static StaticPosition? Find(Use use, ImmutableArray<ISymbol> members) =>
            use.Container switch
            {
                IFieldSymbol { IsStatic: true } or IPropertySymbol { IsStatic: true } when members.IndexOf(use.Container) is >= 0 and var index =>
                    new StaticPosition(index, 0),
                IMethodSymbol { MethodKind: MethodKind.StaticConstructor } when members.Contains(use.Container) =>
                    new StaticPosition(int.MaxValue, use.Operation.Syntax.SpanStart),
                _ => null,
            };

        public bool IsBeforeOrInSameInitializer(StaticPosition other) =>
            other._member > _member || (other._member == _member && other._offset >= _offset);
    }
}
