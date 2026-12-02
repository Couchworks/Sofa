using Microsoft.EntityFrameworkCore;

namespace Sofa.Flow.Data;

public sealed class FlowDb : DbContext
{
    public List<string> Names { get; } = [];
}
