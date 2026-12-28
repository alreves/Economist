using IncomeExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace IncomeExpenses.DataAccess;

public class IncomeExpensesDbContext : DbContext
{
    public IncomeExpensesDbContext(DbContextOptions<IncomeExpensesDbContext> options)
        : base(options)
    {
    }

    public DbSet<IncomeExpensesInput> IncomeExpensesInputs => Set<IncomeExpensesInput>();

    public DbSet<IncomeExpensesInputLine> IncomeExpensesInputLines => Set<IncomeExpensesInputLine>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbSet<DocumentIdSequence> DocumentIdSequences => Set<DocumentIdSequence>();

    public DbSet<DocumentNumberSequence> DocumentNumberSequences => Set<DocumentNumberSequence>();

    public DbSet<DocumentNumberRegistry> DocumentNumberRegistries => Set<DocumentNumberRegistry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<IncomeExpensesInput>(entity =>
        {
            entity.ToTable(
                "IncomeExpensesInputs",
                table => table.HasCheckConstraint(
                    "CK_IncomeExpensesInputs_TypeId",
                    "\"TypeId\" IN (1, 2)"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Id).HasColumnType("numeric(20,0)");
            entity.Property(x => x.TypeId).HasConversion<int>();
            entity.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.SubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.Property(x => x.OperationDate).HasColumnType("date");
            entity.HasIndex(x => x.OperationDate);
            entity.HasIndex(x => new { x.TypeId, x.OperationDate });
            entity.HasIndex(x => new { x.SubdivisionId, x.OperationDate });
        });

        modelBuilder.Entity<IncomeExpensesInputLine>(entity =>
        {
            entity.ToTable(
                "IncomeExpensesInputLines",
                table => table.HasCheckConstraint(
                    "CK_IncomeExpensesInputLines_Amount",
                    "\"Amount\" > 0"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.InputId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.ArticleName).IsRequired().HasMaxLength(200);
            entity.HasOne(x => x.Input)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.InputId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.InputId);
            entity.HasIndex(x => x.ArticleId);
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
