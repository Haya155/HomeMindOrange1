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
    public class ActiveServicesController : TechnicianControllerBase
    {
        public ActiveServicesController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager) : base(context, signInManager) { }

        [HttpGet("technician-active-services")]
        public async Task<IActionResult> ActiveServices() =>
            await IsApprovedAsync() ? View() : View("PendingApproval");
    }
}
