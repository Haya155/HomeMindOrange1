
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class EquipmentController : Controller
    {
        [HttpGet("company-add-equipment")]
        public IActionResult AddEquipment()
        {
            return View();
        }

        [HttpGet("company-equipment")]
        public IActionResult Equipment()
        {
            return View();
        }
    }
}
