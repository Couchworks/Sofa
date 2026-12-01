using Microsoft.EntityFrameworkCore;

namespace Sofa.Flow.Labels;

public sealed class LabelsDb : DbContext
{
    public List<string> Names { get; } = [];
}
