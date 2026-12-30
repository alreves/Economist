using Microsoft.EntityFrameworkCore;
using Organization.DataAccess.Entities;

namespace Organization.DataAccess;

public class OrganizationDbContext : DbContext
{
    public OrganizationDbContext(DbContextOptions<OrganizationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Subdivision> Subdivisions => Set<Subdivision>();

    public DbSet<SubdivisionCharacteristic> SubdivisionCharacteristics => Set<SubdivisionCharacteristic>();

    public DbSet<SubdivisionCharacteristicDocument> SubdivisionCharacteristicDocuments => Set<SubdivisionCharacteristicDocument>();

    public DbSet<SubdivisionCharacteristicDocumentLine> SubdivisionCharacteristicDocumentLines => Set<SubdivisionCharacteristicDocumentLine>();

    public DbSet<SubdivisionCharacteristicRegisterEntry> SubdivisionCharacteristicRegisterEntries => Set<SubdivisionCharacteristicRegisterEntry>();

    public DbSet<DocumentIdSequence> DocumentIdSequences => Set<DocumentIdSequence>();

    public DbSet<DocumentNumberSequence> DocumentNumberSequences => Set<DocumentNumberSequence>();

    public DbSet<DocumentNumberRegistry> DocumentNumberRegistries => Set<DocumentNumberRegistry>();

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
            entity.HasIndex(x => new { x.Name, x.IsFolder }).IsUnique();
            entity.HasIndex(x => x.ParentId);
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
            entity.Property(x => x.Id).ValueGeneratedNever().HasColumnType("numeric(20,0)");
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

        modelBuilder.Entity<DocumentIdSequence>(entity =>
        {
            entity.ToTable("DocumentIdSequences");
            entity.HasKey(x => x.DocumentType);
            entity.Property(x => x.DocumentType).HasConversion<int>();
            entity.Property(x => x.LastValue).IsConcurrencyToken().HasColumnType("numeric(20,0)");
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
