
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class LocationsController : Controller
    {
        [HttpGet("company-locations")]
        public IActionResult Locations()
        {
            return View();
        }
    }
}
