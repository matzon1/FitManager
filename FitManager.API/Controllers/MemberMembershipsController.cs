using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitManager.API.Controllers;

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


