
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class ReportsController : Controller
    {
        [HttpGet("company-reports")]
        public IActionResult Reports()
        {
            return View();
        }
    }
}
