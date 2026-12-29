using HomeMindOrange1.Areas.Admin.Infrastructure;
using HomeMindOrange1.Services;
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
        public async Task<IActionResult> Categories(string? search, int pageNumber = 1)
        {
            var query = _db.Categories.AsNoTracking().Include(c => c.Devices)
                .Include(c => c.TechnicianCategories).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => c.Name.Contains(search));
            }
            ViewBag.Search = search;
            var paged = await this.PageAsync(query.OrderBy(c => c.Name).ThenBy(c => c.CategoryId), pageNumber);
            return View(await paged.ToListAsync());
        }

        [HttpPost("admin-categories/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string? name, string? description, [FromServices] AuditLogService audit)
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
            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.Categories.Add(category);
            await _db.SaveChangesAsync();
            audit.Stage(User, "CategoryCreated", "Category", category.CategoryId, "Category created.", newValues: new { category.Name });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["CategoryMessage"] = "Category added.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost("admin-categories/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string? name, string? description, [FromServices] AuditLogService audit)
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
            var before = new { category.Name };
            var descriptionChanged = category.Description != description?.Trim();
            category.Name = name;
            category.Description = description?.Trim();
            audit.Stage(User, "CategoryUpdated", "Category", id, "Category updated.", before, new { category.Name, DescriptionChanged = descriptionChanged });
            await _db.SaveChangesAsync();
            TempData["CategoryMessage"] = "Category updated.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost("admin-categories/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, [FromServices] AuditLogService audit)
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
                audit.Stage(User, "CategoryDeleted", "Category", id, "Category deleted.", new { category.Name });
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
