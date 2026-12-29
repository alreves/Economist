using Economist.Outbox;
using ActualServiceQuantities.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.DataAccess;

public class ActualServiceQuantitiesDbContext : DbContext, IOutboxDbContext
{
    public ActualServiceQuantitiesDbContext(
        DbContextOptions<ActualServiceQuantitiesDbContext> options)
        : base(options)
    {
    }

    public DbSet<ProvidedService> ProvidedServices => Set<ProvidedService>();

    public DbSet<ActualServiceQuantityDocument> ActualServiceQuantityDocuments =>
        Set<ActualServiceQuantityDocument>();

    public DbSet<ActualServiceQuantityLine> ActualServiceQuantityLines =>
        Set<ActualServiceQuantityLine>();

    public DbSet<DocumentIdSequence> DocumentIdSequences => Set<DocumentIdSequence>();

    public DbSet<DocumentNumberSequence> DocumentNumberSequences => Set<DocumentNumberSequence>();

    public DbSet<DocumentNumberRegistry> DocumentNumberRegistries => Set<DocumentNumberRegistry>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProvidedService>(entity =>
        {
            entity.ToTable("ProvidedServices");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.ParentId);
        });

        modelBuilder.Entity<ActualServiceQuantityDocument>(entity =>
        {
            entity.ToTable("ActualServiceQuantityDocuments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Id).HasColumnType("numeric(20,0)");
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.SourceSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.ProvidedServiceName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.HasOne(x => x.ProvidedService)
                .WithMany()
                .HasForeignKey(x => x.ProvidedServiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PeriodMonth);
            entity.HasIndex(x => x.SourceSubdivisionId);
            entity.HasIndex(x => x.ProvidedServiceId);
        });

        modelBuilder.Entity<ActualServiceQuantityLine>(entity =>
        {
            entity.ToTable("ActualServiceQuantityLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.RecipientSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Quantity).HasColumnType("numeric(18,4)");
            entity.HasOne(x => x.Document)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.DocumentId);
            entity.HasIndex(x => x.RecipientSubdivisionId);
            entity.HasIndex(x => new { x.DocumentId, x.RecipientSubdivisionId }).IsUnique();
            entity.HasIndex(x => new
                {
                    x.SourceSubdivisionId,
                    x.PeriodMonth,
                    x.RecipientSubdivisionId
                })
                .IsUnique()
                .HasDatabaseName("UX_ActualServiceQuantityLines_SourceMonthRecipient");
        });

        modelBuilder.Entity<DocumentIdSequence>(entity =>
        {
            entity.ToTable("DocumentIdSequences");
            entity.HasKey(x => x.DocumentType);
            entity.Property(x => x.DocumentType).HasConversion<int>();
            entity.Property(x => x.LastValue).IsConcurrencyToken();
            entity.Property(x => x.LastValue).HasColumnType("numeric(20,0)");
        });

        modelBuilder.Entity<DocumentNumberSequence>(entity =>
        {
            entity.ToTable("DocumentNumberSequences");
            entity.HasKey(x => new { x.Year, x.Prefix });
            entity.Property(x => x.Prefix).IsRequired().HasMaxLength(2);
            entity.Property(x => x.LastValue).IsConcurrencyToken();
        });

        modelBuilder.Entity<DocumentNumberRegistry>(entity =>
        {
            entity.ToTable("DocumentNumberRegistries");
            entity.HasKey(x => x.DocumentId);
            entity.Property(x => x.DocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.DocumentType).HasConversion<int>();
            entity.Property(x => x.Prefix).IsRequired().HasMaxLength(2);
            entity.Property(x => x.Number).IsRequired().HasMaxLength(12);
            entity.HasIndex(x => new { x.Year, x.Number }).IsUnique();
        });

        modelBuilder.ConfigureOutbox();
    }
}
