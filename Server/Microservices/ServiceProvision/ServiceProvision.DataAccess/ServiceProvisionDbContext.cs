using Economist.Outbox;
using Microsoft.EntityFrameworkCore;
using ServiceProvision.DataAccess.Entities;

namespace ServiceProvision.DataAccess;

public class ServiceProvisionDbContext : DbContext, IOutboxDbContext
{
    public ServiceProvisionDbContext(DbContextOptions<ServiceProvisionDbContext> options)
        : base(options)
    {
    }

    public DbSet<SubdivisionServiceProvisionDocument> SubdivisionServiceProvisionDocuments =>
        Set<SubdivisionServiceProvisionDocument>();

    public DbSet<SubdivisionServiceProvisionRecipient> SubdivisionServiceProvisionRecipients =>
        Set<SubdivisionServiceProvisionRecipient>();

    public DbSet<ServiceProvisionDistributionMethod> ServiceProvisionDistributionMethods =>
        Set<ServiceProvisionDistributionMethod>();

    public DbSet<DocumentIdSequence> DocumentIdSequences => Set<DocumentIdSequence>();

    public DbSet<DocumentNumberSequence> DocumentNumberSequences => Set<DocumentNumberSequence>();

    public DbSet<DocumentNumberRegistry> DocumentNumberRegistries => Set<DocumentNumberRegistry>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SubdivisionServiceProvisionDocument>(entity =>
        {
            entity.ToTable("SubdivisionServiceProvisionDocuments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Id).HasColumnType("numeric(20,0)");
            entity.Property(x => x.DocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.ExecutorSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.DistributionMethodId).IsRequired();
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.CreatedBy).HasMaxLength(200);
            entity.Property(x => x.UpdatedBy).HasMaxLength(200);
            entity.HasIndex(x => x.PeriodMonth);
            entity.HasIndex(x => x.ExecutorSubdivisionId);
            entity.HasIndex(x => new { x.ExecutorSubdivisionId, x.PeriodMonth }).IsUnique();
            entity.HasOne(x => x.DistributionMethod)
                .WithMany()
                .HasForeignKey(x => x.DistributionMethodId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ServiceProvisionDistributionMethod>(entity =>
        {
            entity.ToTable("ServiceProvisionDistributionMethods");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.HasData(
                new ServiceProvisionDistributionMethod
                {
                    Id = 1,
                    Name = "Пропорционально доходам"
                },
                new ServiceProvisionDistributionMethod
                {
                    Id = 2,
                    Name = "Пропорционально количеству оказанных услуг"
                });
        });

        modelBuilder.Entity<SubdivisionServiceProvisionRecipient>(entity =>
        {
            entity.ToTable("SubdivisionServiceProvisionRecipients");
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
