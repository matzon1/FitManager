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
}