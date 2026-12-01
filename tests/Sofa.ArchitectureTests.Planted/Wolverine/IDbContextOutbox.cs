using Microsoft.EntityFrameworkCore;

namespace Wolverine.EntityFrameworkCore;

public interface IDbContextOutbox<out TDb> : IMessageBus
    where TDb : DbContext
{
    TDb DbContext { get; }

    Task SaveChangesAndFlushMessagesAsync(CancellationToken cancellation = default);
}
