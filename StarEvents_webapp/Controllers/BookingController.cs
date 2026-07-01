using EventTicketing.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace EventTicketing.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public BookingController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Booking/Book?eventId=3
        [HttpGet]
        public async Task<IActionResult> Book(int eventId)
        {
            var eventDetails = await _context.Events
                .Include(e => e.Venue)
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventDetails == null)
                return NotFound("Event not found.");

            var model = new BookingViewModel
            {
                EventId = eventDetails.EventId,
                Event = eventDetails,
                Quantity = 1
            };

            return View(model);
        }

        // POST: Booking/ProceedToPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ProceedToPayment(BookingViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Book", model);
            }

            // Pass Quantity and TotalAmount to Payment page
            return RedirectToAction("Payment", "Payment", new
            {
                eventId = model.EventId,
                quantity = model.Quantity,
                totalAmount = model.TotalAmount
            });
        }



    }

    public class BookingViewModel
    {
        public int EventId { get; set; }
        public Event Event { get; set; }

        [Required]
        [Range(1, 10)]
        public int Quantity { get; set; }
        public decimal TotalAmount => Event?.TicketPrice * Quantity ?? 0;
    }
}
