
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CompaniesController : Controller
    {
        [HttpGet("admin-companies")]
        public IActionResult Companies() => RedirectToAction("Users", "Users", new { area = "Admin", type = "CompanyAdmin" });
    }
}
