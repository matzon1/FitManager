using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using FitManager.API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Numerics;
using Microsoft.Data.Sqlite;

namespace FitManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AuthService authService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (result is null) return Unauthorized("Invalid username or password.");
        return Ok(result);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MembershipPlansController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<MembershipPlanDto>> GetAll() =>
        await db.MembershipPlans
            .Select(p => new MembershipPlanDto(p.Id, p.Name, p.Description, p.Price, p.DurationMonths, p.IsActive))
            .ToListAsync();

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MembershipPlanDto>> Create(CreateMembershipPlanRequest req)
    {
        var plan = new MembershipPlan { Name = req.Name, Description = req.Description, Price = req.Price, DurationMonths = req.DurationMonths };
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), new MembershipPlanDto(plan.Id, plan.Name, plan.Description, plan.Price, plan.DurationMonths, plan.IsActive));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var plan = await db.MembershipPlans.FindAsync(id);
        if (plan is null) return NotFound();
        plan.IsActive = false;
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MemberMembershipsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<MemberMembershipDto>> GetAll() =>

        await db.MemberMemberships
            .Include(mm => mm.Member)
            .Include(mm => mm.MembershipPlan)
            .Select(mm => new MemberMembershipDto(mm.Id, mm.MemberId, mm.Member.FirstName + " " + mm.Member.LastName, mm.MembershipPlan.Name, mm.StartDate, mm.EndDate, mm.Status.ToString(), mm.MembershipPlan.Price))
            .ToListAsync();

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MemberMembershipDto>> Assign(AssignMembershipRequest req)
    {
        var plan = await db.MembershipPlans.FindAsync(req.MembershipPlanId);
        if (plan is null) return NotFound("Plan not found.");
        var member = await db.Members.FindAsync(req.MemberId);
        if (member is null) return NotFound("Member not found.");
        var mm = new MemberMembership
      
        {
            MemberId = req.MemberId,
            MembershipPlanId = req.MembershipPlanId,
            StartDate = req.StartDate,
            EndDate = req.StartDate.AddMonths(plan.DurationMonths)
        };
        db.MemberMemberships.Add(mm);
        await db.SaveChangesAsync();
        return Ok(new MemberMembershipDto(mm.Id, mm.MemberId, member.FirstName + " " + member.LastName, plan.Name, mm.StartDate, mm.EndDate, mm.Status.ToString(), mm.MembershipPlan.Price));
    }
}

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

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<AttendanceLogDto>> GetToday()
    {
        var today = DateTime.UtcNow.Date;
        return await db.AttendanceLogs
            .Include(a => a.Member)
            .Where(a => a.CheckInTime.Date == today || a.CheckOutTime == null)
            .OrderByDescending(a => a.CheckInTime)
            .Select(a => new AttendanceLogDto(a.Id, a.MemberId, a.Member.FirstName + " " + a.Member.LastName, a.CheckInTime, a.CheckOutTime))
            .ToListAsync();
    }

    [HttpPost("checkin/{memberId}")]
    public async Task<ActionResult<AttendanceLogDto>> CheckIn(int memberId)
    {
        var member = await db.Members.FindAsync(memberId);
        if (member is null) return NotFound("Member not found.");
        if (member.Status is MemberStatus.Cancelled or MemberStatus.Frozen)
            return Conflict($"This member is {member.Status.ToString().ToLower()}. Check-in is not allowed.");
        if (await db.AttendanceLogs.AnyAsync(a => a.MemberId == memberId && a.CheckOutTime == null))
           return Conflict("Member is already checked in");
        var log = new AttendanceLog { MemberId = memberId };
        db.AttendanceLogs.Add(log);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            // Another request checked this member in at the same moment.
            // The unique index stopped the duplicate, so we answer as in the normal check above.
            return Conflict("Member is already checked in");
        }
        return Ok(new AttendanceLogDto(log.Id, log.MemberId, member.FirstName + " " + member.LastName, log.CheckInTime, log.CheckOutTime));
    }

    [HttpPut("checkout/{logId}")]
    public async Task<IActionResult> CheckOut(int logId)
    {
        var log = await db.AttendanceLogs.FindAsync(logId);
        if (log is null) return NotFound();
        if (log.CheckOutTime is not null) return BadRequest("Already checked out.");
        log.CheckOutTime = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<DashboardStatsDto> GetStats()
    {
        var now = DateTime.UtcNow;
        // Active = still a member (not frozen or cancelled) AND has a membership that has not ended
        var activeMembers = await db.Members.CountAsync(m =>
            m.Status == MemberStatus.Active &&
            m.MemberMemberships.Any(mm => mm.EndDate >= now));
        var paidAmounts = await db.Payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaymentDate.Month == now.Month && p.PaymentDate.Year == now.Year)
            .Select(p => p.Amount)
            .ToListAsync();
        var revenueThisMonth = paidAmounts.Sum();
        var checkInsToday = await db.AttendanceLogs.CountAsync(a => a.CheckInTime.Date == now.Date);
        var limit = now.AddDays(MembershipStateCalculator.ExpiringSoonDays);
        var expiringSoon = await db.MemberMemberships
            .CountAsync(mm => mm.EndDate >= now && mm.EndDate <= limit
            && !db.MemberMemberships.Any(o => o.MemberId == mm.MemberId && o.EndDate > mm.EndDate));
        var recentCheckIns = await db.AttendanceLogs
            .Include(a => a.Member)
            .OrderByDescending(a => a.CheckInTime)
            .Take(5)
            .Select(a => new AttendanceLogDto(a.Id, a.MemberId, a.Member.FirstName + " " + a.Member.LastName, a.CheckInTime, a.CheckOutTime))
            .ToListAsync();

        return new DashboardStatsDto(activeMembers, revenueThisMonth, checkInsToday, expiringSoon, recentCheckIns);
    }
}


