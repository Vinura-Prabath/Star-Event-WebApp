using EventTicketing;
using EventTicketing.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CategoryController : Controller
    {
        private readonly ApplicationDbContext _context;
        public CategoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Category
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories.OrderBy(c => c.Id).ToListAsync();
            return View(categories);
        }

        // POST: Admin/Category/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Category name is required.";
                return RedirectToAction(nameof(Index));
            }

            var cat = new Category { Name = name.Trim() };
            _context.Categories.Add(cat);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Category created successfully!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Category/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name)
        {
            if (id <= 0 || string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Invalid category data.";
                return RedirectToAction(nameof(Index));
            }

            var cat = await _context.Categories.FindAsync(id);
            if (cat == null)
            {
                TempData["Error"] = "Category not found.";
                return RedirectToAction(nameof(Index));
            }

            cat.Name = name.Trim();
            _context.Categories.Update(cat);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Category updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Category/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var cat = await _context.Categories.FindAsync(id);
            if (cat == null)
            {
                TempData["Error"] = "Category not found.";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Remove(cat);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Category deleted successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
