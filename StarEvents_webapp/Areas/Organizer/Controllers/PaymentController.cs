using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicketing.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace EventTicketing.Areas.Organizer.Controllers
{
    [Area("Organizer")]
    [Authorize(Roles = "Organizer")]
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public PaymentController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Organizer/Payment
        // GET: Organizer/Payment
        public async Task<IActionResult> Index(int? eventId, DateTime? startDate, DateTime? endDate)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized();

            // Get Organizer's events
            var organizerEvents = await _context.Events
                .Where(e => e.OrganizerId == currentUser.Id)
                .OrderByDescending(e => e.StartDate)
                .ToListAsync();

            // Build payment query
            var paymentsQuery = _context.Payments
                .Include(p => p.Booking)
                    .ThenInclude(b => b.Event)
                .Include(p => p.Booking)
                    .ThenInclude(b => b.User)
                .Where(p => organizerEvents.Select(e => e.EventId).Contains(p.Booking.EventId))
                .AsQueryable();

            // Apply filters
            if (eventId.HasValue)
                paymentsQuery = paymentsQuery.Where(p => p.Booking.EventId == eventId.Value);

            if (startDate.HasValue)
                paymentsQuery = paymentsQuery.Where(p => p.PaymentDate >= startDate.Value);

            if (endDate.HasValue)
                paymentsQuery = paymentsQuery.Where(p => p.PaymentDate <= endDate.Value);

            // Get filtered list
            var paymentsList = await paymentsQuery
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            // Pass data to view
            ViewBag.Events = organizerEvents;
            ViewBag.SelectedEventId = eventId;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View(paymentsList);
        }

    }
}
