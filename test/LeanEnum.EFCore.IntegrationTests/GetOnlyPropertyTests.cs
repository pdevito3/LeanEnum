using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LeanEnum.EFCore.IntegrationTests;

public sealed class GetOnlyPropertyTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }

    [Fact]
    public void ReadsAndWritesPropertyWithBackingField()
    {
        CreateDatabaseOfUpstream();
        using (var db = OpenOrders())
        {
            var order = new Order();
            order.MoveTo(Weekday.Tuesday);
            db.Add(order);
            db.SaveChanges();
        }

        using (var db = OpenOrders())
        {
            db.Rows.OrderBy(order => order.Id).AsEnumerable().Select(order => order.Day)
                .Should().Equal(Weekday.Friday, Weekday.Tuesday);
            db.Rows.Count(order => order.Day == Weekday.Tuesday).Should().Be(1);
            db.Database.SqlQueryRaw<int?>("""SELECT "Day" AS "Value" FROM "Rows" ORDER BY "Id" """).ToList()
                .Should().Equal(5, 2);
        }
    }

    [Fact]
    public void ReadsAndWritesPropertyThatTheConstructorSets()
    {
        CreateDatabaseOfUpstream();
        using (var db = OpenBookings())
        {
            db.Add(new Booking(Weekday.Tuesday));
            db.SaveChanges();
        }

        using (var db = OpenBookings())
        {
            db.Rows.OrderBy(booking => booking.Id).AsEnumerable().Select(booking => booking.Day)
                .Should().Equal(Weekday.Friday, Weekday.Tuesday);
        }
    }

    [Fact]
    public void ReadsAndWritesPropertyOfEntityWithTwoConstructors()
    {
        CreateDatabaseOfUpstream();
        using (var db = OpenVisits())
        {
            db.Add(new Visit(Weekday.Tuesday));
            db.SaveChanges();
        }

        using (var db = OpenVisits())
        {
            db.Rows.OrderBy(visit => visit.Id).AsEnumerable().Select(visit => visit.Day)
                .Should().Equal(Weekday.Friday, Weekday.Tuesday);
        }
    }

    [Fact]
    public void ReadsAndWritesPropertyWhoseBackingFieldTheModelNames()
    {
        CreateDatabaseOfUpstream();
        using (var db = OpenShifts())
        {
            var shift = new Shift();
            shift.MoveTo(Weekday.Tuesday);
            db.Add(shift);
            db.SaveChanges();
        }

        using (var db = OpenShifts())
        {
            db.Rows.OrderBy(shift => shift.Id).AsEnumerable().Select(shift => shift.Day)
                .Should().Equal(Weekday.Friday, Weekday.Tuesday);
        }
    }

    [Fact]
    public void RejectsNamedPropertyWithoutMatchingBackingField()
    {
        using var db = new ModelContext<Shift>(
            _path, configureModel: model => model.Entity<Shift>().Property(shift => shift.Day));

        db.Invoking(context => context.Model).Should().Throw<InvalidOperationException>()
            .WithMessage("No backing field could be found*");
    }

    [Fact]
    public void DoesNotMapPropertyWithBackingFieldThatTheModelDoesNotName() => ShouldMapOnlyId<Order>();

    [Fact]
    public void DoesNotMapPropertyOfEntityWithTwoConstructorsThatTheModelDoesNotName() => ShouldMapOnlyId<Visit>();

    [Fact]
    public void DoesNotMapPropertyWithInitializerThatTheModelDoesNotName() => ShouldMapOnlyId<Draft>();

    [Fact]
    public void RejectsConstructorPropertyThatTheModelDoesNotName()
    {
        using var db = new ModelContext<Booking>();

        db.Invoking(context => context.Model).Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot bind 'day' in 'Booking(Weekday day)'*");
    }

    private static void ShouldMapOnlyId<TEntity>()
        where TEntity : class
    {
        using var db = new ModelContext<TEntity>();

        db.Model.FindEntityType(typeof(TEntity)).GetProperties().Select(property => property.Name).Should().Equal("Id");
    }

    /// <summary>Creates the table with the script of Ardalis.SmartEnum.EFCore 8.2.0, and one row as it stores it.</summary>
    private void CreateDatabaseOfUpstream()
    {
        using var connection = new SqliteConnection($"Data Source={_path}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE "Rows" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Rows" PRIMARY KEY AUTOINCREMENT,
                "Day" INTEGER NULL
            );
            INSERT INTO "Rows" ("Day") VALUES (5);
            """;
        command.ExecuteNonQuery();
    }

    private ModelContext<Order> OpenOrders() =>
        new(_path, configureModel: model => model.Entity<Order>().Property(order => order.Day));

    private ModelContext<Booking> OpenBookings() =>
        new(_path, configureModel: model => model.Entity<Booking>().Property(booking => booking.Day));

    private ModelContext<Visit> OpenVisits() =>
        new(_path, configureModel: model => model.Entity<Visit>().Property(visit => visit.Day));

    private ModelContext<Shift> OpenShifts() =>
        new(_path, configureModel: model => model.Entity<Shift>().Property(shift => shift.Day).HasField("_current"));

    private sealed class Shift
    {
        private Weekday _current = Weekday.Monday;

        public int Id { get; set; }

        public Weekday Day => _current;

        public void MoveTo(Weekday day) => _current = day;
    }

    private sealed class Order
    {
        private Weekday _day = Weekday.Monday;

        public int Id { get; set; }

        public Weekday Day => _day;

        public void MoveTo(Weekday day) => _day = day;
    }

    private sealed class Booking
    {
        public Booking(Weekday day) => Day = day;

        public int Id { get; set; }

        public Weekday Day { get; }
    }

    public sealed class Visit
    {
        public Visit(Weekday day) => Day = day;

        private Visit()
        {
        }

        public int Id { get; set; }

        public Weekday Day { get; }
    }

    public sealed class Draft
    {
        public int Id { get; set; }

        public Weekday Day { get; } = Weekday.Monday;
    }
}
