using Economist.Outbox;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.DataAccess;

public class ServiceCostCalculationsDbContext : DbContext, IOutboxDbContext
{
    public ServiceCostCalculationsDbContext(
        DbContextOptions<ServiceCostCalculationsDbContext> options)
        : base(options)
    {
    }

    public DbSet<ServiceCostCalculationDocument> ServiceCostCalculationDocuments =>
        Set<ServiceCostCalculationDocument>();

    public DbSet<ExpenseDistributionHierarchyRegisterEntry> ExpenseDistributionHierarchyRegisterEntries =>
        Set<ExpenseDistributionHierarchyRegisterEntry>();

    public DbSet<ServiceCostCalculationExecutionStage> ServiceCostCalculationExecutionStages =>
        Set<ServiceCostCalculationExecutionStage>();

    public DbSet<DocumentIdSequence> DocumentIdSequences => Set<DocumentIdSequence>();

    public DbSet<DocumentNumberSequence> DocumentNumberSequences => Set<DocumentNumberSequence>();

    public DbSet<DocumentNumberRegistry> DocumentNumberRegistries => Set<DocumentNumberRegistry>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ServiceCostCalculationDocument>(entity =>
        {
            entity.ToTable(
                "ServiceCostCalculationDocuments",
                table => table.HasCheckConstraint(
                    "CK_ServiceCostCalculationDocuments_Status",
                    "\"Status\" BETWEEN 1 AND 3"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Id).HasColumnType("numeric(20,0)");
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.Status)
                .HasConversion<int>()
                .HasDefaultValue(ServiceCostCalculationStatus.New)
                .HasSentinel((ServiceCostCalculationStatus)0)
                .IsConcurrencyToken();
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.HasIndex(x => x.PeriodMonth).IsUnique();
        });

        modelBuilder.Entity<ExpenseDistributionHierarchyRegisterEntry>(entity =>
        {
            entity.ToTable("ExpenseDistributionHierarchyRegisterEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ServiceCostCalculationDocumentId)
                .HasColumnType("numeric(20,0)");
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.ParentSubdivisionName).HasMaxLength(200);
            entity.Property(x => x.SubdivisionName).IsRequired().HasMaxLength(200);
            entity.HasOne(x => x.ServiceCostCalculationDocument)
                .WithMany()
                .HasForeignKey(x => x.ServiceCostCalculationDocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.ServiceCostCalculationDocumentId);
            entity.HasIndex(x => new
            {
                x.ServiceCostCalculationDocumentId,
                x.ParentSubdivisionId,
                x.SubdivisionId
            });
        });

        modelBuilder.Entity<ServiceCostCalculationExecutionStage>(entity =>
        {
            entity.ToTable("ServiceCostCalculationExecutionStages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ServiceCostCalculationDocumentId)
                .HasColumnType("numeric(20,0)");
            entity.Property(x => x.StageCode).IsRequired().HasMaxLength(50);
            entity.Property(x => x.StageName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Message).HasMaxLength(4000);
            entity.Property(x => x.ErrorMessage).HasMaxLength(4000);
            entity.Property(x => x.Attempts).HasDefaultValue(1);
            entity.HasOne(x => x.Document)
                .WithMany()
                .HasForeignKey(x => x.ServiceCostCalculationDocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new
                {
                    x.ServiceCostCalculationDocumentId,
                    x.CommandId,
                    x.StageCode
                })
                .IsUnique()
                .HasDatabaseName(
                    "UX_ServiceCostCalculationExecutionStages_DocumentCommandStage");
            entity.HasIndex(x => new
            {
                x.ServiceCostCalculationDocumentId,
                x.StartedAtUtc
            }).HasDatabaseName(
                "IX_ServiceCostCalculationExecutionStages_DocumentStartedAt");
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
