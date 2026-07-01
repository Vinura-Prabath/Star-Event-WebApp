using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using EventTicketing.Models;
using System.Linq;
using System.Threading.Tasks;

namespace EventTicketing.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminAccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;

        public AdminAccountController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            RoleManager<IdentityRole<int>> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        // GET: Admin/AdminAccount/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: Admin/AdminAccount/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe = false)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Email and Password are required.";
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user != null)
            {
                var result = await _signInManager.PasswordSignInAsync(user, password, rememberMe, false);
                if (result.Succeeded)
                {
                    // Ensure the user has Admin role
                    var roles = await _userManager.GetRolesAsync(user);
                    if (roles.Contains("Admin"))
                    {
                        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                    }
                    else
                    {
                        await _signInManager.SignOutAsync();
                        ViewBag.Error = "You are not authorized to access the admin dashboard.";
                        return View();
                    }
                }
            }

            ViewBag.Error = "Invalid login attempt.";
            return View();
        }

        // GET: Admin/AdminAccount/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Admin/AdminAccount/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string fullName, string email, string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                password != confirmPassword)
            {
                ViewBag.Error = "All fields are required and passwords must match.";
                return View();
            }

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ViewBag.Error = "Email is already registered.";
                return View();
            }

            var names = fullName.Trim().Split(' ', 2);
            var user = new User
            {
                FirstName = names[0],
                LastName = names.Length > 1 ? names[1] : "",
                Email = email,
                UserName = email,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                // Ensure Admin role exists
                if (!await _roleManager.RoleExistsAsync("Admin"))
                {
                    await _roleManager.CreateAsync(new IdentityRole<int>("Admin"));
                }

                await _userManager.AddToRoleAsync(user, "Admin");

                await _signInManager.SignInAsync(user, isPersistent: false);

                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }

            ViewBag.Error = string.Join("<br>", result.Errors.Select(e => e.Description));
            return View();
        }

        // POST: Admin/AdminAccount/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }
    }
}
