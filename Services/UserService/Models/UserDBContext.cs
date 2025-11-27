namespace UserService;

using Microsoft.EntityFrameworkCore;

public class UserDBContext : DbContext
{
    public UserDBContext(DbContextOptions<UserDBContext> options)
        : base(options)
    {
    }
    
    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.UserId);
            entity.Property(u => u.UserId)
                .HasColumnType("varchar(36)");
            entity.HasIndex(u => u.Email)
                .IsUnique();
            entity.HasIndex(u => u.Username)
                .IsUnique();
            entity.Property(u => u.Password);
            entity.Property(u => u.IsActive)
                .HasColumnType("tinyint(1)");
        });
    }

}