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
    public class DashboardController : TechnicianControllerBase
    {
        public DashboardController(ApplicationDbContext context, SignInManager<ApplicationUser> signInManager) : base(context, signInManager) { }

        [HttpGet("/technician-dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.IsApproved = await IsApprovedAsync();
            return View();
        }
    }
}
