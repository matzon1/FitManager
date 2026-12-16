using FitManager.API.Services;
using Xunit;

namespace FitManager.Tests;

public class GymClockTests
{
    [Fact]
    public void GetDay_At6amInPerth_ReturnsThatPerthDay()
    {
        // 22:00 UTC on 15 June = 6am on 16 June in Perth
        var now = new DateTime(2026, 6, 15, 22, 0, 0, DateTimeKind.Utc);

        var (start, end) = GymClock.GetDay(now);

        Assert.Equal(new DateTime(2026, 6, 15, 16, 0, 0), start);
        Assert.Equal(new DateTime(2026, 6, 16, 16, 0, 0), end);
    }

    [Fact]
    public void GetDay_OneMinuteBeforeMidnightInPerth_ReturnsThatPerthDay()
    {
        // 15:59 UTC on 15 June = 11:59pm on 15 June in Perth
        var now = new DateTime(2026, 6, 15, 15, 59, 0, DateTimeKind.Utc);

        var (start, end) = GymClock.GetDay(now);
        Assert.Equal(new DateTime(2026, 6, 14, 16, 0, 0), start);
        Assert.Equal(new DateTime(2026, 6, 15, 16, 0, 0), end);
    }
    // TODO: one minute before midnight in Perth (15:59 UTC on 15 June)

    [Fact]
    public void GetMonth_At6amInPerth_ReturnsThatPerthMonth()
    {
        // 22:00 UTC on 15 June = 6am on 16 June in Perth
        var now = new DateTime(2026, 6, 15, 22, 0, 0, DateTimeKind.Utc);
        var (start, end) = GymClock.GetMonth(now);
        Assert.Equal(new DateTime(2026, 5, 31, 16, 0, 0), start);
        Assert.Equal(new DateTime(2026, 6, 30, 16, 0, 0), end);
    }

    [Fact]
    public void GetMonth_At4amOnTheFirstInPerth_ReturnsTheNewMonth()
    {
        // 20:00 UTC on 30 June = 4am on 1 July in Perth
        var now = new DateTime(2026, 6, 30, 20, 0, 0, DateTimeKind.Utc);
        var (start, end) = GymClock.GetMonth(now);
        Assert.Equal(new DateTime(2026, 6, 30, 16, 0, 0), start);
        Assert.Equal(new DateTime(2026, 7, 31, 16, 0, 0), end);
    }
}

