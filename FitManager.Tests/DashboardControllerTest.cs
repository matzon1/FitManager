using FitManager.API.Controllers;
using FitManager.API.Data;
using FitManager.API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FitManager.Tests;

public class DashboardControllerTests
{
    [Fact]
    public async Task GetStats_ExpiringSoon_CountsOnlyTheLatestMembershipOfEachMember()
    {
        // Arrange
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var plan = new MembershipPlan { Name = "Monthly", Price = 49.99m, DurationMonths = 1 };
        var endsSoon = new Member { FirstName = "Ends", LastName = "Soon", Email = "ends@test.com" };
        var renewed = new Member { FirstName = "Already", LastName = "Renewed", Email = "renewed@test.com" };
        var lapsed = new Member { FirstName = "Long", LastName = "Gone", Email = "lapsed@test.com" };
        var fine = new Member { FirstName = "Plenty", LastName = "Left", Email = "fine@test.com" };
        db.MembershipPlans.Add(plan);
        db.Members.AddRange(endsSoon, renewed, lapsed, fine);
        db.SaveChanges();

        var now = DateTime.UtcNow;
        void AddMembership(Member m, int startDaysAgo, int endInDays) =>
            db.MemberMemberships.Add(new MemberMembership
            {
                MemberId = m.Id,
                MembershipPlanId = plan.Id,
                StartDate = now.AddDays(-startDaysAgo),
                EndDate = now.AddDays(endInDays)
            });

        AddMembership(endsSoon, 27, 3);     // one membership, ends in 3 days: COUNTS
        AddMembership(renewed, 33, -3);     // old membership ended 3 days ago...
        AddMembership(renewed, 3, 27);      // ...but the new one ends in 27 days: no
        AddMembership(lapsed, 40, -10);     // ended 10 days ago, never renewed: expired, no
        AddMembership(fine, 10, 20);        // ends in 20 days: no
        db.SaveChanges();

        var controller = new DashboardController(db);

        // Act
        var stats = await controller.GetStats();

        // Assert
        Assert.Equal(1, stats.ExpiringSoon);
    }

    [Fact]
    public async Task GetStats_ActiveMembers_CountsOnlyActiveStatusWithACurrentMembership()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var plan = new MembershipPlan { Name = "Monthly", Price = 49.99m, DurationMonths = 1 };
        var paying = new Member { FirstName = "Paying", LastName = "One", Email = "paying@test.com" };
        var lapsed = new Member { FirstName = "Lapsed", LastName = "Two", Email = "lapsed@test.com" };
        var cancelled = new Member { FirstName = "Cancelled", LastName = "Three", Email = "cancelled@test.com", Status = MemberStatus.Cancelled };
        var frozen = new Member { FirstName = "Frozen", LastName = "Four", Email = "frozen@test.com", Status = MemberStatus.Frozen };
        var newcomer = new Member { FirstName = "New", LastName = "Five", Email = "new@test.com" };
        db.MembershipPlans.Add(plan);
        db.Members.AddRange(paying, lapsed, cancelled, frozen, newcomer);
        db.SaveChanges();

        var now = DateTime.UtcNow;
        void AddMembership(Member m, int endInDays) =>
            db.MemberMemberships.Add(new MemberMembership
            {
                MemberId = m.Id,
                MembershipPlanId = plan.Id,
                StartDate = now.AddDays(endInDays - 30),
                EndDate = now.AddDays(endInDays)
            });

        AddMembership(paying, 10);      // counts
        AddMembership(lapsed, -5);      // status Active, but the membership ended: no
        AddMembership(cancelled, 10);   // cancelled: no
        AddMembership(frozen, 10);      // frozen: no
        db.SaveChanges();               // newcomer has no membership: no

        var stats = await new DashboardController(db).GetStats();

        Assert.Equal(1, stats.TotalActiveMembers);
    }
}