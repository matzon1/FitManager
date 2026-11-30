using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FitManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MembersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<MemberDto>>> GetAll(string? search, int page = 1, int pageSize = 20)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query =  db.Members.AsQueryable();
        

        if (!string.IsNullOrWhiteSpace(search))
        query = query.Where(m => m.FirstName.Contains(search) || m.LastName.Contains(search) || m.Email.Contains(search));
        var total = await query.CountAsync();

        var items = await query
            .OrderBy(m => m.LastName).ThenBy(m => m.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MemberDto(m.Id, m.FirstName, m.LastName, m.Email, m.Phone, m.DateOfBirth, m.JoinDate, m.Status.ToString()))
            .ToListAsync();

        return new PagedResult<MemberDto>(items, total, page, pageSize);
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
        var member = new Member
        {
            FirstName = req.FirstName, LastName = req.LastName,
            Email = req.Email, Phone = req.Phone, DateOfBirth = req.DateOfBirth
        };
        db.Members.Add(member);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = member.Id },
            new MemberDto(member.Id, member.FirstName, member.LastName, member.Email, member.Phone, member.DateOfBirth, member.JoinDate, member.Status.ToString()));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, UpdateMemberRequest req)
    {
        var member = await db.Members.FindAsync(id);
        if (member is null) return NotFound();
        member.FirstName = req.FirstName;
        member.LastName = req.LastName;
        member.Phone = req.Phone;
        member.Status = req.Status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var member = await db.Members.FindAsync(id);
        if (member is null) return NotFound();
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
        var state = latest.EndDate < now ? "Expired"
            : latest.EndDate <= now.AddDays(30) ? "Expiring Soon"
            : "Active";
        return new MemberMembershipStatusDto(state, latest.EndDate, latest.MembershipPlanId, latest.MembershipPlan.Name);
       

    }
}
