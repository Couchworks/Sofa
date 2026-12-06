using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sofa.Knowledge.Data;

public sealed class KnowledgeDbAtDesignTime : IDesignTimeDbContextFactory<KnowledgeDb>
{
    private const string OnlyForGeneratingMigrations = "Host=localhost;Database=sofa";

    public KnowledgeDb CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KnowledgeDb>();
        KnowledgeDb.Configure(options, OnlyForGeneratingMigrations);
        return new KnowledgeDb(options.Options);
    }
}
