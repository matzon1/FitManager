using FitManager.API.Data;
using FitManager.API.DTOs;
using FitManager.API.Models;
using FitManager.API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Numerics;

namespace FitManager.API.Controllers;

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
        var (startOfMonth, endOfMonth) = GymClock.GetMonth(now);
        var paidAmounts = await db.Payments
            .Where(p => p.Status == PaymentStatus.Paid && p.PaymentDate >= startOfMonth && p.PaymentDate < endOfMonth)
            .Select(p => p.Amount)
            .ToListAsync();

        var revenueThisMonth = paidAmounts.Sum();
        var startOfToday = GymClock.GetDay(now).Start;
        var endOfToday = GymClock.GetDay(now).End;
        var checkInsToday = await db.AttendanceLogs.CountAsync(a => a.CheckInTime >= startOfToday && a.CheckInTime < endOfToday);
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


