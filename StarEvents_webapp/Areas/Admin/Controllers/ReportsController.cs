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

namespace StarEvents_webapp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public ReportsController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Admin/Reports/Index
        public async Task<IActionResult> Index()
        {
            // Get all events for dropdown
            var events = await _context.Events
                .OrderBy(e => e.Title)
                .Select(e => new { e.EventId, e.Title })
                .ToListAsync();

            ViewBag.Events = events;

            return View();
        }

        // API: Get Sales Report Data
        [HttpGet]
        public async Task<IActionResult> GetSalesReport(int? eventId, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                var query = _context.Payments
                    .Include(p => p.Booking)
                        .ThenInclude(b => b.Event)
                    .Include(p => p.Booking.User)
                    .Where(p => p.Status == PaymentStatus.Completed);

                // Apply filters
                if (eventId.HasValue && eventId.Value > 0)
                {
                    query = query.Where(p => p.Booking.EventId == eventId.Value);
                }

                if (startDate.HasValue)
                {
                    query = query.Where(p => p.PaymentDate >= startDate.Value);
                }

                if (endDate.HasValue)
                {
                    query = query.Where(p => p.PaymentDate <= endDate.Value);
                }

                var payments = await query
                    .OrderByDescending(p => p.PaymentDate)
                    .ToListAsync();

                // Table Data
                var tableData = payments.Select(p => new
                {
                    paymentId = p.PaymentId.ToString(),
                    customerName = $"{p.Booking.User.FirstName} {p.Booking.User.LastName}",
                    eventTitle = p.Booking.Event.Title,
                    amount = p.Amount,
                    paymentDate = p.PaymentDate.ToString("yyyy-MM-dd"),
                    status = p.Status.ToString()
                }).ToList();

                // ✅ FIX: Chart data structure MUST match frontend expectations
                // Line Chart Data (Revenue by Date) - MUST have 'date' and 'revenue'
                var revenueByDate = payments
                    .GroupBy(p => p.PaymentDate.Date)
                    .Select(g => new
                    {
                        date = g.Key.ToString("yyyy-MM-dd"),
                        revenue = g.Sum(p => p.Amount)
                    })
                    .OrderBy(x => x.date)
                    .ToList();

                // Bar Chart Data (Revenue by Event) - MUST have 'eventTitle' and 'revenue'
                var revenueByEvent = payments
                    .GroupBy(p => p.Booking.Event.Title)
                    .Select(g => new
                    {
                        eventTitle = g.Key,
                        revenue = g.Sum(p => p.Amount)
                    })
                    .OrderByDescending(x => x.revenue)
                    .Take(10)
                    .ToList();

                return Json(new
                {
                    success = true,
                    tableData,
                    chartData = new
                    {
                        revenueByDate,
                        revenueByEvent
                    },
                    totalRevenue = payments.Sum(p => p.Amount),
                    totalOrders = payments.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Replace the entire GetUserReport method with this:

        [HttpGet]
        public async Task<IActionResult> GetUserReport(DateTime? startDate, DateTime? endDate)
        {
            try
            {
                var usersQuery = _userManager.Users.AsQueryable();

                if (startDate.HasValue)
                    usersQuery = usersQuery.Where(u => u.CreatedAt >= startDate.Value);

                if (endDate.HasValue)
                    usersQuery = usersQuery.Where(u => u.CreatedAt <= endDate.Value);

                var users = await usersQuery.OrderByDescending(u => u.CreatedAt).ToListAsync();

                // TABLE DATA
                var tableData = new List<dynamic>();
                var allUsersByRole = new Dictionary<string, List<User>>
        {
            { "Admin", new List<User>() },
            { "Organizer", new List<User>() },
            { "Customer", new List<User>() }
        };

                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    var role = roles.FirstOrDefault() ?? "Customer";

                    // Ensure role is one of the 3 we track
                    if (!allUsersByRole.ContainsKey(role))
                    {
                        role = "Customer";
                    }

                    tableData.Add(new
                    {
                        userId = user.Id,
                        userName = $"{user.FirstName} {user.LastName}",
                        email = user.Email,
                        phoneNumber = user.PhoneNumber ?? "N/A",
                        role = role,
                        createdAt = user.CreatedAt.ToString("yyyy-MM-dd")
                    });

                    allUsersByRole[role].Add(user);
                }

                // CHART DATA - registrationsByDate WITH ROLE
                var registrationsByDate = new List<dynamic>();

                // Get all dates in range
                var allDates = users.Select(u => u.CreatedAt.Date).Distinct().OrderBy(d => d).ToList();

                foreach (var role in new[] { "Admin", "Organizer", "Customer" })
                {
                    var roleUsers = allUsersByRole[role];

                    foreach (var date in allDates)
                    {
                        var count = roleUsers.Count(u => u.CreatedAt.Date == date);

                        registrationsByDate.Add(new
                        {
                            date = date.ToString("yyyy-MM-dd"),
                            role = role,
                            count = count
                        });
                    }
                }

                return Json(new
                {
                    success = true,
                    tableData = tableData,
                    chartData = new
                    {
                        registrationsByDate = registrationsByDate
                    },
                    totalUsers = users.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // API: Get Event Report Data
        [HttpGet]
        public async Task<IActionResult> GetEventReport(DateTime? startDate, DateTime? endDate)
        {
            try
            {
                // Must EAGER LOAD the Venue object to access its properties (City, Capacity)
                var eventsQuery = _context.Events.Include(e => e.Venue).AsQueryable();

                // Apply date filters using the corrected 'StartDate' property
                if (startDate.HasValue)
                {
                    eventsQuery = eventsQuery.Where(e => e.StartDate >= startDate.Value);
                }

                if (endDate.HasValue)
                {
                    eventsQuery = eventsQuery.Where(e => e.StartDate <= endDate.Value);
                }

                var events = await eventsQuery
                    .OrderByDescending(e => e.StartDate)
                    .ToListAsync();

                // Get booking counts for each event
                var tableData = new List<object>();
                foreach (var evt in events)
                {
                    var bookingCount = await _context.Bookings
                        .Where(b => b.EventId == evt.EventId && b.Status == BookingStatus.Paid)
                        .SumAsync(b => b.Quantity);

                    var uniqueCustomers = await _context.Bookings
                        .Where(b => b.EventId == evt.EventId && b.Status == BookingStatus.Paid)
                        .Select(b => b.UserId)
                        .Distinct()
                        .CountAsync();

                    tableData.Add(new
                    {
                        eventId = evt.EventId,
                        title = evt.Title,
                        date = evt.StartDate.ToString("yyyy-MM-dd"),
                        location = evt.Venue?.City ?? "N/A",
                        ticketsSold = bookingCount,
                        customers = uniqueCustomers,
                        capacity = evt.Venue?.Capacity ?? 0
                    });
                }

                // ✅ FIX: Chart data structure MUST match frontend expectations
                // Line Chart Data (Events by Date) - MUST have 'date' and 'count'
                var eventsByDate = events
                    .GroupBy(e => e.StartDate.Date)
                    .Select(g => new
                    {
                        date = g.Key.ToString("yyyy-MM-dd"),
                        count = g.Count()
                    })
                    .OrderBy(x => x.date)
                    .ToList();

                // Bar Chart Data (Customers by Event) - MUST have 'eventTitle' and 'customers'
                var customersByEvent = new List<object>();
                foreach (var evt in events.Take(10))
                {
                    var customerCount = await _context.Bookings
                        .Where(b => b.EventId == evt.EventId && b.Status == BookingStatus.Paid)
                        .Select(b => b.UserId)
                        .Distinct()
                        .CountAsync();

                    customersByEvent.Add(new
                    {
                        eventTitle = evt.Title,
                        customers = customerCount
                    });
                }

                return Json(new
                {
                    success = true,
                    tableData,
                    chartData = new
                    {
                        eventsByDate,
                        customersByEvent
                    },
                    totalEvents = events.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}