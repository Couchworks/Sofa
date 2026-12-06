using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sofa.Code.Bindings;
using Sofa.Code.MergeQueue;
using Sofa.Code.Previews;
using Sofa.Code.Publishes;
using Sofa.Code.PullRequests;
using Sofa.Code.Pushes;
using Sofa.Code.Repositories;
using Sofa.Contracts;

namespace Sofa.Code.Data;

public sealed class CodeDb(DbContextOptions<CodeDb> options) : DbContext(options)
{
    public static readonly string Schema = SofaServices.SchemaOf(SofaServices.Code);

    public DbSet<CodeBinding> Bindings => Set<CodeBinding>();

    public DbSet<RepositoryGrant> Grants => Set<RepositoryGrant>();

    public DbSet<KeptPullRequest> PullRequests => Set<KeptPullRequest>();

    public DbSet<PushByCode> PushesByCode => Set<PushByCode>();

    public DbSet<QueuedMerge> MergeQueue => Set<QueuedMerge>();

    public DbSet<IntegrationBranchUnderMerge> IntegrationBranchesUnderMerge => Set<IntegrationBranchUnderMerge>();

    public DbSet<KeptPreviewStatus> PreviewStatuses => Set<KeptPreviewStatus>();

    public DbSet<KeptPublish> Publishes => Set<KeptPublish>();

    public static void Configure(DbContextOptionsBuilder options, NpgsqlDataSource dataSource) =>
        options.UseNpgsql(dataSource, MigrationsInOwnSchema).UseSnakeCaseNamingConvention();

    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, MigrationsInOwnSchema).UseSnakeCaseNamingConvention();

    private static void MigrationsInOwnSchema(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("ef_migrations_history", Schema);

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);

        model.Entity<CodeBinding>(binding =>
        {
            binding.ToTable("bindings");
            binding.HasKey(b => b.ProjectId);
            binding.Property(b => b.ProjectKey).HasMaxLength(10);
            binding.Property(b => b.PreviewEnvironment).HasMaxLength(255);
            binding.HasIndex(b => new { b.WorkspaceId, b.ProjectKey });
            binding.HasIndex(b => b.ConnectionId);
        });

        model.Entity<RepositoryGrant>(grant =>
        {
            grant.ToTable("repository_grants");
            grant.HasKey(g => g.RunId);
            grant.Property(g => g.Access).HasConversion<string>().HasMaxLength(30);
            grant.Property(g => g.OwnBranch).HasMaxLength(255);
            grant.Property(g => g.AlsoPushes).HasDefaultValueSql("'{}'::text[]");
            grant.HasIndex(g => new { g.WorkspaceId, g.ExpiresAt });
        });

        model.Entity<KeptPullRequest>(pull =>
        {
            pull.ToTable("pull_requests");
            pull.Property(p => p.Id).ValueGeneratedNever();
            pull.Property(p => p.ProjectKey).HasMaxLength(10);
            pull.Property(p => p.WorkItemKey).HasMaxLength(21);
            pull.Property(p => p.Repository).HasMaxLength(140);
            pull.Property(p => p.Title).HasMaxLength(1024);
            pull.Property(p => p.Url).HasMaxLength(500);
            pull.Property(p => p.HeadBranch).HasMaxLength(255);
            pull.Property(p => p.BaseBranch).HasMaxLength(255);
            pull.Property(p => p.DefaultBranch).HasMaxLength(255);
            pull.Property(p => p.State).HasConversion<string>().HasMaxLength(20);
            pull.Property(p => p.HeadSha).HasMaxLength(40);
            pull.Property(p => p.DeploymentsReadOfCommit).HasMaxLength(40);
            pull.Ignore(p => p.AsRead);
            pull.Ignore(p => p.Merger);
            pull.Property(p => p.MergedByLogin).HasMaxLength(100);
            pull.HasIndex(p => new { p.ProjectId, p.Repository, p.Number }).IsUnique();
            pull.HasIndex(p => new { p.ProjectId, p.WorkItemKey });
        });

        model.Entity<IntegrationBranchUnderMerge>(making =>
        {
            making.ToTable("integration_branches_under_merge");
            making.Property(m => m.Id).ValueGeneratedNever();
            making.Property(m => m.Repository).HasMaxLength(140);
            making.Property(m => m.Branch).HasMaxLength(255);
            making.HasIndex(m => m.Repository);
        });

        model.Entity<PushByCode>(made =>
        {
            made.ToTable("pushes_by_code");
            made.Property(u => u.Id).ValueGeneratedNever();
            made.Property(u => u.Repository).HasMaxLength(140);
            made.Property(u => u.Ref).HasMaxLength(255);
            made.Property(u => u.LeavesItAt).HasMaxLength(40);
            made.Property(u => u.Why).HasConversion<string>().HasMaxLength(30);
            made.HasIndex(u => u.Ref);
        });

        model.Entity<QueuedMerge>(queued =>
        {
            queued.ToTable("merge_queue");
            queued.Property(q => q.Id).ValueGeneratedNever();
            queued.Property(q => q.Repository).HasMaxLength(140);
            queued.Property(q => q.WorkItemKey).HasMaxLength(21);
            queued.Property(q => q.IntoBranch).HasMaxLength(255);
            queued.Property(q => q.ExpectedHead).HasMaxLength(40);
            queued.Property(q => q.MainBranchAt).HasMaxLength(40);
            queued.Property(q => q.Version).IsRowVersion();
            queued.HasIndex(q => new { q.ProjectId, q.Repository, q.Number }).IsUnique();
            queued.HasIndex(q => new { q.Repository, q.IntoBranch }).IsUnique().HasFilter("merging_since is not null");
        });

        model.Entity<KeptPreviewStatus>(status =>
        {
            status.ToTable("preview_statuses");
            status.Property(s => s.Id).ValueGeneratedNever();
            status.Property(s => s.Repository).HasMaxLength(140);
            status.Property(s => s.Environment).HasMaxLength(255);
            status.Property(s => s.Commit).HasMaxLength(40);
            status.Property(s => s.State).HasMaxLength(20);
            status.Property(s => s.Address).HasMaxLength(2048);
            status.Property(s => s.LogUrl).HasMaxLength(2048);
            status.Property(s => s.Description).HasMaxLength(500);
            status.HasIndex(s => new { s.Repository, s.Environment, s.Commit }).IsUnique();
        });

        model.Entity<KeptPublish>(publish =>
        {
            publish.ToTable("publishes");
            publish.Property(p => p.Id).ValueGeneratedNever();
            publish.Property(p => p.Repository).HasMaxLength(140);
            publish.Property(p => p.WorkItemKey).HasMaxLength(21);
            publish.Property(p => p.Branch).HasMaxLength(255);
            publish.Property(p => p.FromHead).HasMaxLength(40);
            publish.Property(p => p.Commit).HasMaxLength(40);
            publish.Property(p => p.Title).HasMaxLength(1024);
            publish.Property(p => p.State).HasConversion<string>().HasMaxLength(20);
            publish.Property(p => p.Url).HasMaxLength(500);
            publish.Property(p => p.Version).IsRowVersion();
            publish.HasIndex(p => new { p.Repository, p.Number });
        });
    }
}
