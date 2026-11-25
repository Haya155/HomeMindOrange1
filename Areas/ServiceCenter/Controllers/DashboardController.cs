
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class DashboardController : Controller
    {
        [HttpGet("service-center-dashboard")]
        public IActionResult Dashboard() => View();
    }
}
