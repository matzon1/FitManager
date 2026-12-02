using FitManager.API.Controllers;
using FitManager.API.Data;
using FitManager.API.Models;
using FitManager.API.Validators;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;
using FitManager.API.DTOs;

namespace FitManager.Tests;

public class PaymentsControllerTests
{
    [Fact]
    public async Task GetAll_ReturnsPagesOfTwentyNewestFirst()
    {
        // Arrange
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var member = new Member { FirstName = "Test", LastName = "Member" };
        db.Members.Add(member);
        db.SaveChanges();

        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < 25; i++)
        {
            // Notes = "0" is the oldest payment, Notes = "24" is the newest
            db.Payments.Add(new Payment
            {
                MemberId = member.Id,
                Amount = 49.99m,
                PaymentDate = start.AddDays(i),
                Notes = i.ToString()
            });
        }
        db.SaveChanges();

        var controller = new PaymentsController(db, new CreatePaymentRequestValidator());

        // Act
        var page1 = (await controller.GetAll(1)).Value!;
        var page2 = (await controller.GetAll(2)).Value!;

        // Assert
        Assert.Equal(25, page1.TotalCount);
        Assert.Equal(20, page1.Items.Count());
        Assert.Equal("24", page1.Items.First().Notes);   // newest first
        Assert.Equal(5, page2.Items.Count());
        Assert.Equal("0", page2.Items.Last().Notes);     // the oldest is at the end
    }


    [Fact]
    public async Task Create_PendingPayment_StillRemembersThePlan()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var member = new Member { FirstName = "Test", LastName = "Member", Email = "test@example.com" };
        var plan = new MembershipPlan { Name = "Quarterly", Price = 134.99m, DurationMonths = 3 };
        db.Members.Add(member);
        db.MembershipPlans.Add(plan);
        db.SaveChanges();

        var controller = new PaymentsController(db, new CreatePaymentRequestValidator());

        // Pending = no membership is created, but the plan must be kept
        await controller.Create(new CreatePaymentRequest(member.Id, plan.Id, PaymentStatus.Pending, ""));

        var page = (await controller.GetAll(1)).Value!;
        var payment = Assert.Single(page.Items);
        Assert.Equal("Quarterly", payment.PlanName);
        Assert.Equal(134.99m, payment.Amount);
    }
}

