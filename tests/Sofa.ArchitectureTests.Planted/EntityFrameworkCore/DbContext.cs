namespace Microsoft.EntityFrameworkCore;

public abstract class DbContext
{
    public virtual Task<int> SaveChangesAsync(CancellationToken cancellation = default) => Task.FromResult(0);
}
