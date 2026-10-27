using System.Security.Claims;
using BusTicketBookingSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Areas.Operator.Controllers
{
    [Area("Operator")]
    [Authorize(Roles = "Operator")]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }


        // =====================================================
        // OPERATOR DASHBOARD
        // GET: /Operator/Home
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }


            // =================================================
            // GET ASSIGNED TRIPS
            // =================================================

            var assignments = await _context.OperatorAssignments
                .Where(a => a.OperatorUserId == userId)

                .Include(a => a.Schedule)
                    .ThenInclude(s => s!.Vehicle)

                .Include(a => a.Schedule)
                    .ThenInclude(s => s!.Route)

                .OrderBy(a =>
                    a.Schedule != null
                        ? a.Schedule.DepartureTime
                        : DateTime.MaxValue
                )

                .ToListAsync();


            // =================================================
            // DASHBOARD STATISTICS
            // =================================================

            var totalTrips = assignments.Count;

            var completedTrips = assignments.Count(a =>
                string.Equals(
                    a.TripStatus,
                    "Completed",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            var upcomingTrips = assignments.Count(a =>
                !string.Equals(
                    a.TripStatus,
                    "Completed",
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                !string.Equals(
                    a.TripStatus,
                    "Cancelled",
                    StringComparison.OrdinalIgnoreCase
                )
            );


            ViewBag.TotalTrips = totalTrips;
            ViewBag.UpcomingTrips = upcomingTrips;
            ViewBag.CompletedTrips = completedTrips;


            return View(assignments);
        }



        // =====================================================
        // UPDATE TRIP STATUS
        // POST: /Operator/Home/UpdateStatus
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string? status)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }


            // =================================================
            // FIND ASSIGNMENT
            // =================================================

            var assignment = await _context.OperatorAssignments
                .FirstOrDefaultAsync(a =>
                    a.OperatorAssignmentId == id &&
                    a.OperatorUserId == userId
                );


            if (assignment == null)
            {
                TempData["Error"] =
                    "Trip assignment was not found.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // CURRENT STATUS
            // =================================================

            var currentStatus =
                string.IsNullOrWhiteSpace(
                    assignment.TripStatus
                )
                    ? "Assigned"
                    : assignment.TripStatus.Trim();


            status = status?.Trim() ?? string.Empty;


            // =================================================
            // NORMALIZE STATUS
            // =================================================

            if (status.Equals(
                "started",
                StringComparison.OrdinalIgnoreCase))
            {
                status = "Started";
            }
            else if (status.Equals(
                "running",
                StringComparison.OrdinalIgnoreCase))
            {
                status = "Running";
            }
            else if (status.Equals(
                "completed",
                StringComparison.OrdinalIgnoreCase))
            {
                status = "Completed";
            }
            else if (status.Equals(
                "cancelled",
                StringComparison.OrdinalIgnoreCase))
            {
                status = "Cancelled";
            }


            // =================================================
            // ASSIGNED → STARTED
            // =================================================

            if (
                currentStatus.Equals(
                    "Assigned",
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                status == "Started"
            )
            {
                assignment.TripStatus = "Started";

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Trip started successfully.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // ASSIGNED → CANCELLED
            // =================================================

            if (
                currentStatus.Equals(
                    "Assigned",
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                status == "Cancelled"
            )
            {
                assignment.TripStatus = "Cancelled";

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Trip cancelled successfully.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // STARTED → RUNNING
            // =================================================

            if (
                currentStatus.Equals(
                    "Started",
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                status == "Running"
            )
            {
                assignment.TripStatus = "Running";

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Trip is now running.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // RUNNING → COMPLETED
            // =================================================

            if (
                currentStatus.Equals(
                    "Running",
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                status == "Completed"
            )
            {
                assignment.TripStatus = "Completed";

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Trip completed successfully.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // ALREADY COMPLETED
            // =================================================

            if (
                currentStatus.Equals(
                    "Completed",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                TempData["Error"] =
                    "This trip has already been completed.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // ALREADY CANCELLED
            // =================================================

            if (
                currentStatus.Equals(
                    "Cancelled",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                TempData["Error"] =
                    "This trip has already been cancelled.";

                return RedirectToAction(nameof(Index));
            }


            // =================================================
            // INVALID TRANSITION
            // =================================================

            TempData["Error"] =
                $"Cannot change trip status from {currentStatus} to {status}.";

            return RedirectToAction(nameof(Index));
        }

// =====================================================
        // PASSENGER LIST
        // GET: /Operator/Home/PassengerList/{scheduleId}
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> PassengerList(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            if (id <= 0)
            {
                TempData["Error"] = "Invalid schedule.";
                return RedirectToAction(nameof(Index));
            }

            // The Index view sends ScheduleId.
            // Verify that this schedule belongs to the current operator assignment.
            var assignment = await _context.OperatorAssignments
                .Include(a => a.Schedule)
                    .ThenInclude(s => s!.Vehicle)
                .Include(a => a.Schedule)
                    .ThenInclude(s => s!.Route)
                .FirstOrDefaultAsync(a =>
                    a.ScheduleId == id &&
                    a.OperatorUserId == userId
                );

            if (assignment == null)
            {
                TempData["Error"] =
                    "This trip is not assigned to your operator account.";

                return RedirectToAction(nameof(Index));
            }

            if (assignment.Schedule == null)
            {
                TempData["Error"] =
                    "Schedule information was not found.";

                return RedirectToAction(nameof(Index));
            }

            var passengers = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Seat)
                .Where(b =>
                    b.ScheduleId == assignment.ScheduleId &&
                    b.Status != "Cancelled"
                )
                .OrderBy(b =>
                    b.Seat != null
                        ? b.Seat.SeatNumber
                        : string.Empty
                )
                .ToListAsync();

            ViewBag.Assignment = assignment;

            return View(passengers);
        }
    }
}
