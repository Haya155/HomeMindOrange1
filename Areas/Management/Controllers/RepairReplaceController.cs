using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeMindOrange1.Areas.Management.Controllers
{
    [Area("Management")]
    [Authorize(Roles = "Individual,CompanyAdmin")]
    public class RepairReplaceController : Controller
    {
        [HttpGet("management/repair-replace")]
        public IActionResult RepairReplace(int? device)
        {
            var path = User.IsInRole("CompanyAdmin") ? "/company-ai-assistant" : "/ai-assistant";
            return LocalRedirect(device is > 0 ? path + "?deviceId=" + device.Value : path);
        }
    }
}
