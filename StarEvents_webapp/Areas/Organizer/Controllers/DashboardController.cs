using StarEvents_webapp.Models;
using StarEvents_webapp.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using EventTicketing.Models;
using EventTicketing;

namespace StarEvents_webapp.Areas.Organizer.Controllers
{
    [Area("Organizer")]
    [Authorize(Roles = "Organizer")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public DashboardController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =======================================================
        // GET: Organizer/Dashboard/Index
        // Organizer-specific dashboard (shows only their data)
        // =======================================================
        public async Task<IActionResult> Index()
        {
            try
            {
                var organizer = await _userManager.GetUserAsync(User);
                if (organizer == null)
                    return Unauthorized();

                // --- 1. Popular Events ---
                var popularEventsData = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b =>
                        b.Event != null &&
                        b.Event.OrganizerId == organizer.Id &&
                        (b.Status == BookingStatus.Paid || b.Status == BookingStatus.Pending))
                    .GroupBy(b => b.EventId)
                    .Select(g => new PopularEventViewModel
                    {
                        EventId = g.Key,
                        Title = g.First().Event.Title ?? "Untitled Event",
                        ImageUrl = g.First().Event.ImageUrl,
                        BookingCount = g.Sum(b => b.Quantity),
                        TotalRevenue = g.Sum(b => b.TotalAmount)
                    })
                    .OrderByDescending(vm => vm.BookingCount)
                    .Take(4)
                    .ToListAsync();

                // --- 2. Recent Orders ---
                var recentOrdersData = await _context.Payments
                    .Include(p => p.Booking)
                        .ThenInclude(b => b.Event)
                    .Include(p => p.Booking.User)
                    .Where(p =>
                        p.Booking != null &&
                        p.Booking.Event != null &&
                        p.Booking.Event.OrganizerId == organizer.Id)
                    .OrderByDescending(p => p.PaymentDate)
                    .Take(10)
                    .Select(p => new RecentOrderViewModel
                    {
                        PaymentId = p.PaymentId.ToString(),
                        CustomerName = (p.Booking.User.FirstName ?? "") + " " + (p.Booking.User.LastName ?? ""),
                        EventTitle = p.Booking.Event.Title ?? "Untitled Event",
                        Amount = p.Amount,
                        PaymentDate = p.PaymentDate,
                        Status = p.Status == PaymentStatus.Completed ? "Confirmed" :
                                 p.Status == PaymentStatus.Pending && p.Booking.Status == BookingStatus.PayLater ? "Pending" :
                                 p.Status.ToString()
                    })
                    .ToListAsync();

                // --- 3. Organizer Stats ---
                decimal totalSales = await _context.Payments
                    .Include(p => p.Booking)
                        .ThenInclude(b => b.Event)
                    .Where(p =>
                        p.Status == PaymentStatus.Completed &&
                        p.Booking != null &&
                        p.Booking.Event.OrganizerId == organizer.Id)
                    .SumAsync(p => (decimal?)p.Amount) ?? 0;

                int totalEvents = await _context.Events
                    .Where(e => e.OrganizerId == organizer.Id)
                    .CountAsync();

                // --- 4. Build ViewModel ---
                var viewModel = new DashboardViewModel
                {
                    TotalSales = totalSales,
                    TotalEvents = totalEvents,
                    PopularEvents = popularEventsData,
                    RecentOrders = recentOrdersData
                };

                ViewBag.OrganizerName = organizer.FullName;
                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading dashboard: " + ex.Message;
                return View(new DashboardViewModel
                {
                    TotalSales = 0,
                    TotalEvents = 0,
                    PopularEvents = new List<PopularEventViewModel>(),
                    RecentOrders = new List<RecentOrderViewModel>()
                });
            }
        }

        // =======================================================
        // GET: Organizer/Dashboard/Payment
        // Shows all payments for this organizer's events
        // =======================================================
        public async Task<IActionResult> Payment()
        {
            var organizer = await _userManager.GetUserAsync(User);
            if (organizer == null)
                return Unauthorized();

            var allOrdersData = await _context.Payments
                .Include(p => p.Booking)
                    .ThenInclude(b => b.Event)
                .Include(p => p.Booking.User)
                .Where(p =>
                    p.Booking != null &&
                    p.Booking.Event != null &&
                    p.Booking.Event.OrganizerId == organizer.Id)
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new RecentOrderViewModel
                {
                    PaymentId = p.PaymentId.ToString(),
                    CustomerName = (p.Booking.User.FirstName ?? "") + " " + (p.Booking.User.LastName ?? ""),
                    EventTitle = p.Booking.Event.Title ?? "Untitled Event",
                    Amount = p.Amount,
                    PaymentDate = p.PaymentDate,
                    Status = p.Status == PaymentStatus.Completed ? "Confirmed" :
                             p.Status == PaymentStatus.Pending && p.Booking.Status == BookingStatus.PayLater ? "Pending" :
                             p.Status.ToString()
                })
                .ToListAsync();

            var viewModel = new DashboardViewModel
            {
                RecentOrders = allOrdersData
            };

            ViewBag.Title = "All Orders for Your Events";
            return View(viewModel);
        }
    }
}
