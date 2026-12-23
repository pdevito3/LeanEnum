using Microsoft.EntityFrameworkCore;
using LeanEnum.EFCore.IntegrationTests.Entities;

namespace LeanEnum.EFCore.IntegrationTests.DbContext1
{
    /// <summary>
    /// This DbContext configures SmartEnum via the ConfigureConventions extension method.
    /// </summary>
    public class TestDbContext2 : Microsoft.EntityFrameworkCore.DbContext
    {
        public TestDbContext2(DbContextOptions<TestDbContext2> options) : base(options)
        { }

        public TestDbContext2()
        {
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.ConfigureSmartEnum();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new SomeEntity.Configuration());
        }

        public DbSet<SomeEntity> SomeEntities { get; set; }
    }
}