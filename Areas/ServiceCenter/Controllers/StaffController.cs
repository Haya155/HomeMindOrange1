
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class StaffController : Controller
    {
        [HttpGet("service-center-staff")]
        public IActionResult Staff() => View();
    }
}
