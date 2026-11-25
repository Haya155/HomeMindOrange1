using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using HomeMindOrange1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Filters;
namespace HomeMindOrange1.Areas.Technician.Controllers
{
    [Area("Technician")]
    [Authorize(Roles = "Technician")]
    public class ServiceCompletionController : TechnicianControllerBase
    {
        public ServiceCompletionController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager) : base(context, signInManager) { }

        [HttpGet("service-completion")]
        public async Task<IActionResult> ServiceCompletion() =>
            await IsApprovedAsync() ? View() : View("PendingApproval");
    }
}
