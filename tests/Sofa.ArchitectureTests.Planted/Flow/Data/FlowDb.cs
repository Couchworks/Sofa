using Microsoft.EntityFrameworkCore;
using Sofa.Flow.Labels;

namespace Sofa.Flow.Data;

public sealed class FlowDb : DbContext
{
    public List<string> Names { get; } = [];

    public DbSet<Label> Labels { get; } = [];
}
