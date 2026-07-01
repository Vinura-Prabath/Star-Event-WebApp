using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicketing.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace EventTicketing.Areas.Organizer.Controllers
{
    [Area("Organizer")]
    [Authorize(Roles = "Organizer")]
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

        // ✅ GET: Organizer/Event
        public async Task<IActionResult> Index(string? search)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return RedirectToAction("Login", "Account", new { area = "Identity" });

            var eventsQuery = _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Category)
                .Where(e => e.OrganizerId == currentUser.Id)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                eventsQuery = eventsQuery.Where(e => e.Title.Contains(search) || e.Description.Contains(search));

            var eventsList = await eventsQuery.OrderByDescending(e => e.StartDate).ToListAsync();

            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Venues = await _context.Venues.ToListAsync();
            ViewBag.CurrentOrganizerName = currentUser.FullName;

            return View(eventsList);
        }

        // ✅ GET: Organizer/Event/Create
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Venues = await _context.Venues.ToListAsync();
            ViewBag.CurrentOrganizerName = currentUser?.FullName ?? "N/A";
            ViewBag.CurrentOrganizerId = currentUser?.Id;
            return View();
        }

        // ✅ POST: Organizer/Event/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Event @event, IFormFile? ImageUrl)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = string.Join("; ", ModelState.Values
                                              .SelectMany(v => v.Errors)
                                              .Select(e => e.ErrorMessage));
                    TempData["Error"] = "Validation failed: " + errors;

                    var eventsList = await _context.Events
                        .Include(e => e.Venue)
                        .Include(e => e.Category)
                        .Where(e => e.OrganizerId == currentUser.Id)
                        .OrderByDescending(e => e.StartDate)
                        .ToListAsync();

                    ViewBag.Categories = await _context.Categories.ToListAsync();
                    ViewBag.Venues = await _context.Venues.ToListAsync();
                    ViewBag.CurrentOrganizerName = currentUser.FullName;
                    ViewBag.CurrentOrganizerId = currentUser.Id;

                    return View("Index", eventsList);
                }

                // ✅ Handle image upload
                if (ImageUrl != null && ImageUrl.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(ImageUrl.FileName);
                    var path = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                        await ImageUrl.CopyToAsync(stream);

                    @event.ImageUrl = "/uploads/" + fileName;
                }

                // ✅ Assign current organizer
                @event.OrganizerId = currentUser.Id;

                // ✅ Set available tickets same as total tickets
                @event.AvailableTickets = @event.TotalTickets;

                _context.Events.Add(@event);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Event created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error creating event: " + ex.Message;

                var eventsList = await _context.Events
                    .Include(e => e.Venue)
                    .Include(e => e.Category)
                    .Where(e => e.OrganizerId == currentUser.Id)
                    .OrderByDescending(e => e.StartDate)
                    .ToListAsync();

                ViewBag.Categories = await _context.Categories.ToListAsync();
                ViewBag.Venues = await _context.Venues.ToListAsync();
                ViewBag.CurrentOrganizerName = currentUser.FullName;
                ViewBag.CurrentOrganizerId = currentUser.Id;

                return View("Index", eventsList);
            }
        }

        // ✅ GET: Organizer/Event/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var @event = await _context.Events.FindAsync(id);
            if (@event == null || @event.OrganizerId != currentUser.Id)
                return NotFound();

            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Venues = await _context.Venues.ToListAsync();
            ViewBag.CurrentOrganizerName = currentUser.FullName;

            return View(@event);
        }

        // ✅ POST: Organizer/Event/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Event @event, IFormFile? ImageUrl)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var existingEvent = await _context.Events.FirstOrDefaultAsync(e => e.EventId == id && e.OrganizerId == currentUser.Id);
            if (existingEvent == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // ✅ Handle image upload
                    if (ImageUrl != null && ImageUrl.Length > 0)
                    {
                        var fileName = Guid.NewGuid() + Path.GetExtension(ImageUrl.FileName);
                        var path = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", fileName);

                        using (var stream = new FileStream(path, FileMode.Create))
                            await ImageUrl.CopyToAsync(stream);

                        existingEvent.ImageUrl = "/uploads/" + fileName;
                    }

                    // ✅ Preserve sold ticket count before editing
                    int previousTotal = existingEvent.TotalTickets;
                    int previousAvailable = existingEvent.AvailableTickets;
                    int soldTickets = previousTotal - previousAvailable;

                    // ✅ Update fields
                    existingEvent.Title = @event.Title;
                    existingEvent.Description = @event.Description;
                    existingEvent.CategoryId = @event.CategoryId;
                    existingEvent.VenueId = @event.VenueId;
                    existingEvent.StartDate = @event.StartDate;
                    existingEvent.EndDate = @event.EndDate;
                    existingEvent.TicketPrice = @event.TicketPrice;
                    existingEvent.TotalTickets = @event.TotalTickets;
                    existingEvent.Status = @event.Status;
                    existingEvent.TicketDetails = string.IsNullOrWhiteSpace(@event.TicketDetails) ? "N/A" : @event.TicketDetails;

                    // ✅ Recalculate available tickets correctly
                    if (@event.TotalTickets >= soldTickets)
                    {
                        existingEvent.AvailableTickets = @event.TotalTickets - soldTickets;
                    }
                    else
                    {
                        existingEvent.AvailableTickets = 0;
                    }

                    await _context.SaveChangesAsync();
                    TempData["Message"] = "Event updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Error updating event: " + ex.Message;
                }
            }

            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Venues = await _context.Venues.ToListAsync();
            ViewBag.CurrentOrganizerName = currentUser.FullName;
            return View(@event);
        }

        // ✅ POST: Organizer/Event/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var @event = await _context.Events.FirstOrDefaultAsync(e => e.EventId == id && e.OrganizerId == currentUser.Id);
            if (@event == null)
                return NotFound();

            _context.Events.Remove(@event);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Event deleted successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
