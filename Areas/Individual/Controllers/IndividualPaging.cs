using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Individual.Controllers;

internal static class IndividualPaging
{
    public const int Size = 10;
    public static void Set(ViewDataDictionary view, int count, int requested, string key = "pageNumber")
    {
        var pages = Math.Max(1, (int)Math.Ceiling(count / (double)Size));
        view[key + "Current"] = Math.Clamp(requested, 1, pages);
        view[key + "Pages"] = pages;
        view[key + "Total"] = count;
    }
    public static async Task<IQueryable<T>> Apply<T>(IQueryable<T> ordered, ViewDataDictionary view, int requested, string key = "pageNumber")
    {
        Set(view, await ordered.CountAsync(), requested, key);
        return ordered.Skip(((int)view[key + "Current"]! - 1) * Size).Take(Size);
    }
}
