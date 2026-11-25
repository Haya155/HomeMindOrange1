
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class ProfileController : Controller
    {
        [HttpGet("service-center-profile")]
        public IActionResult Profile() => View();
    }
}
