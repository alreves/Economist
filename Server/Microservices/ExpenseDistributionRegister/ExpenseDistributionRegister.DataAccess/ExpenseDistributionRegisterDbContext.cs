using ExpenseDistributionRegister.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDistributionRegister.DataAccess;

public class ExpenseDistributionRegisterDbContext : DbContext
{
    public ExpenseDistributionRegisterDbContext(
        DbContextOptions<ExpenseDistributionRegisterDbContext> options)
        : base(options)
    {
    }

    public DbSet<ExpenseDistributionRegisterEntry> Entries =>
        Set<ExpenseDistributionRegisterEntry>();

    public DbSet<ExpenseDistributionRegisterContribution> Contributions =>
        Set<ExpenseDistributionRegisterContribution>();

    public DbSet<ExpenseDistributionRegisterProjectionState> ProjectionStates =>
        Set<ExpenseDistributionRegisterProjectionState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ExpenseDistributionRegisterEntry>(entity =>
        {
            entity.ToTable("ExpenseDistributionRegisterEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.SourceSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.RecipientSubdivisionName).IsRequired().HasMaxLength(200);
            entity.HasIndex(x => new
                {
                    x.PeriodMonth,
                    x.SourceSubdivisionId,
                    x.RecipientSubdivisionId
                })
                .IsUnique()
                .HasDatabaseName("UX_ExpenseDistributionRegisterEntries_PeriodSourceRecipient");
        });

        modelBuilder.Entity<ExpenseDistributionRegisterContribution>(entity =>
        {
            entity.ToTable("ExpenseDistributionRegisterContributions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceDocumentType).IsRequired().HasMaxLength(100);
            entity.Property(x => x.SourceDocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.PeriodMonth).HasColumnType("date");
            entity.Property(x => x.SourceSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.RecipientSubdivisionName).IsRequired().HasMaxLength(200);
            entity.HasIndex(x => new
                {
                    x.SourceDocumentType,
                    x.SourceDocumentId,
                    x.RecipientSubdivisionId
                })
                .IsUnique();
            entity.HasIndex(x => new
            {
                x.PeriodMonth,
                x.SourceSubdivisionId,
                x.RecipientSubdivisionId
            });
        });

        modelBuilder.Entity<ExpenseDistributionRegisterProjectionState>(entity =>
        {
            entity.ToTable("ExpenseDistributionRegisterProjectionStates");
            entity.HasKey(x => new { x.SourceDocumentType, x.SourceDocumentId });
            entity.Property(x => x.SourceDocumentType).IsRequired().HasMaxLength(100);
            entity.Property(x => x.SourceDocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.SourceDocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.LastEventId).IsConcurrencyToken();
        });
    }
}
