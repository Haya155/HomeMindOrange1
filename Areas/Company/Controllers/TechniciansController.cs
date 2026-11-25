
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class TechniciansController : Controller
    {
        [HttpGet("company-technicians")]
        public IActionResult Technicians()
        {
            return View();
        }
    }
}
