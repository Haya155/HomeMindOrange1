using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.ViewComponents;

public sealed class AdminSidebarViewComponent(ApplicationDbContext db, ILogger<AdminSidebarViewComponent> logger)
    : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        // Reuse the inbox/dashboard count when supplied, otherwise query only the count.
        int? unread = ViewData["UnreadContactMessages"] as int?;
        if (unread is null)
        {
            try
            {
                unread = await db.ContactMessages.AsNoTracking().CountAsync(x => !x.IsRead);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A sidebar count should not prevent unrelated admin pages from rendering.
                logger.LogWarning(ex, "Unable to calculate the unread contact message count.");
            }
        }

        ViewData["SidebarUnreadCount"] = unread;
        return View("~/Areas/Admin/Views/Shared/Components/AdminSidebar/Default.cshtml");
    }
}
