
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class NotificationsController : Controller
    {
        [HttpGet("service-center-notifications")]
        public IActionResult Notifications() => View();
    }
}
