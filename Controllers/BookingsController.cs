using System.Security.Claims;
using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models.NewFolder;
using BusTicketBookingSystem.Services;
using BusTicketBookingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;

        public BookingsController(
            ApplicationDbContext context,
            EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }


        // =========================================================
        // CREATE BOOKING - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Create(int scheduleId)
        {
            var schedule = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId);

            if (schedule == null)
            {
                TempData["Error"] =
                    "Selected bus schedule was not found.";

                return RedirectToAction("Index", "Home");
            }

            // -----------------------------------------------------
            // Availability
            // Cancelled bookings do not block seats.
            // -----------------------------------------------------

            var bookedSeatIds = await _context.Bookings
                .Where(b =>
                    b.ScheduleId == scheduleId &&
                    b.Status != "Cancelled")
                .Select(b => b.SeatId)
                .ToListAsync();

            var seats = await _context.Seats
                .Where(s => s.VehicleId == schedule.VehicleId)
                .OrderBy(s => s.SeatNumber)
                .ToListAsync();

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var activeTicketCount =
                string.IsNullOrWhiteSpace(userId)
                    ? 0
                    : await _context.Bookings
                        .CountAsync(b =>
                            b.UserId == userId &&
                            b.Status != "Cancelled");

            var model = new SeatSelectionViewModel
            {
                Schedule = schedule,
                Seats = seats,
                BookedSeatIds = bookedSeatIds.ToHashSet(),
                Fare = schedule.Route?.BaseFare ?? 0,
                ActiveTicketCount = activeTicketCount
            };

            return View(model);
        }


        // =========================================================
        // CREATE BOOKING - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int scheduleId,
            List<int> seatIds)
        {
            var schedule = await _context.Schedules
                .Include(s => s.Route)
                .Include(s => s.Vehicle)
                .FirstOrDefaultAsync(s =>
                    s.ScheduleId == scheduleId);

            if (schedule == null)
            {
                TempData["Error"] =
                    "Bus schedule was not found.";

                return RedirectToAction("Index", "Home");
            }

            // -----------------------------------------------------
            // Do not allow booking after departure
            // -----------------------------------------------------

            if (schedule.DepartureTime <= DateTime.Now)
            {
                TempData["Error"] =
                    "This bus has already departed. " +
                    "New bookings are not allowed.";

                return RedirectToAction("Index", "Home");
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            var selectedSeatIds =
                (seatIds ?? new List<int>())
                .Distinct()
                .ToList();

            // -----------------------------------------------------
            // At least one seat
            // -----------------------------------------------------

            if (selectedSeatIds.Count == 0)
            {
                TempData["Error"] =
                    "Please select at least one seat.";

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }

            // -----------------------------------------------------
            // Maximum 10 tickets
            // -----------------------------------------------------

            const int maxTicketsPerCustomer = 10;

            if (selectedSeatIds.Count > maxTicketsPerCustomer)
            {
                TempData["Error"] =
                    $"You can select a maximum of " +
                    $"{maxTicketsPerCustomer} tickets at a time.";

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }

            // -----------------------------------------------------
            // Check customer's current active tickets
            // -----------------------------------------------------

            var activeTicketCount =
                await _context.Bookings
                    .CountAsync(b =>
                        b.UserId == userId &&
                        b.Status != "Cancelled");

            var remainingSlots =
                maxTicketsPerCustomer -
                activeTicketCount;

            if (remainingSlots <= 0)
            {
                TempData["Error"] =
                    $"You have already reached the maximum " +
                    $"limit of {maxTicketsPerCustomer} active tickets. " +
                    $"Please cancel an existing booking before " +
                    $"making another booking.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            if (selectedSeatIds.Count > remainingSlots)
            {
                TempData["Error"] =
                    $"You already have {activeTicketCount} " +
                    $"active ticket(s). You can select only " +
                    $"{remainingSlots} more ticket(s).";

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }

            // -----------------------------------------------------
            // Validate selected seats
            // -----------------------------------------------------

            var seats = await _context.Seats
                .Where(s =>
                    s.VehicleId == schedule.VehicleId &&
                    selectedSeatIds.Contains(s.SeatId))
                .ToListAsync();

            if (seats.Count != selectedSeatIds.Count)
            {
                TempData["Error"] =
                    "One or more selected seats are invalid " +
                    "for this bus.";

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }

            // -----------------------------------------------------
            // Check already booked seats
            // -----------------------------------------------------

            var alreadyBookedSeatIds =
                await _context.Bookings
                    .Where(b =>
                        b.ScheduleId == scheduleId &&
                        b.Status != "Cancelled" &&
                        selectedSeatIds.Contains(b.SeatId))
                    .Select(b => b.SeatId)
                    .ToListAsync();

            if (alreadyBookedSeatIds.Any())
            {
                TempData["Error"] =
                    "One or more selected seats have just been " +
                    "booked. Please select the available seats again.";

                return RedirectToAction(
                    nameof(Create),
                    new { scheduleId });
            }

            // -----------------------------------------------------
            // Fare
            // -----------------------------------------------------

            var fare =
                schedule.Route?.BaseFare ?? 0;

            // -----------------------------------------------------
            // Create bookings
            // -----------------------------------------------------

            var bookings = selectedSeatIds
                .Select(seatId => new Booking
                {
                    UserId = userId,
                    ScheduleId = scheduleId,
                    SeatId = seatId,
                    TotalAmount = fare,
                    Status = "Pending",
                    BookingDate = DateTime.Now
                })
                .ToList();

            _context.Bookings.AddRange(bookings);

            await _context.SaveChangesAsync();

            // -----------------------------------------------------
            // Redirect to payment
            // -----------------------------------------------------

            var bookingIds =
                string.Join(
                    ",",
                    bookings.Select(b => b.BookingId));

            return RedirectToAction(
                "Create",
                "Payments",
                new { bookingIds });
        }


        // =========================================================
        // MY BOOKINGS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            var bookings = await _context.Bookings
                .Where(b => b.UserId == userId)

                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)

                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Vehicle)

                .Include(b => b.Seat)

                .Include(b => b.Payment)

                .Include(b => b.Ticket)

                .OrderByDescending(b => b.BookingDate)

                .ToListAsync();

            // -----------------------------------------------------
            // Clean up stale reservations
            // -----------------------------------------------------

            var staleBookings = bookings
                .Where(b =>
                    b.Status == "Pending" &&
                    b.Payment != null &&
                    (
                        b.Payment.Status == "Failed" ||
                        b.Payment.Status == "Cancelled"
                    ))
                .ToList();

            if (staleBookings.Count > 0)
            {
                foreach (var booking in staleBookings)
                {
                    booking.Status = "Cancelled";
                }

                await _context.SaveChangesAsync();
            }

            return View(bookings);
        }


        // =========================================================
        // CANCELLATION PREVIEW
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> CancelPreview(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            var booking = await _context.Bookings
                .Where(b =>
                    b.BookingId == id &&
                    b.UserId == userId)

                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)

                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Vehicle)

                .Include(b => b.Seat)

                .Include(b => b.Payment)

                .Include(b => b.Ticket)

                .FirstOrDefaultAsync();

            if (booking == null)
                return NotFound();

            // -----------------------------------------------------
            // Only confirmed tickets can be cancelled
            // -----------------------------------------------------

            if (booking.Status != "Confirmed")
            {
                TempData["Error"] =
                    "Only confirmed tickets can be cancelled.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            // -----------------------------------------------------
            // Schedule validation
            // -----------------------------------------------------

            if (booking.Schedule == null)
            {
                TempData["Error"] =
                    "Schedule information was not found.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            var departureTime =
                booking.Schedule.DepartureTime;

            var hoursUntilDeparture =
                (departureTime - DateTime.Now)
                .TotalHours;

            // -----------------------------------------------------
            // No cancellation after departure
            // -----------------------------------------------------

            if (departureTime <= DateTime.Now)
            {
                TempData["Error"] =
                    "This ticket cannot be cancelled because " +
                    "the scheduled departure time has already passed.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            // -----------------------------------------------------
            // Cancellation policy
            // -----------------------------------------------------

            decimal cancellationFeePercentage;

            if (hoursUntilDeparture >= 24)
            {
                cancellationFeePercentage = 10m;
            }
            else if (hoursUntilDeparture >= 6)
            {
                cancellationFeePercentage = 25m;
            }
            else if (hoursUntilDeparture >= 2)
            {
                cancellationFeePercentage = 50m;
            }
            else
            {
                cancellationFeePercentage = 100m;
            }

            // -----------------------------------------------------
            // Calculate fee
            // -----------------------------------------------------

            var originalAmount =
                booking.TotalAmount;

            var cancellationFee =
                Math.Round(
                    originalAmount *
                    cancellationFeePercentage /
                    100m,
                    2);

            var refundAmount =
                Math.Round(
                    originalAmount -
                    cancellationFee,
                    2);

            // -----------------------------------------------------
            // Send values to view
            // -----------------------------------------------------

            ViewBag.CancellationFeePercentage =
                cancellationFeePercentage;

            ViewBag.CancellationFee =
                cancellationFee;

            ViewBag.RefundAmount =
                refundAmount;

            ViewBag.HoursUntilDeparture =
                Math.Max(
                    0,
                    hoursUntilDeparture);

            return View(booking);
        }


        // =========================================================
        // CANCEL BOOKING
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            // -----------------------------------------------------
            // Load booking
            // -----------------------------------------------------

            var booking = await _context.Bookings
                .Where(b =>
                    b.BookingId == id &&
                    b.UserId == userId)

                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)

                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Vehicle)

                .Include(b => b.Seat)

                .Include(b => b.Payment)

                .Include(b => b.Ticket)

                .FirstOrDefaultAsync();

            if (booking == null)
                return NotFound();

            // -----------------------------------------------------
            // Already cancelled
            // -----------------------------------------------------

            if (booking.Status == "Cancelled")
            {
                TempData["Error"] =
                    "This booking has already been cancelled.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            // -----------------------------------------------------
            // Schedule validation
            // -----------------------------------------------------

            if (booking.Schedule == null)
            {
                TempData["Error"] =
                    "Schedule information was not found.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            var departureTime =
                booking.Schedule.DepartureTime;

            // -----------------------------------------------------
            // No cancellation after departure
            // -----------------------------------------------------

            if (departureTime <= DateTime.Now)
            {
                TempData["Error"] =
                    "This ticket cannot be cancelled because " +
                    "the scheduled departure time has already passed.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            // -----------------------------------------------------
            // Pending booking
            // -----------------------------------------------------

            if (booking.Status != "Confirmed")
            {
                booking.Status = "Cancelled";

                if (booking.Payment != null)
                {
                    booking.Payment.Status =
                        "Cancelled";
                }

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Booking cancelled successfully.";

                return RedirectToAction(
                    nameof(MyBookings));
            }

            // -----------------------------------------------------
            // Calculate time until departure
            // -----------------------------------------------------

            var hoursUntilDeparture =
                (departureTime - DateTime.Now)
                .TotalHours;

            // -----------------------------------------------------
            // Cancellation policy
            // -----------------------------------------------------

            decimal cancellationFeePercentage;

            if (hoursUntilDeparture >= 24)
            {
                // 24+ hours
                cancellationFeePercentage = 10m;
            }
            else if (hoursUntilDeparture >= 6)
            {
                // 6-24 hours
                cancellationFeePercentage = 25m;
            }
            else if (hoursUntilDeparture >= 2)
            {
                // 2-6 hours
                cancellationFeePercentage = 50m;
            }
            else
            {
                // Less than 2 hours
                cancellationFeePercentage = 100m;
            }

            // -----------------------------------------------------
            // Calculate amounts
            // -----------------------------------------------------

            var originalAmount =
                booking.TotalAmount;

            var cancellationFee =
                Math.Round(
                    originalAmount *
                    cancellationFeePercentage /
                    100m,
                    2);

            var refundAmount =
                Math.Round(
                    originalAmount -
                    cancellationFee,
                    2);

            // -----------------------------------------------------
            // Save payment cancellation information
            // -----------------------------------------------------

            if (booking.Payment != null)
            {
                booking.Payment.CancellationFee =
                    cancellationFee;

                booking.Payment.RefundAmount =
                    refundAmount;

                booking.Payment.RefundDate =
                    DateTime.Now;

                // Academic/demo refund status.
                // This records refund in database.
                // It does NOT call real SSLCommerz refund API.

                booking.Payment.Status =
                    refundAmount > 0
                        ? "Refunded"
                        : "Cancelled";
            }

            // -----------------------------------------------------
            // Cancel booking
            // -----------------------------------------------------

            booking.Status = "Cancelled";

            // -----------------------------------------------------
            // Save everything
            // -----------------------------------------------------

            await _context.SaveChangesAsync();

            // =====================================================
            // SEND CANCELLATION CONFIRMATION EMAIL
            // =====================================================

            bool emailSent = false;

            try
            {
                // -------------------------------------------------
                // Get customer
                // -------------------------------------------------

                var customer = await _context.Users
                    .FirstOrDefaultAsync(u =>
                        u.Id == userId);

                var customerEmail =
                    customer?.Email;

                var customerName =
                    customer?.UserName ?? "Customer";

                // -------------------------------------------------
                // Get bus information
                // -------------------------------------------------

                var busName =
                    booking.Schedule.Vehicle?.CompanyName
                    ?? "BusGo Bus";

                // -------------------------------------------------
                // Get route information
                // -------------------------------------------------

                var routeName =
                    booking.Schedule.Route != null
                        ? $"{booking.Schedule.Route.OriginLocation} → " +
                          $"{booking.Schedule.Route.DestinationLocation}"
                        : "Bus Route";

                // -------------------------------------------------
                // Get seat number
                // -------------------------------------------------

                var seatNumber =
                    booking.Seat?.SeatNumber
                    ?? "N/A";

                // -------------------------------------------------
                // Get ticket code
                // -------------------------------------------------

                var ticketCode =
                    booking.Ticket?.TicketCode
                    ?? $"BOOK-{booking.BookingId}";

                // -------------------------------------------------
                // Send email
                // -------------------------------------------------

                if (!string.IsNullOrWhiteSpace(customerEmail))
                {
                    await _emailService
                        .SendCancellationConfirmationAsync(
                            customerEmail,
                            customerName,
                            busName,
                            routeName,
                            seatNumber,
                            originalAmount,
                            cancellationFee,
                            refundAmount,
                            ticketCode,
                            DateTime.Now
                        );

                    emailSent = true;
                }
            }
            catch (Exception)
            {
                // Email failure must not undo cancellation.
                emailSent = false;
            }

            // -----------------------------------------------------
            // Success message
            // -----------------------------------------------------

            if (emailSent)
            {
                TempData["Success"] =
                    $"Ticket cancelled successfully. " +
                    $"Cancellation fee: ৳{cancellationFee:N2}. " +
                    $"Refund amount: ৳{refundAmount:N2}. " +
                    $"A cancellation confirmation email has been sent.";
            }
            else
            {
                TempData["Warning"] =
                    "Ticket was cancelled successfully, " +
                    "but the cancellation email could not be sent.";

                TempData["Success"] =
                    $"Ticket cancelled successfully. " +
                    $"Cancellation fee: ৳{cancellationFee:N2}. " +
                    $"Refund amount: ৳{refundAmount:N2}.";
            }

            return RedirectToAction(
                nameof(MyBookings));
        }
    }
}