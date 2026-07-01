using EventTicketing.Data;
using EventTicketing.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;

namespace EventTicketing.Controllers
{
    [Authorize]
    public class TicketController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public TicketController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Ticket/Ticket/{id}
        public async Task<IActionResult> Ticket(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Unauthorized();

            var booking = await _context.Bookings
                .Include(b => b.Event)
                    .ThenInclude(e => e.Venue)
                .Include(b => b.Event.Organizer)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.UserId == user.Id);

            if (booking == null)
                return NotFound("Ticket not found or you do not have permission to view it.");

            // Generate QR Code data
            string paymentStatus = booking.Payment != null ? booking.Payment.Status.ToString() : "Pending";

            string qrData = $"Booking Ref: {booking.BookingReference}\n" +
                            $"Event: {booking.Event.Title}\n" +
                            $"Name: {booking.User.FullName}\n" +
                            $"Email: {booking.User.Email}\n" +
                            $"Quantity: {booking.Quantity}\n" +
                            $"Total: {booking.TotalAmount:C}\n" +
                            $"Date: {booking.Event.StartDate:MMM dd, yyyy}\n" +
                            $"Payment Status: {paymentStatus}";

            // Generate QR code image
            using (var qrGenerator = new QRCodeGenerator())
            using (var qrCodeData = qrGenerator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new QRCode(qrCodeData))
            using (var qrBitmap = qrCode.GetGraphic(20))
            using (var stream = new MemoryStream())
            {
                qrBitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                ViewBag.QRCodeImage = "data:image/png;base64," + Convert.ToBase64String(stream.ToArray());
            }


            return View(booking);
        }
    }
}
