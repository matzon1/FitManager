using FitManager.API.Controllers;
using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using FitManager.API.Validators;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FitManager.Tests;

public class MembersControllerTests
{
    private static AppDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static MembersController CreateController(AppDbContext db) =>
        new(db, new CreateMemberRequestValidator(), new UpdateMemberRequestValidator());

    [Fact]
    public async Task Database_RejectsSecondMember_WithSameEmail()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);
        db.Members.Add(new Member { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com" });
        db.SaveChanges();

        db.Members.Add(new Member { FirstName = "Other", LastName = "Person", Email = "alice@example.com" });


        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Update_TrimsNamesAndPhone()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);
        var alice = new Member { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com" };
        db.Members.Add(alice);
        db.SaveChanges();
        var request = new UpdateMemberRequest("  Alice  ", "  Smith  ", "alice@example.com", "  123456  ", new DateTime(1990, 1, 1), MemberStatus.Active);
        var result = await CreateController(db).Update(alice.Id, request);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal("Alice", alice.FirstName);
        Assert.Equal("Smith", alice.LastName);
        Assert.Equal("123456", alice.Phone);
    }

    [Fact]
    public async Task Create_EmailAlreadyUsed_ReturnsConflict()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);
        db.Members.Add(new Member { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com" });
        db.SaveChanges();

        // Same email with other capital letters
        var request = new CreateMemberRequest("Other", "Person", "ALICE@example.com", "123456", new DateTime(1990, 1, 1));

        var result = await CreateController(db).Create(request);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task Update_EmailOfAnotherMember_ReturnsConflict()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);
        var alice = new Member { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com" };
        var bob = new Member { FirstName = "Bob", LastName = "Jones", Email = "bob@example.com" };
        db.Members.AddRange(alice, bob);
        db.SaveChanges();

        var request = new UpdateMemberRequest("Bob", "Jones", "alice@example.com", "123456", new DateTime(1990, 1, 1), MemberStatus.Active);

        var result = await CreateController(db).Update(bob.Id, request);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Update_KeepingItsOwnEmail_Succeeds()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);
        var alice = new Member { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com" };
        db.Members.Add(alice);
        db.SaveChanges();

        var request = new UpdateMemberRequest("Alice", "Smith-Jones", "alice@example.com", "123456", new DateTime(1990, 1, 1), MemberStatus.Active);

        var result = await CreateController(db).Update(alice.Id, request);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task GetAll_ShowsThePlanOfTheLatestMembership()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);

        var monthly = new MembershipPlan { Name = "Monthly", Price = 49.99m, DurationMonths = 1 };
        var annual = new MembershipPlan { Name = "Annual", Price = 479.99m, DurationMonths = 12 };
        var alice = new Member { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com" };
        db.MembershipPlans.AddRange(monthly, annual);
        db.Members.Add(alice);
        db.SaveChanges();

        var now = DateTime.UtcNow;
        db.MemberMemberships.AddRange(
            new MemberMembership { MemberId = alice.Id, MembershipPlanId = monthly.Id, StartDate = now.AddMonths(-2), EndDate = now.AddMonths(-1) },
            new MemberMembership { MemberId = alice.Id, MembershipPlanId = annual.Id, StartDate = now.AddMonths(-1), EndDate = now.AddMonths(11) });
        db.SaveChanges();

        var result = await CreateController(db).GetAll(null);

        var item = Assert.Single(result.Value!.Items);
        Assert.Equal("Annual", item.MembershipPlanName);
        Assert.Equal("Active", item.MembershipState);
    }
}