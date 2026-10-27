using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models;
using BusTicketBookingSystem.Models.NewFolder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OperatorAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OperatorAssignmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =====================================================
        // GET: /Admin/OperatorAssignments
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var assignments = await _context.OperatorAssignments
                .Include(a => a.OperatorUser)
                .Include(a => a.Schedule)
                    .ThenInclude(s => s!.Vehicle)
                .Include(a => a.Schedule)
                    .ThenInclude(s => s!.Route)
                .OrderByDescending(a => a.AssignedDate)
                .ToListAsync();

            return View(assignments);
        }


        // =====================================================
        // GET: /Admin/OperatorAssignments/Create
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();

            return View();
        }


        // =====================================================
        // POST: /Admin/OperatorAssignments/Create
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string operatorUserId,
            int scheduleId)
        {
            // ---------------------------------------------
            // Basic validation
            // ---------------------------------------------
            if (string.IsNullOrWhiteSpace(operatorUserId))
            {
                ModelState.AddModelError(
                    "operatorUserId",
                    "Please select an operator.");
            }

            if (scheduleId <= 0)
            {
                ModelState.AddModelError(
                    "scheduleId",
                    "Please select a schedule.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(
                    operatorUserId,
                    scheduleId);

                return View();
            }


            // ---------------------------------------------
            // Verify operator actually has Operator role
            // ---------------------------------------------
            var operatorUser =
                await _userManager.FindByIdAsync(operatorUserId);

            if (operatorUser == null ||
                !await _userManager.IsInRoleAsync(
                    operatorUser,
                    "Operator"))
            {
                ModelState.AddModelError(
                    "",
                    "Selected user is not a valid Operator.");

                await LoadDropdowns(
                    operatorUserId,
                    scheduleId);

                return View();
            }


            // ---------------------------------------------
            // Verify schedule exists
            // ---------------------------------------------
            var schedule = await _context.Schedules
                .Include(s => s.Vehicle)
                .Include(s => s.Route)
                .FirstOrDefaultAsync(
                    s => s.ScheduleId == scheduleId);

            if (schedule == null)
            {
                ModelState.AddModelError(
                    "",
                    "Selected schedule was not found.");

                await LoadDropdowns(
                    operatorUserId,
                    scheduleId);

                return View();
            }


            // ---------------------------------------------
            // Prevent duplicate assignment
            // ---------------------------------------------
            var alreadyAssigned =
                await _context.OperatorAssignments.AnyAsync(
                    a =>
                        a.OperatorUserId == operatorUserId &&
                        a.ScheduleId == scheduleId);

            if (alreadyAssigned)
            {
                ModelState.AddModelError(
                    "",
                    "This operator is already assigned to this schedule.");

                await LoadDropdowns(
                    operatorUserId,
                    scheduleId);

                return View();
            }


            // ---------------------------------------------
            // Create assignment
            // ---------------------------------------------
            var assignment = new OperatorAssignment
            {
                OperatorUserId = operatorUserId,
                ScheduleId = scheduleId,
                AssignedDate = DateTime.Now
            };

            _context.OperatorAssignments.Add(assignment);

            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Operator assigned successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =====================================================
        // POST: /Admin/OperatorAssignments/Delete
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var assignment =
                await _context.OperatorAssignments
                    .FirstOrDefaultAsync(
                        a => a.OperatorAssignmentId == id);

            if (assignment == null)
            {
                TempData["Error"] =
                    "Operator assignment was not found.";

                return RedirectToAction(nameof(Index));
            }

            _context.OperatorAssignments.Remove(assignment);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Operator assignment removed successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =====================================================
        // LOAD OPERATOR + SCHEDULE DROPDOWNS
        // =====================================================
        private async Task LoadDropdowns(
            string? selectedOperator = null,
            int? selectedSchedule = null)
        {
            // ---------------------------------------------
            // Operators
            // ---------------------------------------------
            var operators =
                await _userManager.GetUsersInRoleAsync(
                    "Operator");

            var operatorItems = operators
                .OrderBy(x => x.FullName)
                .Select(x => new
                {
                    Id = x.Id,
                    Name = string.IsNullOrWhiteSpace(x.FullName)
                        ? (x.Email ?? "Operator")
                        : x.FullName
                })
                .ToList();

            ViewBag.Operators = new SelectList(
                operatorItems,
                "Id",
                "Name",
                selectedOperator);


            // ---------------------------------------------
            // Schedules
            // ---------------------------------------------
            var schedules = await _context.Schedules
                .Include(s => s.Vehicle)
                .Include(s => s.Route)
                .OrderBy(s => s.DepartureTime)
                .ToListAsync();


            var scheduleItems = schedules
                .Select(s => new
                {
                    Id = s.ScheduleId,

                    Name =
                        $"{s.Vehicle?.CompanyName ?? "Bus"} " +
                        $"({s.Vehicle?.RegNumber ?? "N/A"}) | " +
                        $"{s.Route?.OriginDistrict ?? "Unknown"} → " +
                        $"{s.Route?.DestinationDistrict ?? "Unknown"} | " +
                        $"{s.DepartureTime:dd MMM yyyy, hh:mm tt}"
                })
                .ToList();


            ViewBag.Schedules = new SelectList(
                scheduleItems,
                "Id",
                "Name",
                selectedSchedule);
        }
    }
}
