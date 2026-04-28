using Insurence.Helper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Insurence.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly EmailService _emailService;

        public AccountController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            EmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
        }

        // =========================
        // REGISTER
        // =========================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(
        string firstName,
        string lastName,
        string email,
        string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Email and Password are required.";
                return View();
            }

            var userExists = await _userManager.FindByEmailAsync(email);
            if (userExists != null)
            {
                TempData["Error"] = "This email is already registered.";
                return View();
            }

            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true // IMPORTANT (skip confirmation for now)
            };

            var result = await _userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View();
            }

            // ✅ Assign role
            await _userManager.AddToRoleAsync(user, "User");

            // ✅ TRY to send email (DO NOT BLOCK REDIRECT)
            try
            {
                await _emailService.SendEmailAsync(
                    email,
                    "Welcome to Insurence Portal",
                    $@"
            <h3>Hello {firstName} {lastName},</h3>
            <p>Your account has been created successfully.</p>
            <p>You can now log in.</p>
            <br/>
            <p>Regards,<br/>Insurence Portal Team</p>"
                );
            }
            catch (Exception ex)
            {
                // Log error but DO NOT stop execution
                Console.WriteLine(ex.Message);
            }

            TempData["Success"] = "Registration successful. Please log in.";
            return RedirectToAction("Login", "Account");
        }

        // =========================
        // LOGIN
        // =========================

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Email and Password are required.";
                return View("Login");
            }

            var result = await _signInManager.PasswordSignInAsync(
                email,
                password,
                isPersistent: false,
                lockoutOnFailure: false
            );

            if (result.Succeeded)
            {
                // OPTIONAL: send login alert email
                // await _emailService.SendEmailAsync(
                //     email,
                //     "Login Alert",
                //     "<p>You have successfully logged in.</p>"
                // );

                return RedirectToAction("Index", "Home");
            }

            TempData["Error"] = "Invalid email or password.";
            return View("Login");
        }

        // =========================
        // LOGOUT
        // =========================

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }
    }
}
