using ActualServiceQuantitiesRegister.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantitiesRegister.DataAccess;

public class ActualServiceQuantitiesRegisterDbContext : DbContext
{
    public ActualServiceQuantitiesRegisterDbContext(
        DbContextOptions<ActualServiceQuantitiesRegisterDbContext> options)
        : base(options)
    {
    }

    public DbSet<ActualServiceQuantityRegisterEntry> Entries =>
        Set<ActualServiceQuantityRegisterEntry>();

    public DbSet<ActualServiceQuantityRegisterProjectionState> ProjectionStates =>
        Set<ActualServiceQuantityRegisterProjectionState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ActualServiceQuantityRegisterEntry>(entity =>
        {
            entity.ToTable("ActualServiceQuantityRegisterEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceDocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.SourceDocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.SourceSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.ProvidedServiceName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.RecipientSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Quantity).HasPrecision(18, 4);
            entity.HasIndex(x => x.PeriodMonth);
            entity.HasIndex(x => x.SourceDocumentId);
            entity.HasIndex(x => new { x.SourceDocumentId, x.RecipientSubdivisionId })
                .IsUnique();
            entity.HasIndex(x => new { x.SourceSubdivisionId, x.PeriodMonth });
            entity.HasIndex(x => new { x.RecipientSubdivisionId, x.PeriodMonth });
        });

        modelBuilder.Entity<ActualServiceQuantityRegisterProjectionState>(entity =>
        {
            entity.ToTable("ActualServiceQuantityRegisterProjectionStates");
            entity.HasKey(x => x.SourceDocumentId);
            entity.Property(x => x.SourceDocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.SourceDocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.LastEventId).IsConcurrencyToken();
        });
    }
}
