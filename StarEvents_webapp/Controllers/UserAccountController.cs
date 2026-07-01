using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization; // Required for [Authorize]
using Microsoft.EntityFrameworkCore; // Required for Include() and ToListAsync()
using EventTicketing.Models;
using EventTicketing.Data; // Required for ApplicationDbContext
using System.Threading.Tasks;
using System.Linq;
using System; // Required for Enum.Parse in CancelBooking

namespace EventTicketing.Controllers
{
    [Authorize] // Apply authorization globally unless specified otherwise
    public class UserAccountController : Controller
    {
        private readonly ApplicationDbContext _context; // NEW: For database access
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;

        public UserAccountController(
            ApplicationDbContext context, // NEW: Inject DbContext
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            RoleManager<IdentityRole<int>> roleManager)
        {
            _context = context; // Initialize DbContext
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        // ----------------------------------------------------
        // --- Authentication Actions (Retaining your style) ---
        // ----------------------------------------------------

        [AllowAnonymous] // Allow unauthenticated access
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string firstName,
            string lastName,
            string email,
            string phoneNumber,
            string password,
            string confirmPassword,
            string role)
        {
            // ... (Your existing Register validation logic) ...
            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "All fields are required.";
                return RedirectToAction("Index", "Home");
            }
            if (password != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match.";
                return RedirectToAction("Index", "Home");
            }
            if (role == "Admin")
            {
                TempData["Error"] = "Cannot register as Admin.";
                return RedirectToAction("Index", "Home");
            }

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                TempData["Error"] = "Email is already registered.";
                return RedirectToAction("Index", "Home");
            }

            var user = new User
            {
                UserName = email,
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = phoneNumber,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                    await _roleManager.CreateAsync(new IdentityRole<int>(role));

                await _userManager.AddToRoleAsync(user, role);
                await _signInManager.SignInAsync(user, isPersistent: false);
                TempData["Message"] = "Registration successful!";
            }
            else
            {
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous] // Allow unauthenticated access
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, string role, bool rememberMe = false)
        {
            // ... (Your existing Login validation and logic) ...
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Email and password are required.";
                return RedirectToAction("Index", "Home");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                TempData["Error"] = "Invalid login attempt.";
                return RedirectToAction("Index", "Home");
            }

            var roles = await _userManager.GetRolesAsync(user);
            if (!roles.Contains(role))
            {
                TempData["Error"] = $"The user is not in the {role} role.";
                return RedirectToAction("Index", "Home");
            }

            var result = await _signInManager.PasswordSignInAsync(email, password, rememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                TempData["Message"] = "Login successful!";
                return RedirectToAction("Index", "Home");
            }

            TempData["Error"] = "Invalid login attempt.";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData["Message"] = "You have been logged out.";
            return RedirectToAction("Index", "Home");
        }

        // ----------------------------------------------------
        // --- Profile Actions --------------------------------
        // ----------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Index", "Home");

            // Using your explicit view path convention
            return View("~/Views/Profile/Profile.cshtml", user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile([Bind("Id, FirstName, LastName, PhoneNumber")] User model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");

            // NOTE: Retaining your complex Model state cleanup is generally discouraged, 
            // but kept here to avoid breaking your existing profile view logic.
            foreach (var key in ModelState.Keys.ToList())
            {
                // Remove validation errors for navigation properties not submitted by the form
                if (key.Contains("Bookings") || key.Contains("OrganizedEvents"))
                {
                    ModelState.Remove(key);
                }
            }

            if (!ModelState.IsValid)
            {
                // Re-bind partial data and return the view with errors
                user.FirstName = model.FirstName;
                user.LastName = model.LastName;
                user.PhoneNumber = model.PhoneNumber;
                ViewBag.Message = null;
                return View("~/Views/Profile/Profile.cshtml", user);
            }

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.PhoneNumber = model.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                ViewBag.Message = "Your profile has been successfully updated!";
            }
            else
            {
                foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            }

            return View("~/Views/Profile/Profile.cshtml", user);
        }


        // ----------------------------------------------------
        // --- Booking Actions (The fix) ----------------------
        // ----------------------------------------------------

        // GET: /UserAccount/MyBooking
        [HttpGet]
        public async Task<IActionResult> MyBooking()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Index", "Home");

            // Use explicit eager loading to fetch necessary data (Booking -> Event -> Venue)
            var bookings = await _context.Bookings
                .Where(b => b.UserId == user.Id)
                .Include(b => b.Event)
                    .ThenInclude(e => e.Venue)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            // Using your explicit view path convention:
            return View("~/Views/Profile/myBook.cshtml", bookings);
        }

        // POST: /UserAccount/CancelBooking
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["Error"] = "User session expired. Please log in again.";
                return RedirectToAction("Index", "Home");
            }

            var booking = await _context.Bookings.FindAsync(bookingId);

            // Crucial Security and Business Logic Check:
            if (booking != null &&
                booking.UserId == user.Id &&
                booking.Status.ToString() == "Pending") // Only Pending bookings can be cancelled
            {
                // Assuming BookingStatus is an Enum in EventTicketing.Models
                booking.Status = (BookingStatus)Enum.Parse(typeof(BookingStatus), "Cancelled");
                await _context.SaveChangesAsync();
                TempData["Message"] = "Booking successfully cancelled.";
            }
            else
            {
                TempData["Error"] = "Cancellation failed. Booking not found, does not belong to you, or is already confirmed/cancelled.";
            }

            // Redirect back to the booking list
            return RedirectToAction(nameof(MyBooking));
        }
    }
}