using FitManager.API.Services;

namespace FitManager.Tests;

public class MembershipStateCalculatorTests
{
    // A fixed "now", so the test gives the same result every day
    private static readonly DateTime Now = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Get_NoEndDate_ReturnsNew()
    {
        var state = MembershipStateCalculator.Get(null, Now);

        Assert.Equal("Active", state);
    }

    [Theory]
    [InlineData(-1, "Expired")]
    [InlineData(-90, "Expired")]
    [InlineData(1, "ExpiringSoon")]
    [InlineData(7, "ExpiringSoon")]   // the last day that still counts as "soon"
    [InlineData(8, "Active")]         // one day after the limit
    [InlineData(365, "Active")]
    public void Get_WithEndDate_ReturnsExpectedState(int daysLeft, string expected)
    {
        var state = MembershipStateCalculator.Get(Now.AddDays(daysLeft), Now);

        Assert.Equal(expected , state);
    }
}