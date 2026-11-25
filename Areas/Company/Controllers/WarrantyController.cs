
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class WarrantyController : Controller
    {
        [HttpGet("company-warranty")]
        public IActionResult Warranty()
        {
            return View();
        }
    }
}
