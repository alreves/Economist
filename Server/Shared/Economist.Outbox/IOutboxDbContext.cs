using Microsoft.EntityFrameworkCore;

namespace Economist.Outbox;

public interface IOutboxDbContext
{
    DbSet<OutboxMessage> OutboxMessages { get; }
}
