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

}


