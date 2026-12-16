using FitManager.API.DTOs;
using FitManager.API.Validators;
using Xunit;

namespace FitManager.Tests;

public class CreateMembershipPlanRequestValidatorTests
{
    private readonly CreateMembershipPlanRequestValidator _validator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(24)]
    public void Validate_DurationAtTheLimits_Passes(int months)
    {
        var request = new CreateMembershipPlanRequest("Monthly", "Test", 50m, months);

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(25)]
    public void Validate_DurationOutsideTheLimits_Fails(int months)
    {
        var request = new CreateMembershipPlanRequest("Monthly", "Test", 50m, months);
        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Validate_PriceIsZeroOrNegative_Fails(int price)
    {
        var request = new CreateMembershipPlanRequest("Monthly", "Test", price, 12);
        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }
    
    [Fact]
    public void Validate_EmptyName_Fails()
    {
        var request = new CreateMembershipPlanRequest("", "Test", 50m, 12);
        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

}