using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace LeanEnum.EFCore;

/// <summary>
/// Extension methods that store smart enums by their value.
/// </summary>
public static class SmartEnumConverterExtensions
{
    /// <summary>
    /// Adds a converter for all properties derived from <see cref="SmartEnum{TEnum, TValue}"/>
    /// so that entity framework core can work with it.
    /// </summary>
    /// <remarks>
    /// EF Core does not map a property without a setter. Map it with <c>modelBuilder.Entity&lt;T&gt;().Property(...)</c>.
    /// A converter class, a converter instance or two lambdas that you configure for a property or for a smart enum type
    /// replace this converter. <c>HaveConversion&lt;string&gt;()</c> does not.
    /// </remarks>
    /// <param name="configurationBuilder">The builder that <see cref="DbContext"/> passes to <c>ConfigureConventions</c>.</param>
    public static void ConfigureSmartEnum(this ModelConfigurationBuilder configurationBuilder)
    {
        // Without this call, EF Core takes a smart enum for an entity type and maps the property as a navigation.
        configurationBuilder.Properties(typeof(SmartEnum<,>));
        configurationBuilder.Conventions.Add(_ => new SmartEnumConvention());
    }

    private sealed class SmartEnumConvention : IPropertyAddedConvention
    {
        public void ProcessPropertyAdded(
            IConventionPropertyBuilder propertyBuilder,
            IConventionContext<IConventionPropertyBuilder> context)
        {
            if (IsSmartEnum(propertyBuilder.Metadata.ClrType, out var smartEnumType))
                smartEnumType.Accept(new ConverterVisitor(propertyBuilder));
        }

        // A type derived from TEnum is not supported, because FromValue can return a member of another type.
        private static bool IsSmartEnum(Type type, [NotNullWhen(true)] out SmartEnumType smartEnumType) =>
            SmartEnumType.TryGet(type, out smartEnumType) && !smartEnumType.IsFlag && smartEnumType.EnumType == type;
    }

    private sealed class ConverterVisitor : ISmartEnumVisitor<IConventionPropertyBuilder>
    {
        private readonly IConventionPropertyBuilder _property;

        public ConverterVisitor(IConventionPropertyBuilder property) => _property = property;

        public IConventionPropertyBuilder Visit<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
            where TEnum : SmartEnum<TEnum, TValue>
            where TValue : IEquatable<TValue>, IComparable<TValue> =>
            _property.HasConverter(typeof(SmartEnumConverter<TEnum, TValue>), fromDataAnnotation: true);

        public IConventionPropertyBuilder VisitFlag<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
            where TEnum : SmartFlagEnum<TEnum, TValue>
            where TValue : IEquatable<TValue>, IComparable<TValue> =>
            throw new NotSupportedException();
    }
}
