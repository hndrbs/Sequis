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
            // Functional index on lower(user_name) is created in the AddQueryIndexes migration.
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
            insuranceApplication.HasIndex(application => new { application.CreatedAt, application.Id })
                .HasFilter("is_deleted = false")
                .HasDatabaseName("ix_insurance_applications_active_created_at_id");
            insuranceApplication.HasIndex(application => new { application.Status, application.CreatedAt, application.Id })
                .HasFilter("is_deleted = false")
                .HasDatabaseName("ix_insurance_applications_active_status_created_at_id");
        });

        modelBuilder.Entity<ApplicationImage>(image =>
        {
            image.Property(item => item.FileSize)
                .IsRequired();
            image.Property(item => item.Content)
                .IsRequired();
            image.HasIndex(item => new { item.ApplicationId, item.CreatedAt, item.Id })
                .HasDatabaseName("ix_application_images_application_id_created_at_id");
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
            refreshToken.HasIndex(token => new { token.UserId, token.RevokedAt })
                .HasDatabaseName("ix_refresh_tokens_user_id_revoked_at");
            refreshToken.HasOne(token => token.User)
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
