
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class ProfileController : Controller
    {
        [HttpGet("company-profile")]
        public IActionResult Profile()
        {
            return View();
        }
    }
}
