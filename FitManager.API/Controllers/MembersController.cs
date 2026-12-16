using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using FitManager.API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FitManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MembersController(AppDbContext db, IValidator<CreateMemberRequest> createValidator, IValidator<UpdateMemberRequest> updateValidator) : ControllerBase
{
    private const int PageSize = 20;
    [HttpGet]
    public async Task<ActionResult<PagedResult<MemberListItemDto>>> GetAll(string? search, int page = 1)
    {
        page = Math.Max(page, 1);
        var query =  db.Members.AsQueryable();


        if (!string.IsNullOrWhiteSpace(search))
        {
            foreach (var word in search.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var pattern = $"%{word}%";
                query = word.Contains('@')
                    ? query.Where(m => EF.Functions.Like(m.Email, pattern))
                    : query.Where(m => EF.Functions.Like(m.FirstName, pattern)
                                    || EF.Functions.Like(m.LastName, pattern));
            }
        }
        var total = await query.CountAsync();
        var pageMembers = await query
                .OrderBy(m => m.LastName).ThenBy(m => m.FirstName)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

        var ids = pageMembers.Select(m => m.Id).ToList();
        var memberships = await db.MemberMemberships
    .Where(mm => ids.Contains(mm.MemberId))
    .Select(mm => new { mm.MemberId, mm.EndDate, PlanName = mm.MembershipPlan.Name })
    .ToListAsync();
        var latest = memberships
            .GroupBy(x => x.MemberId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.EndDate).First());

        var now = DateTime.UtcNow;
        var items = pageMembers.Select(m =>
        {
            latest.TryGetValue(m.Id, out var last);
            DateTime? end = last?.EndDate;
            return new MemberListItemDto(m.Id, m.FirstName, m.LastName, m.Email, m.Phone,
                m.JoinDate, m.Status.ToString(), MembershipStateCalculator.Get(end, now), end, last?.PlanName);
        }).ToList();

        return new PagedResult<MemberListItemDto>(items, total, page, PageSize);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MemberDto>> GetById(int id)
    {
        var m = await db.Members.FindAsync(id);
        if (m is null) return NotFound();
        return new MemberDto(m.Id, m.FirstName, m.LastName, m.Email, m.Phone, m.DateOfBirth, m.JoinDate, m.Status.ToString());
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MemberDto>> Create(CreateMemberRequest req)
    {
        var validation = await createValidator.ValidateAsync(req);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var email = req.Email.Trim().ToLowerInvariant();
        if (await db.Members.AnyAsync(m => m.Email.ToLower() == email))
            return Conflict("A member with this email already exists.");

        var member = new Member
        {
            FirstName = req.FirstName.Trim(),
            LastName = req.LastName.Trim(),
            Email = email,
            Phone = req.Phone.Trim(),
            DateOfBirth = req.DateOfBirth
        };  
        db.Members.Add(member);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return Conflict("A member with this email already exists.");
        }
        return CreatedAtAction(nameof(GetById), new { id = member.Id },
        new MemberDto(member.Id, member.FirstName, member.LastName, member.Email, member.Phone, member.DateOfBirth, member.JoinDate, member.Status.ToString()));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, UpdateMemberRequest req)
    {
        var validation = await updateValidator.ValidateAsync(req);
        if(!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        var member = await db.Members.FindAsync(id);
        if (member is null) return NotFound();
        var email = req.Email.Trim().ToLowerInvariant();
        if (await db.Members.AnyAsync(m => m.Id != id && m.Email.ToLower() == email))
            return Conflict("A member with this email already exists.");
        member.FirstName = req.FirstName.Trim();
        member.LastName = req.LastName.Trim();
        member.Email = email;
        member.Phone = req.Phone.Trim();
        member.DateOfBirth = req.DateOfBirth;
        member.Status = req.Status;
        try
        {
            await db.SaveChangesAsync();
            return NoContent();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return Conflict("A member with this email already exists.");
        }
    }
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var member = await db.Members.FindAsync(id);
        if (member is null) return NotFound();

        var hasHistory = await db.Payments.AnyAsync(p => p.MemberId == id)
                      || await db.MemberMemberships.AnyAsync(mm => mm.MemberId == id)
                      || await db.AttendanceLogs.AnyAsync(a => a.MemberId == id);
        if (hasHistory)
            return Conflict("This member has payments, memberships or check-ins. Set the status to Cancelled instead of deleting.");

        db.Members.Remove(member);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id}/membership-status")]
    public async Task<ActionResult<MemberMembershipStatusDto>> GetMembershipStatus(int id)
    {
        var memberExists = await db.Members.AnyAsync(m => m.Id == id);
        if (!memberExists) return NotFound();
        var latest = await db.MemberMemberships
            .Include(mm => mm.MembershipPlan)
            .Where(mm => mm.MemberId == id)
            .OrderByDescending(mm => mm.EndDate)
            .FirstOrDefaultAsync();
        if (latest is null) return new MemberMembershipStatusDto("New", null, null, null);
        var now = DateTime.UtcNow;
        var state = MembershipStateCalculator.Get(latest.EndDate, DateTime.UtcNow);
        return new MemberMembershipStatusDto(state, latest.EndDate, latest.MembershipPlanId, latest.MembershipPlan.Name);
       

    }

    [HttpGet("{id}/payments")]
    public async Task<ActionResult<List<MemberPaymentDto>>> GetPayments(int id)
    {
        var memberExists = await db.Members.AnyAsync(m => m.Id == id);
        if (!memberExists) return NotFound();

        var payments = await db.Payments
            .Include(p => p.MembershipPlan)
            .Where(p => p.MemberId == id)
            .OrderByDescending(p => p.PaymentDate)
            .ToListAsync();

        // One query for all memberships of these payments (no N+1)
        var membershipIds = payments
            .Where(p => p.MemberMembershipId != null)
            .Select(p => p.MemberMembershipId!.Value)
            .ToList();

        var memberships = await db.MemberMemberships
            .Include(mm => mm.MembershipPlan)
            .Where(mm => membershipIds.Contains(mm.Id))
            .ToDictionaryAsync(mm => mm.Id);

        return payments.Select(p =>
        {
            MemberMembership? mm = null;
            if (p.MemberMembershipId.HasValue)
                memberships.TryGetValue(p.MemberMembershipId.Value, out mm);

            return new MemberPaymentDto(
                p.Id, p.Amount, p.PaymentDate, p.Status.ToString(), p.Notes,
                p.MembershipPlan?.Name ?? mm?.MembershipPlan.Name, mm?.StartDate, mm?.EndDate);
        }).ToList();
    }
}
