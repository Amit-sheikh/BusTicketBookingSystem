using BusTicketBookingSystem.Models;
using BusTicketBookingSystem.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BusTicketBookingSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }


        // =====================================================
        // REGISTER
        // =====================================================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }


            // -------------------------------------------------
            // CHECK EXISTING EMAIL
            // -------------------------------------------------

            var existingUser =
                await _userManager.FindByEmailAsync(
                    model.Email
                );

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    "",
                    "An account with this email already exists."
                );

                return View(model);
            }


            // -------------------------------------------------
            // CREATE CUSTOMER ACCOUNT
            // -------------------------------------------------

            var user = new ApplicationUser
            {
                FullName = model.FullName,
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true
            };


            var result =
                await _userManager.CreateAsync(
                    user,
                    model.Password
                );


            if (result.Succeeded)
            {
                // ---------------------------------------------
                // EVERY NORMAL REGISTRATION = CUSTOMER
                // ---------------------------------------------

                await _userManager.AddToRoleAsync(
                    user,
                    "Customer"
                );


                // ---------------------------------------------
                // AUTO LOGIN
                // ---------------------------------------------

                await _signInManager.SignInAsync(
                    user,
                    isPersistent: false
                );


                TempData["SuccessMessage"] =
                    "Registration successful! Welcome to BusGo.";


                return RedirectToAction(
                    "Index",
                    "Home"
                );
            }


            // -------------------------------------------------
            // SHOW IDENTITY ERRORS
            // -------------------------------------------------

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    "",
                    error.Description
                );
            }

            return View(model);
        }


        // =====================================================
        // LOGIN
        // =====================================================

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }


            // -------------------------------------------------
            // FIND USER
            // -------------------------------------------------

            var user =
                await _userManager.FindByEmailAsync(
                    model.Email
                );


            if (user == null)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid email or password."
                );

                return View(model);
            }


            // -------------------------------------------------
            // PASSWORD LOGIN
            // -------------------------------------------------

            var result =
                await _signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: false
                );


            if (!result.Succeeded)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid email or password."
                );

                return View(model);
            }


            // =================================================
            // ROLE-BASED REDIRECT
            // =================================================


            // -------------------------------------------------
            // ADMIN
            // -------------------------------------------------

            if (await _userManager.IsInRoleAsync(
                user,
                "Admin"))
            {
                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new
                    {
                        area = "Admin"
                    }
                );
            }


            // -------------------------------------------------
            // OPERATOR
            // -------------------------------------------------

            if (await _userManager.IsInRoleAsync(
                user,
                "Operator"))
            {
                return RedirectToAction(
                    "Index",
                    "Home",
                    new
                    {
                        area = "Operator"
                    }
                );
            }


            // -------------------------------------------------
            // CUSTOMER
            // -------------------------------------------------

            if (await _userManager.IsInRoleAsync(
                user,
                "Customer"))
            {
                return RedirectToAction(
                    "Index",
                    "Home"
                );
            }


            // -------------------------------------------------
            // FALLBACK
            // -------------------------------------------------

            return RedirectToAction(
                "Index",
                "Home"
            );
        }


        // =====================================================
        // LOGOUT
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            TempData["SuccessMessage"] =
                "You have been logged out successfully.";

            return RedirectToAction(
                "Index",
                "Home"
            );
        }


        // =====================================================
        // ACCESS DENIED
        // =====================================================

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
