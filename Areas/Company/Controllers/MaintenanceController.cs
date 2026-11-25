
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class MaintenanceController : Controller
    {
        [HttpGet("company-maintenance")]
        public IActionResult Maintenance()
        {
            return View();
        }
    }
}
