using Sequis.Application.Dto;
using Sequis.Application.Validators;

namespace Sequis.Application.Tests;

public sealed class ApplicationRequestValidatorTests
{
    [Fact]
    public async Task Create_validator_accepts_valid_request()
    {
        var result = await new CreateInsuranceApplicationRequestValidator().ValidateAsync(
            new CreateInsuranceApplicationRequest
            {
                ApplicationNumber = "APP-2026-0001",
                CustomerName = "Alice Tan",
                ProductCode = "LIFE-01",
                Premium = 1500.50m
            });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Alice Tan", "LIFE-01")]
    [InlineData("APP-2026-0001", "", "LIFE-01")]
    [InlineData("APP-2026-0001", "Alice Tan", "")]
    public async Task Create_validator_rejects_missing_mandatory_fields(
        string applicationNumber,
        string customerName,
        string productCode)
    {
        var result = await new CreateInsuranceApplicationRequestValidator().ValidateAsync(
            new CreateInsuranceApplicationRequest
            {
                ApplicationNumber = applicationNumber,
                CustomerName = customerName,
                ProductCode = productCode,
                Premium = 1000m
            });

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public async Task Create_validator_rejects_non_positive_premium(decimal premium)
    {
        var result = await new CreateInsuranceApplicationRequestValidator().ValidateAsync(
            new CreateInsuranceApplicationRequest
            {
                ApplicationNumber = "APP-2026-0001",
                CustomerName = "Alice Tan",
                ProductCode = "LIFE-01",
                Premium = premium
            });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "Premium");
    }

    [Fact]
    public async Task Create_validator_rejects_values_over_maximum_length()
    {
        var result = await new CreateInsuranceApplicationRequestValidator().ValidateAsync(
            new CreateInsuranceApplicationRequest
            {
                ApplicationNumber = new string('A', 51),
                CustomerName = new string('A', 201),
                ProductCode = new string('A', 51),
                Premium = 1000m
            });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "ApplicationNumber");
        Assert.Contains(result.Errors, error => error.PropertyName == "CustomerName");
        Assert.Contains(result.Errors, error => error.PropertyName == "ProductCode");
    }

    [Fact]
    public async Task Query_validator_accepts_default_query()
    {
        var result = await new GetInsuranceApplicationsQueryValidator().ValidateAsync(
            new GetInsuranceApplicationsQuery());

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Update_validator_accepts_valid_request()
    {
        var result = await new UpdateInsuranceApplicationRequestValidator().ValidateAsync(
            new UpdateInsuranceApplicationRequest
            {
                ApplicationNumber = "APP-2026-0001",
                CustomerName = "Alice Tan",
                ProductCode = "LIFE-01",
                Premium = 1500.50m
            });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Alice Tan", "LIFE-01", 1000)]
    [InlineData("APP-2026-0001", "", "LIFE-01", 1000)]
    [InlineData("APP-2026-0001", "Alice Tan", "", 1000)]
    [InlineData("APP-2026-0001", "Alice Tan", "LIFE-01", 0)]
    public async Task Update_validator_rejects_invalid_request(
        string applicationNumber,
        string customerName,
        string productCode,
        decimal premium)
    {
        var result = await new UpdateInsuranceApplicationRequestValidator().ValidateAsync(
            new UpdateInsuranceApplicationRequest
            {
                ApplicationNumber = applicationNumber,
                CustomerName = customerName,
                ProductCode = productCode,
                Premium = premium
            });

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0, null, null, "Page")]
    [InlineData(1, 0, null, "Items")]
    [InlineData(1, 101, null, "Items")]
    [InlineData(1, null, 0, "PageSize")]
    [InlineData(1, null, 101, "PageSize")]
    public async Task Query_validator_rejects_invalid_pagination(
        int page,
        int? items,
        int? pageSize,
        string expectedProperty)
    {
        var result = await new GetInsuranceApplicationsQueryValidator().ValidateAsync(
            new GetInsuranceApplicationsQuery
            {
                Page = page,
                Items = items,
                PageSize = pageSize
            });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == expectedProperty);
    }
}
