using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sofa.Contracts;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.Reading;

namespace Sofa.Knowledge.Data;

public sealed class KnowledgeDb(DbContextOptions<KnowledgeDb> options) : DbContext(options)
{
    public static readonly string Schema = SofaServices.SchemaOf(SofaServices.Knowledge);

    public DbSet<KeptBinding> Bindings => Set<KeptBinding>();
    public DbSet<HeadRead> Reads => Set<HeadRead>();

    public static void Configure(DbContextOptionsBuilder options, NpgsqlDataSource dataSource) =>
        options.UseNpgsql(dataSource, MigrationsInOwnSchema).UseSnakeCaseNamingConvention();

    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, MigrationsInOwnSchema).UseSnakeCaseNamingConvention();

    private static void MigrationsInOwnSchema(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("ef_migrations_history", Schema);

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);

        model.Entity<KeptBinding>(binding =>
        {
            binding.HasKey(b => b.ProjectId);
            binding.Property(b => b.ProjectId).ValueGeneratedNever();
            binding.Property(b => b.ProjectKey).HasMaxLength(10);
            binding.Property(b => b.Repository).HasMaxLength(140);
            binding.Property(b => b.DecisionsFolder).HasMaxLength(256);
            binding.Property(b => b.GlossaryFile).HasMaxLength(255);
            binding.HasIndex(b => new { b.WorkspaceId, b.ConnectionId });
        });

        model.Entity<HeadRead>(read =>
        {
            read.HasKey(r => r.ProjectId);
            read.Property(r => r.ProjectId).ValueGeneratedNever();
            read.Property(r => r.Repository).HasMaxLength(140);
            read.Property(r => r.DecisionsFolder).HasMaxLength(256);
            read.Property(r => r.GlossaryFile).HasMaxLength(255);
            read.Property(r => r.Commit).HasMaxLength(40);
            read.ComplexCollection(r => r.Decisions, decisions => decisions.ToJson());
        });
    }
}
