using Microsoft.EntityFrameworkCore;
using UserSettings.DataAccess.Entities;

namespace UserSettings.DataAccess;

public class UserSettingsDbContext : DbContext
{
    public UserSettingsDbContext(DbContextOptions<UserSettingsDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserSetting> UserSettings => Set<UserSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<UserSetting>(entity =>
        {
            entity.ToTable("UserSettings");
            entity.HasKey(x => new { x.UserId, x.Key });
            entity.Property(x => x.UserId).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Key).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Value).IsRequired().HasColumnType("jsonb");
        });
    }
}
