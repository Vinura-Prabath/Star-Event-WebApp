using EventTicketing.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace EventTicketing.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public PaymentController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ===================== GET: /Payment/Payment =====================
        [HttpGet]
        public async Task<IActionResult> Payment(int? eventId, int quantity = 1, decimal? totalAmount = null)
        {
            if (eventId == null)
                return RedirectToAction("Index", "Home");

            var eventDetails = await _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventDetails == null)
                return NotFound("Event not found.");

            if (quantity < 1) quantity = 1;
            if (quantity > eventDetails.AvailableTickets)
                quantity = eventDetails.AvailableTickets;

            decimal total = totalAmount ?? eventDetails.TicketPrice * quantity;

            var paymentViewModel = new PaymentViewModel
            {
                EventId = eventDetails.EventId,
                EventName = eventDetails.Title,
                Quantity = quantity,
                TotalAmount = total,
                PaymentMethod = "CreditCard"
            };

            return View(paymentViewModel);
        }

        // ===================== POST: Pay Now =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PaymentConfirmed(PaymentViewModel model)
        {
            if (!ModelState.IsValid || string.IsNullOrEmpty(model.PaymentMethod))
                ModelState.Clear();

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var eventEntity = await _context.Events.FirstOrDefaultAsync(e => e.EventId == model.EventId);
            if (eventEntity == null)
                return View("Payment", model);

            if (model.Quantity > eventEntity.AvailableTickets)
            {
                ViewBag.ErrorMessage = "Not enough tickets available.";
                return View("Payment", model);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Booking
                var booking = new Booking
                {
                    EventId = model.EventId,
                    UserId = user.Id,
                    Quantity = model.Quantity,
                    TotalAmount = model.TotalAmount,
                    Status = BookingStatus.Paid,
                    BookingDate = DateTime.Now,
                    BookingReference = $"TKT-{DateTime.Now:yyyyMMddHHmmssfff}"
                };
                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync(); // BookingId is generated here

                // Payment
                Enum.TryParse(model.PaymentMethod, true, out PaymentMethod parsedMethod);
                var payment = new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = model.TotalAmount,
                    Method = parsedMethod,
                    Status = PaymentStatus.Completed,
                    PaymentDate = DateTime.Now,
                    TransactionId = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper(),
                    PaymentReference = $"PAY-{DateTime.Now:yyyyMMddHHmmss}"
                };
                _context.Payments.Add(payment);

                eventEntity.AvailableTickets -= model.Quantity;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                ViewBag.SuccessMessage = "✅ Your payment was successful! Booking confirmed.";
                return View("Payment", model);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"[ERROR] {ex.Message}");
                if (ex.InnerException != null) Console.WriteLine($"[INNER] {ex.InnerException.Message}");
                ViewBag.ErrorMessage = "An error occurred while processing payment.";
                return View("Payment", model);
            }
        }


        // ===================== POST: Pay Later =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayLater(PaymentViewModel model)
        {
            if (!ModelState.IsValid || string.IsNullOrEmpty(model.PaymentMethod))
                ModelState.Clear();

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var eventEntity = await _context.Events.FirstOrDefaultAsync(e => e.EventId == model.EventId);
            if (eventEntity == null)
                return View("Payment", model);

            if (model.Quantity > eventEntity.AvailableTickets)
            {
                ViewBag.ErrorMessage = "Not enough tickets available.";
                return View("Payment", model);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Booking
                var booking = new Booking
                {
                    EventId = model.EventId,
                    UserId = user.Id,
                    Quantity = model.Quantity,
                    TotalAmount = model.TotalAmount,
                    Status = BookingStatus.PayLater,
                    BookingDate = DateTime.Now,
                    BookingReference = $"TKT-{DateTime.Now:yyyyMMddHHmmssfff}"
                };
                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync(); // BookingId is generated here

                // Payment
                Enum.TryParse(model.PaymentMethod, true, out PaymentMethod parsedMethod);
                var payment = new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = model.TotalAmount,
                    Method = parsedMethod,
                    Status = PaymentStatus.Pending,
                    PaymentDate = DateTime.Now,
                    TransactionId = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper(),
                    PaymentReference = $"PAY-{DateTime.Now:yyyyMMddHHmmss}"
                };
                _context.Payments.Add(payment);

                eventEntity.AvailableTickets -= model.Quantity;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                ViewBag.SuccessMessage = "✅ Your payment was successful! Booking confirmed.";
                return View("Payment", model);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"[ERROR] {ex.Message}");
                if (ex.InnerException != null) Console.WriteLine($"[INNER] {ex.InnerException.Message}");
                ViewBag.ErrorMessage = "An error occurred while processing payment.";
                return View("Payment", model);
            }
        }
    }

        // ===================== ViewModel =====================
        public class PaymentViewModel
        {
            public int EventId { get; set; }
            public string EventName { get; set; }
            public int Quantity { get; set; }
            public decimal TotalAmount { get; set; }

            [Required(ErrorMessage = "Please select a payment method.")]
            public string PaymentMethod { get; set; } = "CreditCard";
        }
}
