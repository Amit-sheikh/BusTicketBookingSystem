using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models.NewFolder;
using BusTicketBookingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SchedulesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SchedulesController(ApplicationDbContext context)
        {
            _context = context;
        }


        // =====================================
        // GET: /Admin/Schedules
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var schedules = await _context.Schedules
                .Include(s => s.Vehicle)
                .Include(s => s.Route)
                .OrderByDescending(s => s.DepartureTime)
                .ToListAsync();

            return View(schedules);
        }


        // =====================================
        // GET: /Admin/Schedules/Create
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new ScheduleCreateViewModel
            {
                DepartureTime = DateTime.Now.AddHours(1),
                ArrivalTime = DateTime.Now.AddHours(5)
            };

            await LoadDropdowns(model);

            return View(model);
        }


        // =====================================
        // POST: /Admin/Schedules/Create
        // =====================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ScheduleCreateViewModel model)
        {
            // Validate schedule
            await ValidateSchedule(model);

            // If validation fails
            if (!ModelState.IsValid)
            {
                await LoadDropdowns(model);
                return View(model);
            }

            try
            {
                var schedule = new Schedule
                {
                    VehicleId = model.VehicleId,
                    RouteId = model.RouteId,
                    DepartureTime = model.DepartureTime,
                    ArrivalTime = model.ArrivalTime
                };

                _context.Schedules.Add(schedule);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Schedule added successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Database Error: " +
                    (ex.InnerException?.Message ?? ex.Message));

                await LoadDropdowns(model);

                return View(model);
            }
        }


        // =====================================
        // GET: /Admin/Schedules/Edit/5
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var schedule = await _context.Schedules
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == id);

            if (schedule == null)
            {
                return NotFound();
            }

            var model = new ScheduleCreateViewModel
            {
                VehicleId = schedule.VehicleId,
                RouteId = schedule.RouteId,
                DepartureTime = schedule.DepartureTime,
                ArrivalTime = schedule.ArrivalTime
            };

            await LoadDropdowns(model);

            return View(model);
        }


        // =====================================
        // POST: /Admin/Schedules/Edit/5
        // =====================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ScheduleCreateViewModel model)
        {
            var schedule = await _context.Schedules
                .FindAsync(id);

            if (schedule == null)
            {
                return NotFound();
            }


            // IMPORTANT:
            // Pass current schedule ID so that
            // the schedule does not conflict with itself.
            await ValidateSchedule(model, id);


            // If validation fails
            if (!ModelState.IsValid)
            {
                await LoadDropdowns(model);
                return View(model);
            }


            try
            {
                schedule.VehicleId =
                    model.VehicleId;

                schedule.RouteId =
                    model.RouteId;

                schedule.DepartureTime =
                    model.DepartureTime;

                schedule.ArrivalTime =
                    model.ArrivalTime;


                await _context.SaveChangesAsync();


                TempData["Success"] =
                    "Schedule updated successfully!";


                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Database Error: " +
                    (ex.InnerException?.Message ?? ex.Message));

                await LoadDropdowns(model);

                return View(model);
            }
        }


        // =====================================
        // GET: /Admin/Schedules/Delete/5
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var schedule = await _context.Schedules
                .Include(s => s.Vehicle)
                .Include(s => s.Route)
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == id);

            if (schedule == null)
            {
                return NotFound();
            }

            return View(schedule);
        }


        // =====================================
        // POST: /Admin/Schedules/Delete/5
        // =====================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            try
            {
                var schedule = await _context.Schedules
                    .Include(s => s.Bookings)
                    .FirstOrDefaultAsync(
                        s => s.ScheduleId == id);

                if (schedule == null)
                {
                    TempData["Error"] =
                        "Schedule not found.";

                    return RedirectToAction(nameof(Index));
                }


                // Booking থাকলে Schedule delete করা যাবে না
                if (schedule.Bookings != null &&
                    schedule.Bookings.Any())
                {
                    TempData["Error"] =
                        "This schedule cannot be deleted because it has existing bookings.";

                    return RedirectToAction(nameof(Index));
                }


                _context.Schedules.Remove(schedule);

                await _context.SaveChangesAsync();


                TempData["Success"] =
                    "Schedule deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Database Error: " +
                    (ex.InnerException?.Message ?? ex.Message);
            }


            return RedirectToAction(nameof(Index));
        }


        // =====================================
        // VALIDATE SCHEDULE
        // =====================================
        private async Task ValidateSchedule(
            ScheduleCreateViewModel model,
            int? currentScheduleId = null)
        {
            // =====================================
            // 1. Vehicle validation
            // =====================================

            bool vehicleExists =
                await _context.Vehicles
                    .AnyAsync(
                        v => v.VehicleId == model.VehicleId);


            if (!vehicleExists)
            {
                ModelState.AddModelError(
                    "VehicleId",
                    "Please select a valid vehicle.");
            }


            // =====================================
            // 2. Route validation
            // =====================================

            bool routeExists =
                await _context.Routes
                    .AnyAsync(
                        r => r.RouteId == model.RouteId);


            if (!routeExists)
            {
                ModelState.AddModelError(
                    "RouteId",
                    "Please select a valid route.");
            }


            // =====================================
            // 3. Time validation
            // =====================================

            if (model.ArrivalTime <=
                model.DepartureTime)
            {
                ModelState.AddModelError(
                    "ArrivalTime",
                    "Arrival time must be later than departure time.");
            }


            // =====================================
            // 4. VEHICLE TIME CONFLICT
            // =====================================
            //
            // Same vehicle cannot operate
            // on two routes at overlapping times.
            //
            // Example:
            //
            // Vehicle 20
            // 12:00 AM → 04:00 AM
            //
            // Vehicle 20
            // 02:00 AM → 06:00 AM
            //
            // NOT ALLOWED
            //
            // =====================================

            if (vehicleExists &&
                model.ArrivalTime >
                model.DepartureTime)
            {
                bool vehicleConflict =
                    await _context.Schedules
                        .AnyAsync(s =>

                            // Same vehicle
                            s.VehicleId ==
                            model.VehicleId

                            &&

                            // During Edit:
                            // Don't compare with itself
                            (
                                !currentScheduleId.HasValue
                                ||
                                s.ScheduleId !=
                                currentScheduleId.Value
                            )

                            &&

                            // Time overlap condition
                            model.DepartureTime <
                            s.ArrivalTime

                            &&

                            model.ArrivalTime >
                            s.DepartureTime
                        );


                if (vehicleConflict)
                {
                    ModelState.AddModelError(
                        "VehicleId",
                        "This vehicle is already assigned to another route during this time.");
                }
            }
        }


        // =====================================
        // LOAD VEHICLE + ROUTE DROPDOWNS
        // =====================================
        private async Task LoadDropdowns(
            ScheduleCreateViewModel model)
        {
            // =====================================
            // Load Vehicles
            // =====================================

            var vehicles = await _context.Vehicles
                .OrderBy(v => v.CompanyName)
                .ThenBy(v => v.RegNumber)
                .ToListAsync();


            model.Vehicles = vehicles
                .Select(v => new SelectListItem
                {
                    Value =
                        v.VehicleId.ToString(),

                    Text =
                        $"{v.CompanyName} - " +
                        $"{v.RegNumber} " +
                        $"({v.TotalSeats} Seats)",

                    Selected =
                        v.VehicleId ==
                        model.VehicleId
                })
                .ToList();


            // =====================================
            // Load Routes
            // =====================================

            var routes = await _context.Routes
                .OrderBy(r => r.OriginDistrict)
                .ThenBy(r => r.DestinationDistrict)
                .ToListAsync();


            model.Routes = routes
                .Select(r => new SelectListItem
                {
                    Value =
                        r.RouteId.ToString(),

                    Text =
                        $"{r.OriginLocation}, " +
                        $"{r.OriginDistrict} → " +
                        $"{r.DestinationLocation}, " +
                        $"{r.DestinationDistrict}",

                    Selected =
                        r.RouteId ==
                        model.RouteId
                })
                .ToList();
        }
    }
}