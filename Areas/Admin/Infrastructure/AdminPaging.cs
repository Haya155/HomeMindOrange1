using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace HomeMindOrange1.Areas.Admin.Infrastructure;
public static class AdminPaging
{
    public const int Size = 10;
    public static async Task<IQueryable<T>> PageAsync<T>(this Controller controller, IOrderedQueryable<T> query, int pageNumber)
    {
        var total = await query.CountAsync();
        var current = Set(controller, total, pageNumber);
        return query.Skip((current - 1) * Size).Take(Size);
    }
    public static int Set(Controller controller, int total, int pageNumber)
    {
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)Size));
        int current = Math.Clamp(pageNumber, 1, pages);
        controller.ViewData["AdminTotal"] = total;
        controller.ViewData["AdminPages"] = pages;
        controller.ViewData["AdminPageNumber"] = current;
        return current;
    }
}
