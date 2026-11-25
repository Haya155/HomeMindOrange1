
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class DashboardController : Controller
    {
        [HttpGet("company-dashboard")]
        public IActionResult Dashboard()
        {
            return View();
        }
    }
}
