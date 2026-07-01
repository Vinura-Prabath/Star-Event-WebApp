using EventTicketing.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventTicketing.Areas.Organizer.Controllers
{
    [Area("Organizer")]
    [Authorize(Roles = "Organizer")]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public BookingController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Organizer/Booking
        public async Task<IActionResult> Index(int? eventId, DateTime? startDate, DateTime? endDate)
        {
            var organizer = await _userManager.GetUserAsync(User);

            if (organizer == null)
                return Unauthorized();

            // Get bookings for events owned by the current organizer
            var bookingsQuery = _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.User)
                .Where(b => b.Event.OrganizerId == organizer.Id)
                .AsQueryable();

            // Filter by event
            if (eventId.HasValue)
            {
                bookingsQuery = bookingsQuery.Where(b => b.EventId == eventId.Value);
            }

            // Filter by date range
            if (startDate.HasValue)
            {
                bookingsQuery = bookingsQuery.Where(b => b.BookingDate >= startDate.Value);
            }
            if (endDate.HasValue)
            {
                bookingsQuery = bookingsQuery.Where(b => b.BookingDate <= endDate.Value);
            }

            var bookings = await bookingsQuery
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            // Populate dropdown and current filter values
            ViewBag.Events = await _context.Events
                .Where(e => e.OrganizerId == organizer.Id)
                .ToListAsync();
            ViewBag.SelectedEventId = eventId;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View(bookings);
        }


        // GET: Organizer/Booking/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var organizer = await _userManager.GetUserAsync(User);
            if (organizer == null)
                return Unauthorized();

            var booking = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.User)
                .Include(b => b.Payment)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Event.OrganizerId == organizer.Id);

            if (booking == null)
                return NotFound();

            return View(booking);
        }
    }
}
