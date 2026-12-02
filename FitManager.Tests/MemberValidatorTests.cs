using FitManager.API.DTOs;
using FitManager.API.Models;
using FitManager.API.Validators;
using Xunit;

namespace FitManager.Tests;

public class MemberValidatorsTests
{
    private readonly CreateMemberRequestValidator _create = new();
    private readonly UpdateMemberRequestValidator _update = new();

    private static CreateMemberRequest ValidCreate() =>
        new("Alice", "Smith", "alice@example.com", "341-5551234", new DateTime(1990, 5, 12));

    private static UpdateMemberRequest ValidUpdate() =>
        new("Alice", "Smith", "alice@example.com", "341-5551234", new DateTime(1990, 5, 12), MemberStatus.Active);

    [Fact]
    public void Create_ValidRequest_Passes()
    {
        Assert.True(_create.Validate(ValidCreate()).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyFirstName_Fails(string name)
    {
        var request = ValidCreate() with { FirstName = name };

        Assert.False(_create.Validate(request).IsValid);
    }

    [Fact]
    public void Create_FirstNameTooLong_Fails()
    {
        var request = ValidCreate() with { FirstName = new string('a', 51) };

        Assert.False(_create.Validate(request).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("alice@")]
    [InlineData("@example.com")]
    public void Create_BadEmail_Fails(string email)
    {
        var request = ValidCreate() with { Email = email };

        Assert.False(_create.Validate(request).IsValid);
    }

    [Fact]
    public void Create_MissingDateOfBirth_Fails()
    {
        // When JSON has no dateOfBirth, C# uses default(DateTime) = 0001-01-01
        var request = ValidCreate() with { DateOfBirth = default };

        Assert.False(_create.Validate(request).IsValid);
    }

    [Fact]
    public void Create_DateOfBirthInTheFuture_Fails()
    {
        var request = ValidCreate() with { DateOfBirth = DateTime.UtcNow.AddDays(1) };

        Assert.False(_create.Validate(request).IsValid);
    }

    [Fact]
    public void Update_ValidRequest_Passes()
    {
        Assert.True(_update.Validate(ValidUpdate()).IsValid);
    }

    [Fact]
    public void Update_StatusOutsideTheEnum_Fails()
    {
        var request = ValidUpdate() with { Status = (MemberStatus)99 };

        Assert.False(_update.Validate(request).IsValid);
    }

    [Fact]
    public void Update_EmptyLastName_Fails()
    {
        var request = ValidUpdate() with { LastName = "" };

        Assert.False(_update.Validate(request).IsValid);
    }

    [Fact]
    public void Update_StatusExpired_Fails()
    {
        var request = ValidUpdate() with { Status = MemberStatus.Expired };

        Assert.False(_update.Validate(request).IsValid);
    }
}