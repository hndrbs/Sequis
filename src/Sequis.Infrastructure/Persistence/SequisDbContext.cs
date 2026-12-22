using Microsoft.EntityFrameworkCore;
using Sequis.Domain;

namespace Sequis.Infrastructure.Persistence;

public class SequisDbContext(DbContextOptions<SequisDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<InsuranceApplication> InsuranceApplications => Set<InsuranceApplication>();
    public DbSet<ApplicationImage> ApplicationImages => Set<ApplicationImage>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(item => item.UserName)
                .HasMaxLength(50)
                .IsRequired();
            user.HasIndex(item => item.UserName)
                .IsUnique();
        });

        modelBuilder.Entity<InsuranceApplication>(insuranceApplication =>
        {
            insuranceApplication.Property(application => application.ApplicationNumber)
                .HasMaxLength(50)
                .IsRequired();
            insuranceApplication.HasIndex(application => application.ApplicationNumber)
                .IsUnique();
            insuranceApplication.Property(application => application.CustomerName)
                .HasMaxLength(200)
                .IsRequired();
            insuranceApplication.Property(application => application.ProductCode)
                .HasMaxLength(50)
                .IsRequired();
            insuranceApplication.Property(application => application.Premium)
                .HasPrecision(18, 2)
                .IsRequired();
        
        });

        modelBuilder.Entity<ApplicationImage>(image =>
        {
            image.Property(item => item.FileSize)
                .IsRequired();
            image.Property(item => item.Content)
                .IsRequired();
            image.HasOne(item => item.Application)
                .WithMany()
                .HasForeignKey(item => item.ApplicationId);
        });

        modelBuilder.Entity<RefreshToken>(refreshToken =>
        {
            refreshToken.Property(token => token.TokenHash)
                .HasMaxLength(64)
                .IsRequired();
            refreshToken.HasIndex(token => token.TokenHash)
                .IsUnique();
            refreshToken.HasOne(token => token.User)
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
