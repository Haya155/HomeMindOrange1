
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.ServiceCenter.Controllers
{
    [Area("ServiceCenter")]
    [Authorize(Roles = "ServiceCenter")]
    public class CompletionController : Controller
    {
        [HttpGet("service-center-completion")]
        public IActionResult Completion() => View();
    }
}
