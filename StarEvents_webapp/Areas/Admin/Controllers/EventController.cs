using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EventTicketing.Models;

namespace EventTicketing.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class EventController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly UserManager<User> _userManager;

        public EventController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment, UserManager<User> userManager)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
            _userManager = userManager;
        }

        // ============================
        // GET: Admin/Event
        // ============================
        public async Task<IActionResult> Index(string? search, int? categoryId, int? venueId)
        {
            var eventsQuery = _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Category)
                .Include(e => e.Organizer)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                eventsQuery = eventsQuery.Where(e =>
                    e.Title.Contains(search) || e.Description.Contains(search));
            }

            if (categoryId.HasValue)
                eventsQuery = eventsQuery.Where(e => e.CategoryId == categoryId.Value);

            if (venueId.HasValue)
                eventsQuery = eventsQuery.Where(e => e.VenueId == venueId.Value);

            var eventsList = await eventsQuery.OrderBy(e => e.StartDate).ToListAsync();

            ViewBag.Categories = await _context.Categories.ToListAsync() ?? new List<Category>();
            ViewBag.Venues = await _context.Venues.ToListAsync() ?? new List<Venue>();
            ViewBag.Organizers = await GetOrganizersAsync();

            return View(eventsList);
        }

        // Helper: Get all Organizers
        private async Task<List<User>> GetOrganizersAsync()
        {
            var allUsers = await _context.Users.Where(u => u.IsActive).ToListAsync();
            var organizers = new List<User>();

            foreach (var user in allUsers)
            {
                if (await _userManager.IsInRoleAsync(user, "Organizer"))
                    organizers.Add(user);
            }

            return organizers;
        }

        // ============================
        // POST: Admin/Event/Create
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Event @event, IFormFile? ImageUrl)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fill all required fields.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Handle image upload
                if (ImageUrl != null && ImageUrl.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(ImageUrl.FileName);
                    var path = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await ImageUrl.CopyToAsync(stream);
                    }

                    @event.ImageUrl = "/uploads/" + fileName;
                }

                // ✅ Initially, available tickets = total tickets
                @event.AvailableTickets = @event.TotalTickets;

                _context.Events.Add(@event);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Event created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to create event: " + ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // ============================
        // GET: Admin/Event/Edit
        // ============================
        public async Task<IActionResult> Edit(int id)
        {
            var @event = await _context.Events.FindAsync(id);
            if (@event == null) return NotFound();

            ViewBag.Categories = await _context.Categories.ToListAsync() ?? new List<Category>();
            ViewBag.Venues = await _context.Venues.ToListAsync() ?? new List<Venue>();
            ViewBag.Organizers = await GetOrganizersAsync();

            return View(@event);
        }

        // ============================
        // POST: Admin/Event/Edit
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Event @event, IFormFile? ImageUrl)
        {
            if (id != @event.EventId)
                return NotFound();

            ModelState.Remove("Category");
            ModelState.Remove("Venue");
            ModelState.Remove("Organizer");
            ModelState.Remove("Bookings");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Validation failed. Please correct the errors.";
                ViewBag.Categories = await _context.Categories.ToListAsync();
                ViewBag.Venues = await _context.Venues.ToListAsync();
                ViewBag.Organizers = await GetOrganizersAsync();
                return View(@event);
            }

            try
            {
                var existingEvent = await _context.Events.FirstOrDefaultAsync(e => e.EventId == id);
                if (existingEvent == null) return NotFound();

                // Handle image upload
                if (ImageUrl != null && ImageUrl.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(ImageUrl.FileName);
                    var path = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", fileName);
                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await ImageUrl.CopyToAsync(stream);
                    }
                    existingEvent.ImageUrl = "/uploads/" + fileName;
                }

                // Store previous ticket data
                int previousTotal = existingEvent.TotalTickets;
                int previousAvailable = existingEvent.AvailableTickets;
                int soldTickets = previousTotal - previousAvailable;

                // Update editable fields
                existingEvent.Title = @event.Title;
                existingEvent.Description = @event.Description;
                existingEvent.CategoryId = @event.CategoryId;
                existingEvent.VenueId = @event.VenueId;
                existingEvent.OrganizerId = @event.OrganizerId;
                existingEvent.TicketPrice = @event.TicketPrice;
                existingEvent.TotalTickets = @event.TotalTickets;
                existingEvent.TicketDetails = string.IsNullOrWhiteSpace(@event.TicketDetails) ? "N/A" : @event.TicketDetails;
                existingEvent.StartDate = @event.StartDate;
                existingEvent.EndDate = @event.EndDate;
                existingEvent.Status = @event.Status;

                // ✅ Recalculate available tickets correctly
                if (@event.TotalTickets >= soldTickets)
                {
                    existingEvent.AvailableTickets = @event.TotalTickets - soldTickets;
                }
                else
                {
                    // Prevent negative availability
                    existingEvent.AvailableTickets = 0;
                }

                await _context.SaveChangesAsync();
                TempData["Message"] = "Event updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to update event: " + (ex.InnerException?.Message ?? ex.Message);
                ViewBag.Categories = await _context.Categories.ToListAsync();
                ViewBag.Venues = await _context.Venues.ToListAsync();
                ViewBag.Organizers = await GetOrganizersAsync();
                return View(@event);
            }
        }

        // ============================
        // POST: Admin/Event/Delete
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var @event = await _context.Events.FindAsync(id);
            if (@event == null) return NotFound();

            _context.Events.Remove(@event);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Event deleted successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
