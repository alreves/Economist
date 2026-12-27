using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.DataAccess;

public class EconomistDbContext : DbContext
{
    public EconomistDbContext(DbContextOptions<EconomistDbContext> options)
        : base(options)
    {
    }

    public DbSet<Subdivision> Subdivisions => Set<Subdivision>();

    public DbSet<IncomeExpensesItem> IncomeExpensesItems => Set<IncomeExpensesItem>();

    public DbSet<IncomeExpensesInput> IncomeExpensesInputs => Set<IncomeExpensesInput>();

    public DbSet<IncomeExpensesInputLine> IncomeExpensesInputLines => Set<IncomeExpensesInputLine>();

    public DbSet<IncomeExpensesRegisterEntry> IncomeExpensesRegisterEntries => Set<IncomeExpensesRegisterEntry>();

    public DbSet<SubdivisionCharacteristic> SubdivisionCharacteristics => Set<SubdivisionCharacteristic>();

    public DbSet<SubdivisionCharacteristicDocument> SubdivisionCharacteristicDocuments => Set<SubdivisionCharacteristicDocument>();

    public DbSet<SubdivisionCharacteristicDocumentLine> SubdivisionCharacteristicDocumentLines => Set<SubdivisionCharacteristicDocumentLine>();

    public DbSet<SubdivisionCharacteristicRegisterEntry> SubdivisionCharacteristicRegisterEntries => Set<SubdivisionCharacteristicRegisterEntry>();

    public DbSet<SubdivisionTaskPerformanceDocument> SubdivisionTaskPerformanceDocuments => Set<SubdivisionTaskPerformanceDocument>();

    public DbSet<SubdivisionTaskPerformanceRecipient> SubdivisionTaskPerformanceRecipients => Set<SubdivisionTaskPerformanceRecipient>();

    public DbSet<UserSetting> UserSettings => Set<UserSetting>();

    public DbSet<ConditionallyFixedExpenseDocument> ConditionallyFixedExpenseDocuments => Set<ConditionallyFixedExpenseDocument>();

    public DbSet<ConditionallyFixedExpenseAllocation> ConditionallyFixedExpenseAllocations => Set<ConditionallyFixedExpenseAllocation>();

    public DbSet<DocumentIdSequence> DocumentIdSequences => Set<DocumentIdSequence>();

    public DbSet<DocumentNumberSequence> DocumentNumberSequences => Set<DocumentNumberSequence>();

