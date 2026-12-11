using FitManager.API.Controllers;
using FitManager.API.Data;
using FitManager.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FitManager.Tests;

public class AttendanceControllerTests
{
    [Fact]
    public async Task CheckIn_MemberAlreadyCheckedIn_ReturnsConflict()
    {
        // Arrange
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();   // the database lives only while this connection is open

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();   // creates the tables



        var member = new Member
        {
            FirstName = "Test",
            LastName = "1",

        };
        db.Members.Add(member);
        db.SaveChanges();

        var controller = new AttendanceController(db);

        var first = await controller.CheckIn(member.Id);

        var second = await controller.CheckIn(member.Id);

        Assert.IsType<OkObjectResult>(first.Result);
        Assert.IsType<ConflictObjectResult>(second.Result);

    }

    [Theory]
    [InlineData(MemberStatus.Cancelled)]
    [InlineData(MemberStatus.Frozen)]
    public async Task CheckIn_CancelledOrFrozenMember_ReturnsConflictAndSavesNothing(MemberStatus status)
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var member = new Member { FirstName = "Test", LastName = "Blocked", Status = status };
        db.Members.Add(member);
        db.SaveChanges();

        var result = await new AttendanceController(db).CheckIn(member.Id);

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Empty(db.AttendanceLogs.ToList());
    }


    [Fact]
    public async Task Database_RejectsSecondOpenCheckIn_ForSameMember()
    {
        // Arrange
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var member = new Member { FirstName = "Test", LastName = "Race" };
        db.Members.Add(member);
        db.SaveChanges();

        // Act: insert two open check-ins directly, as a race would do,
        // without the controller's AnyAsync check
        db.AttendanceLogs.Add(new AttendanceLog { MemberId = member.Id });
        await db.SaveChangesAsync();

        db.AttendanceLogs.Add(new AttendanceLog { MemberId = member.Id });

        // Assert: the database itself rejects the second one
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}