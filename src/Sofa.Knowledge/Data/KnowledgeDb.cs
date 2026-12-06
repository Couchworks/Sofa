using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sofa.Contracts;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.Proposals;
using Sofa.Knowledge.Publishing;
using Sofa.Knowledge.Reading;

namespace Sofa.Knowledge.Data;

public sealed class KnowledgeDb(DbContextOptions<KnowledgeDb> options) : DbContext(options)
{
    public static readonly string Schema = SofaServices.SchemaOf(SofaServices.Knowledge);

    public DbSet<KeptBinding> Bindings => Set<KeptBinding>();
    public DbSet<HeadRead> Reads => Set<HeadRead>();
    public DbSet<KeptProposal> Proposals => Set<KeptProposal>();
    public DbSet<PlansGate> PlansGates => Set<PlansGate>();
    public DbSet<Publish> Publishes => Set<Publish>();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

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

        model.Entity<KeptProposal>(proposal =>
        {
            proposal.Property(p => p.Id).ValueGeneratedNever();
            proposal.Property(p => p.WorkItemKey).HasMaxLength(21);
            proposal.Property(p => p.Phase).HasConversion<string>().HasMaxLength(20);
            proposal.Property(p => p.State).HasConversion<string>().HasMaxLength(20);
            proposal.Property(p => p.Reason).HasMaxLength(ProposalRules.LongestText);
            proposal.Property(p => p.PullRequestUrl).HasMaxLength(500);
            proposal.Property(p => p.Decision).HasColumnType("jsonb").HasConversion(
                decision => JsonSerializer.Serialize(decision, Json), json => JsonSerializer.Deserialize<ProposedDecision>(json, Json));
            proposal.Property(p => p.Term).HasColumnType("jsonb").HasConversion(
                term => JsonSerializer.Serialize(term, Json), json => JsonSerializer.Deserialize<ProposedTerm>(json, Json));
            proposal.HasIndex(p => new { p.WorkspaceId, p.WorkItemId });
            proposal.HasIndex(p => new { p.WorkspaceId, p.RunId });
            proposal.HasIndex(p => p.ProjectId);
            proposal.HasIndex(p => new { p.WorkspaceId, p.WorkItemId, p.WaitsAtTheGate });
        });

        model.Entity<PlansGate>(gate =>
        {
            gate.HasKey(g => g.WorkItemId);
            gate.Property(g => g.WorkItemId).ValueGeneratedNever();
            gate.Property(g => g.Outcome).HasConversion<string>().HasMaxLength(20);
            gate.Property(g => g.Version).IsRowVersion();
        });

        model.Entity<Publish>(publish =>
        {
            publish.Property(p => p.Id).ValueGeneratedNever();
            publish.Property(p => p.WorkItemKey).HasMaxLength(21);
            publish.Property(p => p.State).HasConversion<string>().HasMaxLength(20);
            publish.Property(p => p.Title).HasMaxLength(1024);
            publish.Property(p => p.FromHead).HasMaxLength(40);
            publish.Property(p => p.PullRequestUrl).HasMaxLength(500);
            publish.Property(p => p.Version).IsRowVersion();
            publish.ComplexCollection(p => p.Paths, paths => paths.ToJson());
            publish.HasIndex(p => new { p.WorkspaceId, p.WorkItemId });
        });
    }
}
