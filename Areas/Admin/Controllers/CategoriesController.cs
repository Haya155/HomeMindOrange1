using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeMindOrange1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public CategoriesController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet("admin-categories")]
        public async Task<IActionResult> Categories(string? search)
        {
            var query = _db.Categories.AsNoTracking().Include(c => c.Devices)
                .Include(c => c.TechnicianCategories).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => c.Name.Contains(search));
            }
            ViewBag.Search = search;
            return View(await query.OrderBy(c => c.Name).ToListAsync());
        }

        [HttpPost("admin-categories/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string? name, string? description)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100 || description?.Length > 500)
            {
                TempData["CategoryMessage"] = "Enter a valid category name and description.";
                return RedirectToAction(nameof(Categories));
            }
            name = name.Trim();
            if (await _db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower()))
            {
                TempData["CategoryMessage"] = "Category already exists.";
                return RedirectToAction(nameof(Categories));
            }
            var category = new Category { Name = name, Description = description?.Trim() };
            _db.Categories.Add(category);
            await _db.SaveChangesAsync();
            TempData["CategoryMessage"] = "Category added.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost("admin-categories/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string? name, string? description)
        {
            var category = await _db.Categories.FindAsync(id);
            if (category == null) return NotFound();
            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100 || description?.Length > 500)
            {
                TempData["CategoryMessage"] = "Enter a valid category name and description.";
                return RedirectToAction(nameof(Categories));
            }
            name = name.Trim();
            if (await _db.Categories.AnyAsync(c => c.CategoryId != id && c.Name.ToLower() == name.ToLower()))
            {
                TempData["CategoryMessage"] = "Category already exists.";
                return RedirectToAction(nameof(Categories));
            }
            category.Name = name;
            category.Description = description?.Trim();
            await _db.SaveChangesAsync();
            TempData["CategoryMessage"] = "Category updated.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost("admin-categories/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _db.Categories.FindAsync(id);
            if (category == null) return NotFound();
            if (await _db.Devices.AnyAsync(d => d.CategoryId == id) ||
                await _db.TechnicianCategorys.AnyAsync(t => t.CategoryId == id))
            {
                TempData["CategoryMessage"] = "Cannot delete a category that is in use.";
                return RedirectToAction(nameof(Categories));
            }
            _db.Categories.Remove(category);
            try
            {
                await _db.SaveChangesAsync();
                TempData["CategoryMessage"] = "Category deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["CategoryMessage"] = "Cannot delete this category because it is in use.";
            }
            return RedirectToAction(nameof(Categories));
        }
    }
}
