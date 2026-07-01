using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicketing.Data;
using EventTicketing.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace EventTicketing.Controllers
{
    public class EventController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EventController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Event
        public async Task<IActionResult> Index(string? search, string? category, string? startDate)
        {
            // Base query with navigation properties included
            var eventsQuery = _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Organizer)
                .Include(e => e.Category)
                .AsQueryable();

            // Filter by search term (title or description) - Case-insensitive
            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.Trim().ToLower();
                eventsQuery = eventsQuery.Where(e =>
                    (!string.IsNullOrEmpty(e.Title) && e.Title.ToLower().Contains(searchLower)) ||
                    (!string.IsNullOrEmpty(e.Description) && e.Description.ToLower().Contains(searchLower)));
            }

            // Filter by category name (Fixed InvalidOperationException)
            if (!string.IsNullOrWhiteSpace(category))
            {
                string categoryLower = category.Trim().ToLower();

                // FIX: Use ToLower() on both sides for EF Core translatable, case-insensitive comparison.
                eventsQuery = eventsQuery.Where(e =>
                    e.Category != null && e.Category.Name != null && e.Category.Name.ToLower() == categoryLower);
            }

            // Filter by date range (Start to End Date)
            if (!string.IsNullOrWhiteSpace(startDate) && DateTime.TryParse(startDate, out DateTime parsedDate))
            {
                // 🚀 FIX APPLIED HERE: Checks if the parsed date falls within the event's StartDate and EndDate (inclusive).
                // We use .Date to compare only the calendar day, ignoring time components.
                eventsQuery = eventsQuery.Where(e =>
                    e.StartDate.Date <= parsedDate.Date &&
                    e.EndDate.Date >= parsedDate.Date
                );
            }

            // Order by StartDate ascending
            var eventsList = await eventsQuery
                .OrderBy(e => e.StartDate)
                .ToListAsync();

            // Prepare categories for filter dropdown
            var categories = await _context.Categories
                .Select(c => c.Name)
                .Where(name => name != null)
                .Distinct()
                .ToListAsync();

            ViewBag.Categories = categories ?? new List<string>();

            return View(eventsList);
        }

        // GET: /Event/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var eventItem = await _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Organizer)
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.EventId == id);

            if (eventItem == null)
            {
                return NotFound();
            }

            return View(eventItem);
        }
    }
}