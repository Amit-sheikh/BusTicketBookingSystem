using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models;
using BusTicketBookingSystem.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var customers = await _userManager.GetUsersInRoleAsync("Customer");

            var totalRevenue = await _context.Payments
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            var model = new AdminDashboardViewModel
            {
                TotalVehicles = await _context.Vehicles.CountAsync(),
                TotalRoutes = await _context.Routes.CountAsync(),
                TotalSchedules = await _context.Schedules.CountAsync(),
                TotalBookings = await _context.Bookings.CountAsync(),
                TotalCustomers = customers.Count,
                TotalRevenue = totalRevenue
            };

            return View(model);
        }
    }
}
