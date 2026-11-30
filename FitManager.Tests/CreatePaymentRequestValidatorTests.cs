using FitManager.API.DTOs;
using FitManager.API.Models;
using FitManager.API.Validators;
using Xunit;

namespace FitManager.Tests;

public class CreatePaymentRequestValidatorTests
{
    private readonly CreatePaymentRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_Passes()
    {
        var request = new CreatePaymentRequest(1, 1, PaymentStatus.Paid, "Test");

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_MemberIdIsZeroOrNegative_Fails(int memberId)
    {
        var request = new CreatePaymentRequest(memberId, 1, PaymentStatus.Paid, "Test");

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_MembershipPlanIdIsZeroOrNegative_Fails(int membershipPlanId)
    {
        var request = new CreatePaymentRequest(1, membershipPlanId, PaymentStatus.Paid, "Test");

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }
}