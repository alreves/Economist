using Microsoft.EntityFrameworkCore;

namespace Economist.Outbox;

public static class OutboxModelBuilderExtensions
{
    public static ModelBuilder ConfigureOutbox(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Topic).IsRequired().HasMaxLength(200);
            entity.Property(x => x.MessageKey).IsRequired().HasMaxLength(300);
            entity.Property(x => x.MessageType).IsRequired().HasMaxLength(300);
            entity.Property(x => x.Payload).IsRequired().HasColumnType("jsonb");
            entity.Property(x => x.LastError).HasMaxLength(4000);
            entity.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });
        });
        return modelBuilder;
    }
}
