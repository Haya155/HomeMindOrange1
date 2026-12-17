using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Localization;
namespace HomeMindOrange1.Controllers;
[Route("preferences")]
public class PreferencesController : Controller
{
    [HttpPost("language"), ValidateAntiForgeryToken]
    public IActionResult Language(string culture, string? returnUrl)
    {
        if (culture != "ar" && culture != "en") return BadRequest();
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax, Secure = Request.IsHttps });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/"));
    }
}