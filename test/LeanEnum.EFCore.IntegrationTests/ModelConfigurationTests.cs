using System;
using System.Linq;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Xunit;

namespace LeanEnum.EFCore.IntegrationTests;

public class ModelConfigurationTests
{
    [Fact]
    public void MapsPropertyOfIgnoredType()
    {
        using var db = new ModelContext<Shift>(configureModel: model => model.Ignore<Weekday>());

        ProviderTypeOfDay(db).Should().Be(typeof(int));
    }

    [Fact]
    public void MapsTwoPropertiesOfAnEnumThatRefersToTheEntity()
    {
        using var db = new ModelContext<Ticket>();

        db.Model.FindEntityType(typeof(Ticket)).GetProperties().Select(property => property.Name)
            .Should().Equal("Id", "First", "Second");
        db.Model.GetEntityTypes().Should().ContainSingle();
    }

    [Fact]
    public void KeepsConversionOfTypeThatIsConfiguredBefore() => ShouldStoreName(
        conventions =>
        {
            conventions.Properties<Weekday>().HaveConversion<NameConverter>();
            conventions.ConfigureSmartEnum();
        });

    [Fact]
    public void KeepsConversionOfTypeThatIsConfiguredAfter() => ShouldStoreName(
        conventions =>
        {
            conventions.ConfigureSmartEnum();
            conventions.Properties<Weekday>().HaveConversion<NameConverter>();
        });

    [Fact]
    public void KeepsConversionOfProperty() => ShouldStoreName(
        conventions => conventions.ConfigureSmartEnum(),
        model => model.Entity<Shift>().Property(shift => shift.Day).HasConversion<NameConverter>());

    private static void ShouldStoreName(
        Action<ModelConfigurationBuilder> configureConventions,
        Action<ModelBuilder> configureModel = null)
    {
        using var db = new ModelContext<Shift>(configureConventions: configureConventions, configureModel: configureModel);

        ProviderTypeOfDay(db).Should().Be(typeof(string));
    }

    private static Type ProviderTypeOfDay(ModelContext<Shift> db) =>
        db.Model.FindEntityType(typeof(Shift)).FindProperty(nameof(Shift.Day)).GetTypeMapping().Converter.ProviderClrType;

    private sealed class NameConverter : ValueConverter<Weekday, string>
    {
        public NameConverter() : base(day => day.Name, name => Weekday.FromName(name, false))
        {
        }
    }

    private sealed class Shift
    {
        public int Id { get; set; }

        public Weekday Day { get; set; }
    }

    private sealed class Ticket
    {
        public int Id { get; set; }

        public Tier First { get; set; }

        public Tier Second { get; set; }
    }

    private sealed class Tier : SmartEnum<Tier>
    {
        public static readonly Tier Gold = new(nameof(Gold), 1);

        private Tier(string name, int value) : base(name, value)
        {
        }

        public Ticket Example { get; init; }
    }
}
