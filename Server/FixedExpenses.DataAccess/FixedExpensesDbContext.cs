using FixedExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace FixedExpenses.DataAccess;

public class FixedExpensesDbContext : DbContext
{
    public FixedExpensesDbContext(DbContextOptions<FixedExpensesDbContext> options)
        : base(options)
    {
    }

    public DbSet<ConditionallyFixedExpenseDocument> ConditionallyFixedExpenseDocuments =>
        Set<ConditionallyFixedExpenseDocument>();

    public DbSet<ConditionallyFixedExpenseAllocation> ConditionallyFixedExpenseAllocations =>
        Set<ConditionallyFixedExpenseAllocation>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<DocumentIdSequence> DocumentIdSequences => Set<DocumentIdSequence>();

    public DbSet<DocumentNumberSequence> DocumentNumberSequences => Set<DocumentNumberSequence>();

    public DbSet<DocumentNumberRegistry> DocumentNumberRegistries => Set<DocumentNumberRegistry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ConditionallyFixedExpenseDocument>(entity =>
        {
            entity.ToTable(
                "ConditionallyFixedExpenseDocuments",
                table => table.HasCheckConstraint(
                    "CK_ConditionallyFixedExpenseDocuments_TotalAmount",
                    "\"TotalAmount\" > 0"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Id).HasColumnType("numeric(20,0)");
            entity.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.OperationDate).HasColumnType("date");
            entity.Property(x => x.ArticleName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.CharacteristicName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.CharacteristicUnit).HasMaxLength(50);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.HasIndex(x => x.OperationDate);
            entity.HasIndex(x => x.ArticleId);
            entity.HasIndex(x => x.CharacteristicId);
        });

        modelBuilder.Entity<ConditionallyFixedExpenseAllocation>(entity =>
        {
            entity.ToTable(
                "ConditionallyFixedExpenseAllocations",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_ConditionallyFixedExpenseAllocations_CharacteristicValue",
                        "\"CharacteristicValue\" > 0");
                    table.HasCheckConstraint(
                        "CK_ConditionallyFixedExpenseAllocations_Amount",
                        "\"Amount\" > 0");
                });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.SubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.CharacteristicValue).HasPrecision(28, 8);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasOne(x => x.Document)
                .WithMany(x => x.Allocations)
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.DocumentId);
            entity.HasIndex(x => x.SubdivisionId);
            entity.HasIndex(x => new { x.DocumentId, x.SubdivisionId }).IsUnique();
        });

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
    }
}