    public DbSet<DocumentNumberRegistry> DocumentNumberRegistries => Set<DocumentNumberRegistry>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Subdivision>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.Property(x => x.IsFolder).IsRequired();
            entity.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.Name).IsUnique();
            entity.HasIndex(x => x.ParentId);
        });

        modelBuilder.Entity<IncomeExpensesItem>(entity =>
        {
            entity.ToTable("IncomeExpensesItems");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.IsFolder).IsRequired();
            entity.Property(x => x.TypeId)
                .HasColumnName("type_id")
                .HasConversion<int?>();
            entity.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.ParentId);
        });

        modelBuilder.Entity<IncomeExpensesInput>(entity =>
        {
            entity.ToTable(
                "IncomeExpensesInputs",
                table => table.HasCheckConstraint("CK_IncomeExpensesInputs_TypeId", "\"TypeId\" IN (1, 2)"));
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
                table => table.HasCheckConstraint("CK_IncomeExpensesInputLines_Amount", "\"Amount\" > 0"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.InputId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasOne(x => x.Input)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.InputId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Article)
                .WithMany()
                .HasForeignKey(x => x.ArticleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.InputId);
            entity.HasIndex(x => x.ArticleId);
        });

        modelBuilder.Entity<IncomeExpensesRegisterEntry>(entity =>
        {
            entity.ToTable(
                "IncomeExpensesRegisterEntries",
                table =>
                {
                    table.HasCheckConstraint("CK_IncomeExpensesRegisterEntries_Amount", "\"Amount\" > 0");
                    table.HasCheckConstraint(
                        "CK_IncomeExpensesRegisterEntries_Source",
                        "(\"DocumentType\" = 1 AND \"InputLineId\" IS NOT NULL AND \"ConditionallyFixedExpenseAllocationId\" IS NULL) OR (\"DocumentType\" = 2 AND \"InputLineId\" IS NULL AND \"ConditionallyFixedExpenseAllocationId\" IS NOT NULL)");
                });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentType).HasConversion<int>();
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.OperationDate).HasColumnType("date");
            entity.Property(x => x.TypeId).HasConversion<int>();
            entity.Property(x => x.SubdivisionName).IsRequired().HasMaxLength(200);
            entity.HasOne(x => x.InputLine)
                .WithOne(x => x.RegisterEntry)
                .HasForeignKey<IncomeExpensesRegisterEntry>(x => x.InputLineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ConditionallyFixedExpenseAllocation)
                .WithOne(x => x.RegisterEntry)
                .HasForeignKey<IncomeExpensesRegisterEntry>(x => x.ConditionallyFixedExpenseAllocationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Article)
                .WithMany()
                .HasForeignKey(x => x.ArticleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.InputLineId).IsUnique();
            entity.HasIndex(x => x.ConditionallyFixedExpenseAllocationId).IsUnique();
            entity.HasIndex(x => x.OperationDate);
            entity.HasIndex(x => new { x.ArticleId, x.OperationDate });
            entity.HasIndex(x => new { x.SubdivisionId, x.OperationDate });
        });

        modelBuilder.Entity<SubdivisionCharacteristic>(entity =>
        {
            entity.ToTable("SubdivisionCharacteristics");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Unit).HasMaxLength(50);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<SubdivisionCharacteristicDocument>(entity =>
        {
            entity.ToTable("SubdivisionCharacteristicDocuments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Id).HasColumnType("numeric(20,0)");
            entity.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.Property(x => x.EffectiveDate).HasColumnType("date");
            entity.HasIndex(x => x.EffectiveDate);
        });

        modelBuilder.Entity<SubdivisionCharacteristicDocumentLine>(entity =>
        {
            entity.ToTable("SubdivisionCharacteristicDocumentLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.Value).HasPrecision(28, 8);
            entity.HasOne(x => x.Document)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Subdivision)
                .WithMany()
                .HasForeignKey(x => x.SubdivisionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Characteristic)
                .WithMany()
                .HasForeignKey(x => x.CharacteristicId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DocumentId);
            entity.HasIndex(x => x.SubdivisionId);
            entity.HasIndex(x => x.CharacteristicId);
            entity.HasIndex(x => new { x.DocumentId, x.SubdivisionId, x.CharacteristicId }).IsUnique();
        });

        modelBuilder.Entity<SubdivisionCharacteristicRegisterEntry>(entity =>
        {
            entity.ToTable("SubdivisionCharacteristicRegisterEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasPrecision(28, 8);
            entity.Property(x => x.Unit).HasMaxLength(50);
            entity.Property(x => x.EffectiveDate).HasColumnType("date");
            entity.HasOne(x => x.DocumentLine)
                .WithOne(x => x.RegisterEntry)
                .HasForeignKey<SubdivisionCharacteristicRegisterEntry>(x => x.DocumentLineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Subdivision)
                .WithMany()
                .HasForeignKey(x => x.SubdivisionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Characteristic)
                .WithMany()
                .HasForeignKey(x => x.CharacteristicId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DocumentLineId).IsUnique();
            entity.HasIndex(x => x.EffectiveDate);
            entity.HasIndex(x => new { x.SubdivisionId, x.CharacteristicId, x.EffectiveDate }).IsUnique();
        });

        modelBuilder.Entity<SubdivisionTaskPerformanceDocument>(entity =>
        {
            entity.ToTable("SubdivisionTaskPerformanceDocuments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Id).HasColumnType("numeric(20,0)");
            entity.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.ExecutorSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.HasIndex(x => x.PeriodMonth);
            entity.HasIndex(x => x.ExecutorSubdivisionId);
            entity.HasIndex(x => new { x.ExecutorSubdivisionId, x.PeriodMonth }).IsUnique();
        });

        modelBuilder.Entity<SubdivisionTaskPerformanceRecipient>(entity =>
        {
            entity.ToTable("SubdivisionTaskPerformanceRecipients");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.SubdivisionName).IsRequired().HasMaxLength(200);
            entity.HasOne(x => x.Document)
                .WithMany(x => x.Recipients)
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.DocumentId);
            entity.HasIndex(x => x.SubdivisionId);
            entity.HasIndex(x => new { x.DocumentId, x.SubdivisionId }).IsUnique();
        });

        modelBuilder.Entity<UserSetting>(entity =>
        {
            entity.ToTable("UserSettings");
            entity.HasKey(x => new { x.UserId, x.Key });
            entity.Property(x => x.UserId).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Key).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Value).IsRequired().HasColumnType("jsonb");
        });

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
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.CharacteristicName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.CharacteristicUnit).HasMaxLength(50);
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.HasOne(x => x.Article)
                .WithMany()
                .HasForeignKey(x => x.ArticleId)
                .OnDelete(DeleteBehavior.Restrict);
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
    }
}
