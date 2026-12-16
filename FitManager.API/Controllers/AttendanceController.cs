using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using FitManager.API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FitManager.API.Services;

namespace FitManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<AttendanceLogDto>> GetToday()
    {
        var now = DateTime.UtcNow;
        var startOfToday = GymClock.GetDay(now).Start;
        var endOfToday = GymClock.GetDay(now).End;
        return await db.AttendanceLogs
            .Include(a => a.Member)
            .Where(a => (a.CheckInTime >= startOfToday && a.CheckInTime < endOfToday) || a.CheckOutTime == null)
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


