using System.ComponentModel.DataAnnotations;
using System.Linq;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Xunit;

namespace LeanEnum.EFCore.IntegrationTests;

public class PropertyDiscoveryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SavesAndQueriesEachKindOfProperty(bool useConventions)
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using (var db = new ShiftContext(connection, useConventions))
        {
            db.Database.EnsureCreated();
            db.Add(new NightShift { Start = Weekday.Monday, End = Weekday.Tuesday, Bonus = TestStringEnum.Two, Ignored = Weekday.Friday, Text = Weekday.Sunday });
            db.Add(new Shift { Start = Weekday.Friday, Text = Weekday.Friday });
            db.SaveChanges();
        }

        using (var db = new ShiftContext(connection, useConventions))
        {
            var shift = db.Shifts.Single(s => s.Start == Weekday.Monday);

            shift.End.Should().BeSameAs(Weekday.Tuesday);
            shift.Text.Should().BeSameAs(Weekday.Sunday);
            shift.Ignored.Should().BeNull();
            shift.Today.Should().BeSameAs(Weekday.Wednesday);
            shift.Should().BeOfType<NightShift>().Which.Bonus.Should().BeSameAs(TestStringEnum.Two);
            db.Shifts.Single(s => s.Start == Weekday.Friday).End.Should().BeNull();
            db.Database.SqlQueryRaw<string>("SELECT Text AS Value FROM Shifts ORDER BY Id").ToList()
                .Should().Equal("Sunday", "Friday");
            db.Model.GetEntityTypes().Select(e => e.ClrType).Should().BeEquivalentTo(new[] { typeof(Shift), typeof(NightShift), typeof(Task), typeof(TaskRow) });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FindsEnumsThatReferToOtherEnums(bool useConventions)
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = new ShiftContext(connection, useConventions);
        db.Database.EnsureCreated();
        db.Add(new Task { Priority = Priority.High, Fallback = Priority.Low });
        db.SaveChanges();

        var row = db.Set<TaskRow>().Single();

        row.Priority.Should().BeSameAs(Priority.High);
        row.Fallback.Should().BeSameAs(Priority.Low);
    }

    public class Task
    {
        public int Id { get; set; }

        public Priority Priority { get; set; }

        public Priority Fallback { get; set; }
    }

    [Keyless]
    public class TaskRow
    {
        public Priority Priority { get; set; }

        public Priority Fallback { get; set; }
    }

    public sealed class Priority : SmartEnum<Priority, string>
    {
        public static readonly Priority Low = new(nameof(Low), "L");
        public static readonly Priority High = new(nameof(High), "H");

        private Priority(string name, string value) : base(name, value)
        {
        }

        public Priority Next { get; init; }

        public Weekday Deadline { get; init; }
    }

    public class Shift
    {
        public int Id { get; set; }

        [Required]
        public Weekday Start { get; set; }

        public Weekday End { get; set; }

        public Weekday Ignored { get; set; }

        public Weekday Text { get; set; }

        public Weekday Today => Weekday.Wednesday;
    }

    public class NightShift : Shift
    {
        public TestStringEnum Bonus { get; set; }
    }

    private sealed class ShiftContext : Microsoft.EntityFrameworkCore.DbContext
    {
        private readonly SqliteConnection _connection;
        private readonly bool _useConventions;

        public ShiftContext(SqliteConnection connection, bool useConventions)
        {
            _connection = connection;
            _useConventions = useConventions;
        }

        public DbSet<Shift> Shifts { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseSqlite(_connection).ReplaceService<IModelCacheKeyFactory, CacheKeyFactory>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            if (_useConventions)
                configurationBuilder.ConfigureSmartEnum();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Shift>().Ignore(s => s.Ignored);
            modelBuilder.Entity<NightShift>();
            modelBuilder.Entity<Task>();
            modelBuilder.Entity<TaskRow>().ToView("Task");
            if (!_useConventions)
                modelBuilder.ConfigureSmartEnum();
            modelBuilder.Entity<Shift>().Property(s => s.Text)
                .HasConversion(day => day.Name, name => Weekday.FromName(name, false));
        }

        private sealed class CacheKeyFactory : IModelCacheKeyFactory
        {
            public object Create(Microsoft.EntityFrameworkCore.DbContext context, bool designTime) =>
                (((ShiftContext)context)._useConventions, designTime);
        }
    }
}
