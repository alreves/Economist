using Microsoft.EntityFrameworkCore;
using Register.DataAccess.Entities;

namespace Register.DataAccess;

public class RegisterDbContext : DbContext
{
    public RegisterDbContext(DbContextOptions<RegisterDbContext> options)
        : base(options)
    {
    }

    public DbSet<RegisterProjectionEntry> Entries => Set<RegisterProjectionEntry>();

    public DbSet<RegisterProjectionState> ProjectionStates => Set<RegisterProjectionState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegisterProjectionEntry>(entity =>
        {
            entity.ToTable(
                "RegisterEntries",
                table => table.HasCheckConstraint(
                    "CK_RegisterEntries_IncomeExpenseKindId",
                    "\"IncomeExpenseKindId\" IN (1, 2)"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceDocumentType).IsRequired().HasMaxLength(100);
            entity.Property(x => x.SourceDocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.SourceDocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.SubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.SourceSubdivisionName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.ArticleName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.OperationDate).HasColumnType("date");
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.IncomeExpenseKindId).HasDefaultValue(1);
            entity.HasIndex(x => x.OperationDate);
            entity.HasIndex(x => new
            {
                x.SourceDocumentType,
                x.SourceDocumentId,
                x.OperationDate
            });
            entity.HasIndex(x => new { x.SubdivisionId, x.OperationDate });
            entity.HasIndex(x => new { x.SourceSubdivisionId, x.OperationDate });
        });

        modelBuilder.Entity<RegisterProjectionState>(entity =>
        {
            entity.ToTable("RegisterProjectionStates");
            entity.HasKey(x => new { x.SourceDocumentType, x.SourceDocumentId });
            entity.Property(x => x.SourceDocumentType).IsRequired().HasMaxLength(100);
            entity.Property(x => x.SourceDocumentId).HasColumnType("numeric(20,0)");
            entity.Property(x => x.SourceDocumentNumber).IsRequired().HasMaxLength(12);
            entity.Property(x => x.LastEventId).IsConcurrencyToken();
        });
    }
}
