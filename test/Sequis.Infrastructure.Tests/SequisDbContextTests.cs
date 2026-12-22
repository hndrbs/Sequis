using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Sequis.Domain;
using Sequis.Infrastructure.Persistence;

namespace Sequis.Infrastructure.Tests;

public sealed class SequisDbContextTests
{
    [Fact]
    public void Entity_tables_and_columns_use_snake_case()
    {
        var options = new DbContextOptionsBuilder<SequisDbContext>()
            .UseNpgsql("Host=localhost;Database=sequis")
            .UseSnakeCaseNamingConvention()
            .Options;
        using var context = new SequisDbContext(options);
        var entity = context.Model.FindEntityType(typeof(InsuranceApplication))!;
        var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());

        Assert.Equal("insurance_applications", entity.GetTableName());
        Assert.Equal(
            "application_number",
            entity.FindProperty(nameof(InsuranceApplication.ApplicationNumber))!.GetColumnName(table));
        Assert.False(entity.FindProperty(nameof(InsuranceApplication.ApplicationNumber))!.IsNullable);
        Assert.Equal(50, entity.FindProperty(nameof(InsuranceApplication.ApplicationNumber))!.GetMaxLength());
        Assert.Equal(200, entity.FindProperty(nameof(InsuranceApplication.CustomerName))!.GetMaxLength());
        Assert.Equal(50, entity.FindProperty(nameof(InsuranceApplication.ProductCode))!.GetMaxLength());
        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique
            && index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(InsuranceApplication.ApplicationNumber)]));

        var image = context.Model.FindEntityType(typeof(ApplicationImage))!;
        var imageTable = StoreObjectIdentifier.Table(image.GetTableName()!, image.GetSchema());
        Assert.Equal("application_images", image.GetTableName());
        Assert.Equal(
            "created_by",
            image.FindProperty(nameof(ApplicationImage.CreatedBy))!.GetColumnName(imageTable));
        Assert.False(image.FindProperty(nameof(ApplicationImage.CreatedAt))!.IsNullable);
        Assert.True(image.FindProperty(nameof(ApplicationImage.UpdatedBy))!.IsNullable);
        Assert.True(image.FindProperty(nameof(ApplicationImage.UpdatedAt))!.IsNullable);

        var user = context.Model.FindEntityType(typeof(User))!;
        var userName = user.FindProperty(nameof(User.UserName))!;
        Assert.Equal(50, userName.GetMaxLength());
        Assert.False(userName.IsNullable);
        Assert.Contains(user.GetIndexes(), index =>
            index.IsUnique
            && index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(User.UserName)]));
    }
}
