using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace LeanEnum.EFCore.IntegrationTests;

/// <summary>A context with one entity type and the model configuration of one test.</summary>
internal sealed class ModelContext<TEntity> : Microsoft.EntityFrameworkCore.DbContext
    where TEntity : class
{
    private readonly string _dataSource;
    private readonly Action<ModelConfigurationBuilder> _configureConventions;
    private readonly Action<ModelBuilder> _configureModel;

    public ModelContext(
        string dataSource = ":memory:",
        Action<ModelConfigurationBuilder> configureConventions = null,
        Action<ModelBuilder> configureModel = null)
    {
        _dataSource = dataSource;
        _configureConventions = configureConventions ?? (conventions => conventions.ConfigureSmartEnum());
        _configureModel = configureModel;
    }

    public DbSet<TEntity> Rows { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlite($"Data Source={_dataSource}").ReplaceService<IModelCacheKeyFactory, NoCacheKeyFactory>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        _configureConventions(configurationBuilder);

    protected override void OnModelCreating(ModelBuilder modelBuilder) => _configureModel?.Invoke(modelBuilder);

    private sealed class NoCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(Microsoft.EntityFrameworkCore.DbContext context, bool designTime) => new();
    }
}
