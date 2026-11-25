
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class RequestsController : Controller
    {
        [HttpGet("service-center-requests")]
        public IActionResult Requests() => View();
    }
}
