using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models;
using BusTicketBookingSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BusTicketBookingSystem.Services;
using System.Diagnostics;

namespace BusTicketBookingSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;
        private readonly AiBusRecommendationService _aiRecommendationService;

        public HomeController(
            ApplicationDbContext context,
            ILogger<HomeController> logger,
            AiBusRecommendationService aiRecommendationService)
        {
            _context = context;
            _logger = logger;
            _aiRecommendationService = aiRecommendationService;
        }


        // =====================================
        // GET: /
        // LOAD BUS SEARCH PAGE
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new BusSearchViewModel
            {
                JourneyDate = DateTime.Today
            };

            await LoadSearchData(model);

            return View(model);
        }


        // =====================================
        // POST: /Home/Search
        // SEARCH AVAILABLE BUSES
        // =====================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Search(BusSearchViewModel model)
        {
            // Validate same origin and destination
            if (!string.IsNullOrWhiteSpace(model.OriginDistrict) &&
                !string.IsNullOrWhiteSpace(model.DestinationDistrict) &&
                model.OriginDistrict == model.DestinationDistrict)
            {
                ModelState.AddModelError(
                    "",
                    "Origin and destination cannot be the same.");
            }


            // Validate past date
            if (model.JourneyDate.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    "JourneyDate",
                    "Journey date cannot be in the past.");
            }


            // If validation fails
            if (!ModelState.IsValid)
            {
                await LoadSearchData(model);

                return View("Index", model);
            }


            // Search available schedules
            model.Schedules = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .Where(s =>
                    s.Route != null &&
                    s.Route.OriginDistrict == model.OriginDistrict &&
                    s.Route.DestinationDistrict == model.DestinationDistrict &&
                    s.DepartureTime.Date == model.JourneyDate.Date)
                .OrderBy(s => s.DepartureTime)
                .ToListAsync();


            // Give the customer one intelligent suggestion while keeping
            // every matching bus in the result list.
            model.RecommendedScheduleId =
                await _aiRecommendationService.GetRecommendedScheduleIdAsync(
                    model.Schedules,
                    model.JourneyDate);

            await LoadSearchData(model);

            return View("Index", model);
        }


        // =====================================
        // GET: /Home/SelectBus?scheduleId=5
        // SELECT BUS AND GO TO SEAT SELECTION
        // =====================================
        [HttpGet]
        public async Task<IActionResult> SelectBus(int scheduleId)
        {
            // Check whether selected schedule exists
            var schedule = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == scheduleId);


            if (schedule == null)
            {
                TempData["Error"] =
                    "Selected bus was not found.";

                return RedirectToAction(nameof(Index));
            }


            // Redirect to Seat Selection page
            return RedirectToAction(
                "Create",
                "Bookings",
                new
                {
                    scheduleId = scheduleId
                });
        }


        // =====================================
        // LOAD ORIGIN + DESTINATION DROPDOWNS
        // =====================================
        private async Task LoadSearchData(
            BusSearchViewModel model)
        {
            var routes = await _context.Routes
                .AsNoTracking()
                .ToListAsync();


            // Load unique origins
            model.Origins = routes
                .Select(r => r.OriginDistrict)
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .OrderBy(x => x)
                .ToList();


            // Load unique destinations
            model.Destinations = routes
                .Select(r => r.DestinationDistrict)
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .OrderBy(x => x)
                .ToList();
        }


        // =====================================
        // ERROR PAGE
        // =====================================
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId =
                    Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
