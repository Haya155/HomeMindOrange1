
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Controllers
{
    public class DevicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DevicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("devices-demo")]
        public async Task<IActionResult> Index()
        {
            var devices = await _context.Devices
                .AsNoTracking()
                .ToListAsync();

            return View(devices);
        }
    }
}
