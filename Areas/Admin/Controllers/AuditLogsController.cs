using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuditLogsController(ApplicationDbContext db) : Controller
{
    private const int PageSize = 10;

    [HttpGet("admin-audit-logs", Name = "AdminAuditLogs")]
    public async Task<IActionResult> Index(string? search, string? eventType, string? entityType,
        string? outcome, DateTime? from, DateTime? to, int pageNumber = 1, string? timeZone = null)
    {
        var ar = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        var zone = ResolveZone(timeZone);
        bool invalidDate = !ModelState.IsValid || (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date);
        bool invalidZone = zone == null;
        zone ??= TimeZoneInfo.Utc;
        search = Clean(search, 160);
        eventType = Clean(eventType, 80);
        entityType = Clean(entityType, 80);
        outcome = outcome is "success" or "failure" ? outcome : "";
        var all = db.AuditLogs.AsNoTracking();
        ViewBag.EventTypes = await all.Select(x => x.Action).Distinct().OrderBy(x => x).ToListAsync();
        ViewBag.EntityTypes = await all.Select(x => x.EntityType).Distinct().OrderBy(x => x).ToListAsync();
        var query = all;
        if (search.Length > 0)
        {
            var compact = search.Replace(" ", "");
            query = query.Where(x => x.UserId.Contains(search) || x.EntityId.Contains(search) ||
                x.Action.Contains(compact) || x.Description.Contains(search) ||
                db.Users.Any(u => u.Id == x.UserId && (u.FullName.Contains(search) ||
                    (u.UserName != null && u.UserName.Contains(search)))));
        }
        if (eventType.Length > 0) query = query.Where(x => x.Action == eventType);
        if (entityType.Length > 0) query = query.Where(x => x.EntityType == entityType);
        if (outcome == "success") query = query.Where(x => x.IsSuccessful);
        if (outcome == "failure") query = query.Where(x => !x.IsSuccessful);

        // Date inputs represent calendar days in the selected/browser time zone.
        // An exclusive next-day boundary includes the entire last day, including DST days.
        if (invalidDate)
        {
            ViewBag.FilterError = ar ? "تحققي من ترتيب التواريخ وصحتها." : "Enter valid dates, with From Date on or before To Date.";
            query = query.Where(x => false);
        }
        else if (invalidZone && (from.HasValue || to.HasValue))
        {
            ViewBag.FilterError = ar ? "تعذر تحديد المنطقة الزمنية. أعيدي تطبيق التصفية." : "Time zone unavailable. Please apply the filters again.";
            query = query.Where(x => false);
        }
        else
        {
            if (from.HasValue)
            {
                var start = DayStartUtc(from.Value.Date, zone);
                query = query.Where(x => x.CreatedAt >= start);
            }
            if (to.HasValue && to.Value.Date < DateTime.MaxValue.Date)
            {
                var end = DayStartUtc(to.Value.Date.AddDays(1), zone);
                query = query.Where(x => x.CreatedAt < end);
            }
        }

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        pageNumber = Math.Clamp(pageNumber, 1, pages);
        var items = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.AuditLogId)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync();

        ViewBag.ActorNames = await ActorNamesAsync(items.Select(x => x.UserId).Distinct().ToArray());
        ViewBag.Search = search;
        ViewBag.EventType = eventType;
        ViewBag.EntityType = entityType;
        ViewBag.Outcome = outcome;
        ViewBag.From = from?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        ViewBag.To = to?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        ViewBag.Total = total;
        ViewBag.Pages = pages;
        ViewBag.PageNumber = pageNumber;
        ViewBag.TimeZone = invalidZone ? "" : string.IsNullOrWhiteSpace(timeZone)
            ? (from.HasValue || to.HasValue ? "UTC" : "") : timeZone;
        ViewBag.DisplayZone = zone;
        return View(items);
    }

    [HttpGet("admin-audit-logs/{id:long}", Name = "AdminAuditLogDetails")]
    public async Task<IActionResult> Details(long id, string? timeZone = null)
    {
        var item = await db.AuditLogs.AsNoTracking().SingleOrDefaultAsync(x => x.AuditLogId == id);
        if (item == null) return NotFound();
        var zone = ResolveZone(timeZone);
        ViewBag.TimeZone = zone != null ? timeZone ?? "" : "";
        ViewBag.DisplayZone = zone ?? TimeZoneInfo.Utc;
        var actors = await ActorNamesAsync(new[] { item.UserId });
        ViewBag.ActorName = actors.GetValueOrDefault(item.UserId);
        return View(item);
    }

    private async Task<Dictionary<string, string>> ActorNamesAsync(string[] actorIds)
    {
        if (actorIds.Length == 0) return new();
        var actors = await db.Users.AsNoTracking().Where(u => actorIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.UserName }).ToListAsync();
        return actors.ToDictionary(u => u.Id,
            u => !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName : u.UserName ?? "");
    }

    private static TimeZoneInfo? ResolveZone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return TimeZoneInfo.Utc;
        if (id.Length > 100) return null;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (TimeZoneNotFoundException) { return null; }
        catch (InvalidTimeZoneException) { return null; }
    }

    private static DateTime DayStartUtc(DateTime day, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(day.Date, DateTimeKind.Unspecified);
        // Some zones change offsets at midnight or skip an entire civil date.
        while (zone.IsInvalidTime(local) && local < DateTime.MaxValue.AddMinutes(-1))
            local = local.AddMinutes(1);
        if (zone.IsAmbiguousTime(local))
            return new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max()).UtcDateTime;
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    private static string Clean(string? value, int maxLength)
    {
        var clean = value?.Trim() ?? "";
        return clean.Length > maxLength ? clean[..maxLength] : clean;
    }
}
