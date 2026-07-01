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
// Note: Removed the redundant 'EventTicketing.Models' and 'EventTicketing' usings

namespace StarEvents_webapp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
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
        // GET: Admin/Dashboard/Index  <-- This is now the main dashboard page
        // The routing (Program.cs) and the view file (Index.cshtml) must match this action name.
        // =======================================================
        public async Task<IActionResult> Index()
        {
            try
            {
                // --- 1. Fetch Popular Events ---
                var popularEventsData = await _context.Bookings
                    .Include(b => b.Event)
                    // FIX: Changed the filter to include Paid OR Pending bookings
                    .Where(b => (b.Status == BookingStatus.Paid || b.Status == BookingStatus.Pending) && b.Event != null)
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

                // --- 2. Fetch Recent Orders ---
                var recentOrdersData = await _context.Payments
                    .Include(p => p.Booking)
                        .ThenInclude(b => b.Event)
                    .Include(p => p.Booking.User)
                    .Where(p => p.Booking != null && p.Booking.Event != null && p.Booking.User != null)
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

                // --- 3. Calculate Key Statistics ---
                decimal totalSales = await _context.Payments
                    .Where(p => p.Status == PaymentStatus.Completed)
                    .SumAsync(p => (decimal?)p.Amount) ?? 0;

                int totalEvents = await _context.Events.CountAsync();

                int totalCustomers = 0;
                try
                {
                    var allUsersInCustomerRole = await _userManager.GetUsersInRoleAsync("Customer");
                    totalCustomers = allUsersInCustomerRole.Count;
                }
                catch (Exception)
                {
                    totalCustomers = 0;
                }

                // --- 4. Create ViewModel ---
                var viewModel = new DashboardViewModel
                {
                    TotalSales = totalSales,
                    TotalEvents = totalEvents,
                    TotalCustomers = totalCustomers,
                    PopularEvents = popularEventsData,
                    RecentOrders = recentOrdersData
                };

                return View(viewModel); // Finds Index.cshtml
            }
            catch (Exception ex)
            {
                // Handle error gracefully
                var emptyViewModel = new DashboardViewModel
                {
                    TotalSales = 0,
                    TotalEvents = 0,
                    TotalCustomers = 0,
                    PopularEvents = new List<PopularEventViewModel>(),
                    RecentOrders = new List<RecentOrderViewModel>()
                };

                TempData["Error"] = "Error loading dashboard data: " + ex.Message;
                return View(emptyViewModel);
            }
        }

        // GET: /Admin/Dashboard/AllUsersList
        // The previous AnalyticsDashboard action is now used for AllUsersList
        public IActionResult AllUsersList()
        {
            var users = _userManager.Users.ToList();
            return View(users);
        }

        // =======================================================
        // NEW FEATURE: GET: /Admin/Dashboard/Payment
        // Fetches ALL orders to display on a separate full-page view.
        // =======================================================
        public async Task<IActionResult> Payment()
        {
            // 1. Fetch ALL orders with required includes
            var allOrdersData = await _context.Payments
                .Include(p => p.Booking)
                    .ThenInclude(b => b.Event)
                .Include(p => p.Booking.User)
                .Where(p => p.Booking != null && p.Booking.Event != null && p.Booking.User != null)
                .OrderByDescending(p => p.PaymentDate) // Keep orders sorted by date
                .Select(p => new RecentOrderViewModel // Map to the same ViewModel structure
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

            // 2. Populate the DashboardViewModel with the full list of orders
            // Other properties can be left at their default values (0 or null) as they aren't used on this specific page.
            var viewModel = new DashboardViewModel
            {
                RecentOrders = allOrdersData
            };

            // ViewBag.Title for the new page
            ViewBag.Title = "All Customer Orders";

            return View(viewModel); // Finds Payment.cshtml
        }
    }
}