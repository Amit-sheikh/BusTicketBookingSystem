using System.Security.Claims;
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
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }


        // =====================================================
        // GET: /Admin/Bookings
        // SHOW ALL BOOKINGS
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s.Route)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s.Vehicle)
                .Include(b => b.Seat)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(bookings);
        }


        // =====================================================
        // GET: /Admin/Bookings/Create?scheduleId=1
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Create(int? scheduleId)
        {
            if (!scheduleId.HasValue || scheduleId.Value <= 0)
            {
                TempData["Error"] =
                    "Please select a bus schedule first.";

                return RedirectToAction(
                    "Index",
                    "Schedules",
                    new { area = "Admin" });
            }


            // Selected schedule
            var schedule = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == scheduleId.Value);

            if (schedule == null)
            {
                TempData["Error"] =
                    "Selected bus schedule was not found.";

                return RedirectToAction(
                    "Index",
                    "Schedules",
                    new { area = "Admin" });
            }


            // Already booked seats
            var bookedSeatIds = await _context.Bookings
                .Where(b =>
                    b.ScheduleId == schedule.ScheduleId &&
                    b.Status != "Cancelled")
                .Select(b => b.SeatId)
                .ToListAsync();


            // Available seats
            var seats = await _context.Seats
                .Where(s =>
                    s.VehicleId == schedule.VehicleId &&
                    !bookedSeatIds.Contains(s.SeatId))
                .OrderBy(s => s.SeatNumber)
                .ToListAsync();


            ViewBag.Schedule = schedule;
            ViewBag.AvailableSeats = seats;

            return View();
        }


        // =====================================================
        // POST: /Admin/Bookings/Create
        // CREATE BOOKING
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int scheduleId,
            int seatId)
        {
            // Validate schedule
            var schedule = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == scheduleId);

            if (schedule == null)
            {
                TempData["Error"] =
                    "Bus schedule not found.";

                return RedirectToAction(
                    "Index",
                    "Schedules",
                    new { area = "Admin" });
            }


            // Validate seat
            var seat = await _context.Seats
                .FirstOrDefaultAsync(
                    s =>
                        s.SeatId == seatId &&
                        s.VehicleId == schedule.VehicleId);

            if (seat == null)
            {
                TempData["Error"] =
                    "Selected seat was not found.";

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }


            // Current logged-in user
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }


            // Double-check duplicate booking
            bool alreadyBooked =
                await _context.Bookings.AnyAsync(
                    b =>
                        b.ScheduleId == scheduleId &&
                        b.SeatId == seatId &&
                        b.Status != "Cancelled");

            if (alreadyBooked)
            {
                TempData["Error"] =
                    "This seat has already been booked.";

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }


            // Ticket amount
            decimal totalAmount =
                schedule.Route?.BaseFare ?? 0;


            // Create booking
            var booking = new Booking
            {
                UserId = userId,
                ScheduleId = scheduleId,
                SeatId = seatId,
                TotalAmount = totalAmount,
                Status = "Pending",
                BookingDate = DateTime.Now
            };


            try
            {
                _context.Bookings.Add(booking);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Booking created successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Booking failed: " +
                    (ex.InnerException?.Message ?? ex.Message);

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }
        }


        // =====================================================
        // GET: /Admin/Bookings/Edit/5
        // EDIT BOOKING
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            // Find booking
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s.Route)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s.Vehicle)
                .Include(b => b.Seat)
                .FirstOrDefaultAsync(
                    b => b.BookingId == id);


            if (booking == null)
            {
                TempData["Error"] =
                    "Booking not found.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // Create ViewModel
            // =================================================

            var model = new BookingEditViewModel
            {
                BookingId = booking.BookingId,

                ScheduleId = booking.ScheduleId,

                SeatId = booking.SeatId,

                Status = booking.Status,

                TotalAmount = booking.TotalAmount
            };


            // =================================================
            // Load all schedules
            // =================================================

            var schedules = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .OrderBy(s => s.DepartureTime)
                .ToListAsync();


            model.Schedules = schedules
                .Select(s => new SelectListItem
                {
                    Value = s.ScheduleId.ToString(),

                    Text =
                        $"{s.Route?.OriginDistrict} → " +
                        $"{s.Route?.DestinationDistrict} | " +
                        $"{s.Vehicle?.CompanyName} | " +
                        $"{s.DepartureTime:dd MMM yyyy hh:mm tt}",

                    Selected =
                        s.ScheduleId == booking.ScheduleId

                })
                .ToList();


            // =================================================
            // Load seats for current schedule
            // =================================================

            var bookedSeatIds = await _context.Bookings
                .Where(b =>
                    b.ScheduleId == booking.ScheduleId &&
                    b.BookingId != booking.BookingId &&
                    b.Status != "Cancelled")
                .Select(b => b.SeatId)
                .ToListAsync();


            var seats = await _context.Seats
                .Where(s =>
                    s.VehicleId == booking.Schedule!.VehicleId &&
                    !bookedSeatIds.Contains(s.SeatId))
                .OrderBy(s => s.SeatNumber)
                .ToListAsync();


            model.Seats = seats
                .Select(s => new SelectListItem
                {
                    Value = s.SeatId.ToString(),

                    Text =
                        $"{s.SeatNumber} ({s.SeatType})",

                    Selected =
                        s.SeatId == booking.SeatId

                })
                .ToList();


            return View(model);
        }


        // =====================================================
        // POST: /Admin/Bookings/Edit/5
        // UPDATE BOOKING
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            BookingEditViewModel model)
        {
            // Check ID
            if (id != model.BookingId)
            {
                TempData["Error"] =
                    "Invalid booking request.";

                return RedirectToAction(nameof(Index));
            }


            // Find existing booking
            var existingBooking =
                await _context.Bookings
                    .FirstOrDefaultAsync(
                        b => b.BookingId == id);


            if (existingBooking == null)
            {
                TempData["Error"] =
                    "Booking not found.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // Validate Schedule
            // =================================================

            var schedule = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == model.ScheduleId);


            if (schedule == null)
            {
                ModelState.AddModelError(
                    nameof(model.ScheduleId),
                    "Please select a valid schedule.");
            }


            // =================================================
            // Validate Seat
            // =================================================

            if (schedule != null)
            {
                var seat = await _context.Seats
                    .FirstOrDefaultAsync(
                        s =>
                            s.SeatId == model.SeatId &&
                            s.VehicleId == schedule.VehicleId);


                if (seat == null)
                {
                    ModelState.AddModelError(
                        nameof(model.SeatId),
                        "Please select a valid seat.");
                }
                else
                {
                    // Check duplicate booking
                    bool alreadyBooked =
                        await _context.Bookings.AnyAsync(
                            b =>
                                b.BookingId != id &&
                                b.ScheduleId == model.ScheduleId &&
                                b.SeatId == model.SeatId &&
                                b.Status != "Cancelled");


                    if (alreadyBooked)
                    {
                        ModelState.AddModelError(
                            nameof(model.SeatId),
                            "This seat is already booked for this schedule.");
                    }
                }
            }


            // =================================================
            // If validation failed
            // =================================================

            if (!ModelState.IsValid)
            {
                // Reload schedules
                var schedules =
                    await _context.Schedules
                        .Include(s => s.Route)
                        .Include(s => s.Vehicle)
                        .OrderBy(s => s.DepartureTime)
                        .ToListAsync();


                model.Schedules = schedules
                    .Select(s => new SelectListItem
                    {
                        Value =
                            s.ScheduleId.ToString(),

                        Text =
                            $"{s.Route?.OriginDistrict} → " +
                            $"{s.Route?.DestinationDistrict} | " +
                            $"{s.Vehicle?.CompanyName} | " +
                            $"{s.DepartureTime:dd MMM yyyy hh:mm tt}",

                        Selected =
                            s.ScheduleId == model.ScheduleId

                    })
                    .ToList();


                // Reload seats
                if (schedule != null)
                {
                    var bookedSeatIds =
                        await _context.Bookings
                            .Where(b =>
                                b.ScheduleId ==
                                    model.ScheduleId &&
                                b.BookingId != id &&
                                b.Status != "Cancelled")
                            .Select(b => b.SeatId)
                            .ToListAsync();


                    var seats =
                        await _context.Seats
                            .Where(s =>
                                s.VehicleId ==
                                    schedule.VehicleId &&
                                !bookedSeatIds.Contains(
                                    s.SeatId))
                            .OrderBy(s => s.SeatNumber)
                            .ToListAsync();


                    model.Seats = seats
                        .Select(s => new SelectListItem
                        {
                            Value =
                                s.SeatId.ToString(),

                            Text =
                                $"{s.SeatNumber} ({s.SeatType})",

                            Selected =
                                s.SeatId == model.SeatId

                        })
                        .ToList();
                }


                return View(model);
            }


            // =================================================
            // Update booking
            // =================================================

            existingBooking.ScheduleId =
                model.ScheduleId;

            existingBooking.SeatId =
                model.SeatId;

            existingBooking.Status =
                model.Status;

            existingBooking.TotalAmount =
                model.TotalAmount;


            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Booking updated successfully.";


            return RedirectToAction(nameof(Index));
        }


        // =====================================================
        // GET AVAILABLE SEATS
        // Used by Edit.cshtml
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> GetAvailableSeats(
            int scheduleId,
            int? bookingId = null)
        {
            // Find schedule
            var schedule = await _context.Schedules
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == scheduleId);


            if (schedule == null)
            {
                return Json(
                    new List<object>());
            }


            // Find already booked seats
            var bookedSeatIds = await _context.Bookings
                .Where(b =>
                    b.ScheduleId == scheduleId &&
                    (!bookingId.HasValue ||
                     b.BookingId != bookingId.Value) &&
                    b.Status != "Cancelled")
                .Select(b => b.SeatId)
                .ToListAsync();


            // Get available seats
            var seats = await _context.Seats
                .Where(s =>
                    s.VehicleId == schedule.VehicleId &&
                    !bookedSeatIds.Contains(s.SeatId))
                .OrderBy(s => s.SeatNumber)
                .Select(s => new
                {
                    seatId = s.SeatId,
                    seatNumber = s.SeatNumber,
                    seatType = s.SeatType
                })
                .ToListAsync();


            return Json(seats);
        }


        // =====================================================
        // GET: /Admin/Bookings/Delete/5
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s.Route)
                .Include(b => b.Seat)
                .FirstOrDefaultAsync(
                    b => b.BookingId == id);


            if (booking == null)
            {
                TempData["Error"] =
                    "Booking not found.";

                return RedirectToAction(nameof(Index));
            }


            return View(booking);
        }


        // =====================================================
        // POST: /Admin/Bookings/Delete/5
        // =====================================================
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Seat)
                .FirstOrDefaultAsync(
                    b => b.BookingId == id);


            if (booking == null)
            {
                TempData["Error"] =
                    "Booking not found.";

                return RedirectToAction(nameof(Index));
            }


            _context.Bookings.Remove(booking);

            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Booking deleted successfully.";


            return RedirectToAction(nameof(Index));
        }
    }
}