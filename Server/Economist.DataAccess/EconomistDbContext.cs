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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Subdivision>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.HasIndex(x => x.Name).IsUnique();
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
    }
}
