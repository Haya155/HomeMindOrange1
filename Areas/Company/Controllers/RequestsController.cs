
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Company.Controllers
{
    [Area("Company")]
    [Authorize(Roles = "CompanyAdmin")]
    public class RequestsController : Controller
    {
        [HttpGet("company-requests")]
        public IActionResult Requests()
        {
            return View();
        }
    }
}
