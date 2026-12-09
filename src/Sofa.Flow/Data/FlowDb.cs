using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sofa.Contracts;
using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;
using Sofa.Flow.Questions;
using Sofa.Flow.WorkItems;

namespace Sofa.Flow.Data;

public sealed class FlowDb(DbContextOptions<FlowDb> options) : DbContext(options)
{
    public static readonly string Schema = SofaServices.SchemaOf(SofaServices.Flow);

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Phase> Phases => Set<Phase>();
    public DbSet<Agent> Agents => Set<Agent>();
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<WorkItemRun> WorkItemRuns => Set<WorkItemRun>();
    public DbSet<PhaseEnd> PhaseEnds => Set<PhaseEnd>();
    public DbSet<Finding> Findings => Set<Finding>();

    private const string FindingsKey = "pk_findings";

    public static void Configure(DbContextOptionsBuilder options, NpgsqlDataSource dataSource) =>
        options.UseNpgsql(dataSource, MigrationsInOwnSchema).UseSnakeCaseNamingConvention();

    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, MigrationsInOwnSchema).UseSnakeCaseNamingConvention();

    private static void MigrationsInOwnSchema(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("ef_migrations_history", Schema);

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);

        model.Entity<Project>(project =>
        {
            project.Property(p => p.Id).ValueGeneratedNever();
            project.Property(p => p.Key).HasMaxLength(ProjectRules.LongestKey);
            project.Property(p => p.Name).HasMaxLength(ProjectRules.LongestName);
            project.Property(p => p.RequestRepository).HasMaxLength(ProjectRules.LongestRepository);
            project.Property(p => p.RequestLabel).HasMaxLength(ProjectRules.LongestLabel);
            project.Property(p => p.PreviewEnvironment).HasMaxLength(ProjectRules.LongestEnvironment);
            project.Property(p => p.ValidationMode).HasConversion<string>().HasMaxLength(20).HasDefaultValue(ValidationMode.Gated);
            project.Property(p => p.KnowledgeRepository).HasMaxLength(ProjectRules.LongestRepository);
            project.Property(p => p.KnowledgeDecisionsFolder).HasMaxLength(ProjectRules.LongestPath + 1);
            project.Property(p => p.KnowledgeGlossaryFile).HasMaxLength(ProjectRules.LongestPath);
            project.HasIndex(p => new { p.WorkspaceId, p.Key }).IsUnique();
            project.Ignore(p => p.Requests);
            project.Ignore(p => p.Code);
            project.Ignore(p => p.Bound);
            project.Ignore(p => p.Knowledge);
            project.Ignore(p => p.VendorOrder);
            project.PrimitiveCollection(p => p.VendorOrderNamed).HasColumnName("vendor_order").ElementType().HasConversion<string>();
        });

        model.Entity<WorkItem>(workItem =>
        {
            workItem.Property(w => w.Id).ValueGeneratedNever();
            workItem.Property(w => w.Key).HasMaxLength(ProjectRules.LongestKey + 11);
            workItem.Property(w => w.Title).HasMaxLength(WorkItemRules.LongestTitle);
            workItem.Property(w => w.RequestRepository).HasMaxLength(ProjectRules.LongestRepository);
            workItem.Property(w => w.RequestUrl).HasMaxLength(WorkItemRules.LongestUrl);
            workItem.HasOne<Project>().WithMany().HasForeignKey(w => w.ProjectId);
            workItem.HasIndex(w => new { w.ProjectId, w.Number }).IsUnique();
            workItem.HasIndex(w => w.RequestId).IsUnique().HasFilter("parent_id is null and follows_up is null");
            workItem.HasOne<WorkItem>().WithMany().HasForeignKey(w => w.ParentId);
            workItem.HasOne<WorkItem>().WithMany().HasForeignKey(w => w.FollowsUp);
            workItem.Property(w => w.FollowedUpMerged).HasDefaultValue(false);
            workItem.Property(w => w.Covers).HasMaxLength(PlannedChildren.LongestCovers);
            workItem.Property(w => w.AcceptanceCriteria).HasDefaultValueSql("'{}'::text[]");
            workItem.Property(w => w.BlockedBy).HasDefaultValueSql("'{}'::uuid[]");
            workItem.Property(w => w.BlockedByRequests).HasDefaultValueSql("'{}'::uuid[]");
            workItem.Property(w => w.BlockersMovedUnder).HasDefaultValue(false);
            workItem.Property(w => w.State).HasConversion<string>().HasMaxLength(30);
            workItem.Property(w => w.Phase).HasConversion<string>().HasMaxLength(20);
            workItem.Property(w => w.Track).HasConversion<string>().HasMaxLength(20);
            workItem.Property(w => w.WaitingFor).HasConversion<string>().HasMaxLength(40);
            workItem.Property(w => w.WaitingBecause).HasMaxLength(WorkItemRules.LongestWhy);
            workItem.Property(w => w.PullRequestRepository).HasMaxLength(ProjectRules.LongestRepository);
            workItem.Property(w => w.PullRequestUrl).HasMaxLength(WorkItemRules.LongestUrl);
            workItem.Property(w => w.PullRequestState).HasConversion<string>().HasMaxLength(20);
            workItem.Property(w => w.PullRequestBaseBranch).HasMaxLength(255);
            workItem.Property(w => w.IntegrationBranch).HasMaxLength(255);
            workItem.Property(w => w.PreviewState).HasConversion<string>().HasMaxLength(10);
            workItem.Property(w => w.PreviewCommit).HasMaxLength(40);
            workItem.Property(w => w.PreviewAddress).HasMaxLength(2048);
            workItem.Property(w => w.PreviewDescription).HasMaxLength(500);
            workItem.Property(w => w.PreviewLogUrl).HasMaxLength(2048);
            workItem.Property(w => w.Head).HasMaxLength(40);
            workItem.Property(w => w.ShowcasingCommit).HasMaxLength(40);
            workItem.Property(w => w.ShowcasingAddress).HasMaxLength(ShowcaseLimits.LongestAddress);
            workItem.Property(w => w.Step).HasConversion<string>().HasMaxLength(20);
            workItem.Property(w => w.ValidationModeChosen).HasConversion<string>().HasMaxLength(20);
            workItem.Property(w => w.ValidatingHead).HasMaxLength(40);
            workItem.Property(w => w.AcceptedHead).HasMaxLength(40);
            workItem.Property(w => w.AcceptedByGitHubLogin).HasMaxLength(100);
            workItem.Property(w => w.Validation).HasConversion<string>().HasMaxLength(20);
            workItem.Property(w => w.Version).IsRowVersion();
            workItem.HasMany(w => w.Runs).WithOne().HasForeignKey(r => r.WorkItemId);
            workItem.HasMany(w => w.PhaseEnds).WithOne().HasForeignKey(e => e.WorkItemId);
            workItem.HasMany(w => w.Findings).WithOne().HasForeignKey(f => f.WorkItemId);
            workItem.Property(w => w.FixRounds).HasDefaultValue(0);
            workItem.Property(w => w.FixRoundsGranted).HasDefaultValue(0);
            workItem.Ignore(w => w.Request);
            workItem.Ignore(w => w.Waiting);
            workItem.Ignore(w => w.PullRequest);
            workItem.Ignore(w => w.RunsUnderWay);
            workItem.Ignore(w => w.IsAChild);
            workItem.Ignore(w => w.Split);
            workItem.Ignore(w => w.Review);
            workItem.Ignore(w => w.Discussion);
            workItem.Ignore(w => w.Merge);
            workItem.Ignore(w => w.Showcase);
            workItem.Ignore(w => w.Validate);
        });

        model.Entity<WorkItemRun>(run =>
        {
            run.HasKey(r => r.RunId);
            run.Property(r => r.RunId).ValueGeneratedNever();
            run.Property(r => r.Phase).HasConversion<string>().HasMaxLength(20);
            run.Property(r => r.EndedAs).HasMaxLength(100);
            run.HasIndex(r => new { r.WorkItemId, r.StartedAt });
            run.Property(r => r.Step).HasConversion<string>().HasMaxLength(20);
            run.Property(r => r.Outcome).HasMaxLength(40);
            run.Property(r => r.NeedsAUserBecause).HasMaxLength(WorkItemRules.LongestWhy);
            run.Property(r => r.Children).HasColumnType("jsonb")
                .HasConversion(KeptAsJson.Converter<List<PlannedChild>>(), KeptAsJson.Comparer<List<PlannedChild>>());
            run.Property(r => r.Checks).HasColumnType("jsonb")
                .HasConversion(KeptAsJson.Converter<List<ShowcaseCheck>>(), KeptAsJson.Comparer<List<ShowcaseCheck>>());
            run.Property(r => r.ShowcasedCommit).HasMaxLength(40);
            run.Property(r => r.ShowcasedAddress).HasMaxLength(ShowcaseLimits.LongestAddress);
            run.Ignore(r => r.IsUnderWay);
            run.Ignore(r => r.HasGoneWrong);
        });

        model.Entity<PhaseEnd>(end =>
        {
            end.HasKey(e => e.RunId);
            end.Property(e => e.RunId).ValueGeneratedNever();
            end.Property(e => e.Phase).HasConversion<string>().HasMaxLength(20);
            end.Property(e => e.Outcome).HasMaxLength(40);
            end.Property(e => e.Gate).HasConversion<string>().HasMaxLength(20);
            end.Property(e => e.Standing).HasConversion<string>().HasMaxLength(20);
            end.Property(e => e.Comment).HasMaxLength(WorkItemRules.LongestComment);
            end.HasIndex(e => new { e.WorkItemId, e.EndedAt });
            end.Ignore(e => e.Details);
        });

        model.Entity<Finding>(finding =>
        {
            finding.HasKey(f => new { f.WorkItemId, f.Number }).HasName(FindingsKey);
            finding.Property(f => f.Title).HasMaxLength(FindingLimits.LongestTitle);
            finding.Property(f => f.Detail).HasMaxLength(FindingLimits.LongestDetail);
            finding.Property(f => f.File).HasMaxLength(FindingLimits.LongestFile);
            finding.Property(f => f.SettledAs).HasConversion<string>().HasMaxLength(20);
            finding.Property(f => f.Reason).HasMaxLength(FindingLimits.LongestReason + 200);
            finding.Property(f => f.FollowUpUrl).HasMaxLength(WorkItemRules.LongestUrl);
            finding.Property(f => f.FollowUpKey).HasMaxLength(ProjectRules.LongestKey + 11);
            finding.Ignore(f => f.Place);
            finding.Ignore(f => f.IsAFixStillOpen);
        });

        model.Entity<Question>(question =>
        {
            question.Property(q => q.Id).ValueGeneratedNever();
            question.Property(q => q.Phase).HasConversion<string>().HasMaxLength(20);
            question.Property(q => q.Text).HasMaxLength(Contracts.Execution.RunLimits.LongestQuestion);
            question.Property(q => q.Answer).HasMaxLength(QuestionRules.LongestAnswer);
            question.HasOne<WorkItem>().WithMany().HasForeignKey(q => q.WorkItemId);
            question.HasIndex(q => new { q.WorkItemId, q.AskedAt });
            question.Ignore(q => q.IsOpen);
            question.Ignore(q => q.Details);
        });

        model.Entity<Agent>(agent =>
        {
            agent.Property(a => a.Id).ValueGeneratedNever();
            agent.Property(a => a.Name).HasMaxLength(200);
            agent.Property(a => a.Role).HasConversion<string>().HasMaxLength(20);
            agent.Property(a => a.Level).HasConversion<string>().HasMaxLength(20);
            agent.Property(a => a.PinnedVendor).HasConversion<string>().HasMaxLength(20);
            agent.Property(a => a.Instructions).HasMaxLength(ProjectRules.LongestInstructions);
            agent.Property(a => a.Registration).HasConversion<string>().HasMaxLength(20);
            agent.Property(a => a.RegistrationRefusedBecause).HasMaxLength(1000);
            agent.HasOne<Project>().WithMany().HasForeignKey(a => a.ProjectId);
            agent.HasAlternateKey(a => new { a.ProjectId, a.Id });
        });

        model.Entity<Phase>(phase =>
        {
            phase.HasKey(p => new { p.ProjectId, p.Name });
            phase.Property(p => p.Name).HasConversion<string>().HasMaxLength(20);
            phase.Property(p => p.Pattern).HasConversion<string>().HasMaxLength(20);
            phase.Property(p => p.Gate).HasConversion<string>().HasMaxLength(20);
            phase.Property(p => p.Sandbox).HasConversion<string>().HasMaxLength(20);
            phase.Property(p => p.Instructions).HasMaxLength(ProjectRules.LongestInstructions);
            phase.HasOne<Project>().WithMany().HasForeignKey(p => p.ProjectId);
            phase.HasOne<Agent>().WithMany()
                .HasForeignKey(p => new { p.ProjectId, p.CastAgentId })
                .HasPrincipalKey(a => new { a.ProjectId, a.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
