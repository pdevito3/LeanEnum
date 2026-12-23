using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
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
    /// <param name="configurationBuilder">The builder that <see cref="DbContext"/> passes to <c>ConfigureConventions</c>.</param>
    public static void ConfigureSmartEnum(this ModelConfigurationBuilder configurationBuilder)
    {
        // Without this call, EF Core takes a smart enum for an entity type and maps the property as a navigation.
        configurationBuilder.Properties(typeof(SmartEnum<,>));
        configurationBuilder.Conventions.Add(_ => new SmartEnumConvention());
    }

    /// <summary>
    /// Adds a converter for all properties derived from <see cref="SmartEnum{TEnum, TValue}"/>
    /// so that entity framework core can work with it.
    /// </summary>
    /// <remarks>Call this method after the entity types are configured.</remarks>
    /// <param name="modelBuilder">The builder that <see cref="DbContext"/> passes to <c>OnModelCreating</c>.</param>
    public static void ConfigureSmartEnum(this ModelBuilder modelBuilder)
    {
        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(entityType => !IsSmartEnum(entityType.ClrType, out _))
            .Cast<IConventionEntityType>()
            .ToList();

        foreach (var entityType in entityTypes)
        {
            foreach (var property in entityType.GetDeclaredProperties())
                SetConverter(property.Builder);

            // EF Core has mapped the other smart enum properties as navigations.
            foreach (var navigation in entityType.GetDeclaredNavigations().ToList())
            {
                var type = navigation.TargetEntityType.ClrType;
                if (!navigation.IsCollection && IsSmartEnum(type, out _))
                    SetConverter(entityType.Builder.Property(type, navigation.Name, fromDataAnnotation: true));
            }
        }
    }

    // A type derived from TEnum is not supported, because FromValue can return a member of another type.
    private static bool IsSmartEnum(Type type, [NotNullWhen(true)] out SmartEnumType smartEnumType) =>
        SmartEnumType.TryGet(type, out smartEnumType) && !smartEnumType.IsFlag && smartEnumType.EnumType == type;

    private static void SetConverter(IConventionPropertyBuilder property)
    {
        if (property is not null && IsSmartEnum(property.Metadata.ClrType, out var smartEnumType))
            smartEnumType.Accept(new ConverterVisitor(property));
    }

    private sealed class SmartEnumConvention : IPropertyAddedConvention
    {
        public void ProcessPropertyAdded(
            IConventionPropertyBuilder propertyBuilder,
            IConventionContext<IConventionPropertyBuilder> context) =>
            SetConverter(propertyBuilder);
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
