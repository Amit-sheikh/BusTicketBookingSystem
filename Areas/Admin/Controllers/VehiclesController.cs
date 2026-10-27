using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace BusTicketBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class VehiclesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VehiclesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================
        // GET: /Admin/Vehicles
        // ============================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var vehicles = await _context.Vehicles
                .OrderByDescending(v => v.VehicleId)
                .ToListAsync();

            return View(vehicles);
        }


        // ============================================
        // GET: /Admin/Vehicles/Create
        // ============================================
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Vehicle());
        }


        // ============================================
        // POST: /Admin/Vehicles/Create
        // ============================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromForm] string CompanyName,
            [FromForm] string? CompanyPhone,
            [FromForm] string RegNumber,
            [FromForm] string Type,
            [FromForm] int TotalSeats)
        {
            // Manual validation
            if (string.IsNullOrWhiteSpace(CompanyName))
            {
                ModelState.AddModelError(
                    "CompanyName",
                    "Company Name is required."
                );
            }

            if (string.IsNullOrWhiteSpace(RegNumber))
            {
                ModelState.AddModelError(
                    "RegNumber",
                    "Registration Number is required."
                );
            }

            if (string.IsNullOrWhiteSpace(Type))
            {
                ModelState.AddModelError(
                    "Type",
                    "Vehicle Type is required."
                );
            }

            if (TotalSeats <= 0)
            {
                ModelState.AddModelError(
                    "TotalSeats",
                    "Total Seats must be greater than 0."
                );
            }

            var vehicle = new Vehicle
            {
                CompanyName = CompanyName?.Trim() ?? "",
                CompanyPhone = string.IsNullOrWhiteSpace(CompanyPhone)
                    ? null
                    : CompanyPhone.Trim(),
                RegNumber = RegNumber?.Trim() ?? "",
                Type = Type?.Trim() ?? "",
                TotalSeats = TotalSeats
            };

            // Validation error হলে একই page
            if (!ModelState.IsValid)
            {
                return View(vehicle);
            }

            try
            {
                _context.Vehicles.Add(vehicle);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Vehicle added successfully!";

                // সরাসরি vehicle list page
                return Redirect("/Admin/Vehicles");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "DATABASE ERROR: " +
                    (ex.InnerException?.Message ?? ex.Message)
                );

                return View(vehicle);
            }
        }


        // ============================================
        // GET: /Admin/Vehicles/Edit/5
        // ============================================
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vehicle = await _context.Vehicles.FindAsync(id);

            if (vehicle == null)
            {
                return NotFound();
            }

            return View(vehicle);
        }


        // ============================================
        // POST: /Admin/Vehicles/Edit/5
        // ============================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("VehicleId,CompanyName,CompanyPhone,RegNumber,Type,TotalSeats")]
            Vehicle vehicle)
        {
            if (id != vehicle.VehicleId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(vehicle);
            }

            try
            {
                _context.Vehicles.Update(vehicle);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Vehicle updated successfully!";

                return Redirect("/Admin/Vehicles");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "ERROR: " +
                    (ex.InnerException?.Message ?? ex.Message)
                );

                return View(vehicle);
            }
        }


        // ============================================
        // GET: /Admin/Vehicles/Delete/5
        // ============================================
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vehicle = await _context.Vehicles.FindAsync(id);

            if (vehicle == null)
            {
                return NotFound();
            }

            return View(vehicle);
        }


        // ============================================
        // POST: /Admin/Vehicles/Delete/5
        // ============================================
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var vehicle = await _context.Vehicles.FindAsync(id);

                if (vehicle == null)
                {
                    TempData["Error"] = "Vehicle not found.";

                    return Redirect("/Admin/Vehicles");
                }

                _context.Vehicles.Remove(vehicle);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Vehicle deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Delete Error: " +
                    (ex.InnerException?.Message ?? ex.Message);
            }

            return Redirect("/Admin/Vehicles");
        }
    }
}
