using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController(AppDbContext db, IValidator<CreatePaymentRequest> validator) : ControllerBase
{
    private const int PageSize = 20;

    [HttpGet]
    public async Task<ActionResult<PagedResult<PaymentDto>>> GetAll(int page = 1)
    {
        page = Math.Max(page, 1);

        var total = await db.Payments.CountAsync();
        var items = await db.Payments
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(p => new PaymentDto(p.Id, p.MemberId, p.Member.FirstName + " " + p.Member.LastName, p.Amount, p.PaymentDate, p.Status.ToString(), p.Notes, p.MembershipPlan == null ? null : p.MembershipPlan.Name))
            .ToListAsync();

        return new PagedResult<PaymentDto>(items, total, page, PageSize);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PaymentDto>> Create(CreatePaymentRequest req)
    {
        var validationResult = await validator.ValidateAsync(req);
        if (!validationResult.IsValid) return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));

        var plan = await db.MembershipPlans.FindAsync(req.MembershipPlanId);
        if (plan is null || !plan.IsActive) return NotFound("Plan not found.");

        var member = await db.Members.FindAsync(req.MemberId);
        if (member is null) return NotFound("Member not found");

        await using var tx = await db.Database.BeginTransactionAsync();

        // A renewal starts when the current membership ends. If none is active, it starts now.
        var latest = await db.MemberMemberships
            .Where(mm => mm.MemberId == req.MemberId)
            .OrderByDescending(mm => mm.EndDate)
            .FirstOrDefaultAsync();

        var start = latest is not null && latest.EndDate > DateTime.UtcNow
            ? latest.EndDate
            : DateTime.UtcNow;

        var membership = new MemberMembership
        {
            MemberId = member.Id,
            MembershipPlanId = plan.Id,
            StartDate = start,
            EndDate = start.AddMonths(plan.DurationMonths)
        };
        db.MemberMemberships.Add(membership);
        await db.SaveChangesAsync();   // now membership.Id has a value

        var payment = new Payment
        {
            MemberId = member.Id,
            MemberMembershipId = membership.Id,
            MembershipPlanId = plan.Id,
            Amount = plan.Price,
            Notes = req.Notes
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return CreatedAtAction(nameof(GetById), new { id = payment.Id },
            new PaymentDto(payment.Id, payment.MemberId, member.FirstName + " " + member.LastName, payment.Amount, payment.PaymentDate, payment.Status.ToString(), payment.Notes, plan.Name));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PaymentDto>> GetById(int id)
    {
        var payment = await db.Payments.Include(p => p.Member).Include(p => p.MembershipPlan).FirstOrDefaultAsync(p => p.Id == id);
        if (payment is null) return NotFound();
        return new PaymentDto(payment.Id, payment.MemberId, payment.Member.FirstName + " " + payment.Member.LastName, payment.Amount, payment.PaymentDate, payment.Status.ToString(), payment.Notes, payment.MembershipPlan?.Name);
    }
}


