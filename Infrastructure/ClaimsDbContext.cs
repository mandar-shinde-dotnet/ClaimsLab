using Domain;
using Microsoft.EntityFrameworkCore;
using Application.Abstractions;

namespace Infrastructure;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<AppUser> Users => Set<AppUser>();
    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).IsRequired().HasMaxLength(100);
            entity.Property(x => x.Email).IsRequired().HasMaxLength(254);
            entity.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
            entity.Property(x => x.Role).IsRequired().HasMaxLength(20);
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Claim>(entity =>
        {
            entity.ToTable("Claims");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reference).IsRequired().HasMaxLength(50);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Status).IsRequired().HasMaxLength(20);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.Reference).IsUnique();
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.SubmittedByUserId);
            entity.HasOne(x => x.SubmittedByUser).WithMany()
                .HasForeignKey(x => x.SubmittedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}