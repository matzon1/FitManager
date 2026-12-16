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
public class MembershipPlansController(AppDbContext db, IValidator<CreateMembershipPlanRequest> validator) : ControllerBase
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
        var validationResult = await validator.ValidateAsync(req);
        if (!validationResult.IsValid) return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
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


