using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models;
using BusTicketBookingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SeatsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SeatsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var seats = await _context.Seats
                .AsNoTracking()
                .Include(s => s.Vehicle)
                .OrderBy(s => s.Vehicle!.CompanyName)
                .ThenBy(s => s.SeatNumber)
                .ToListAsync();

            return View(seats);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new SeatCreateViewModel();
            await LoadVehicles(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SeatCreateViewModel model)
        {
            await ValidateSeatAsync(model);

            if (!ModelState.IsValid)
            {
                await LoadVehicles(model);
                return View(model);
            }

            var seat = new Seat
            {
                VehicleId = model.VehicleId,
                SeatNumber = model.SeatNumber.Trim(),
                SeatType = model.SeatType.Trim(),
                IsBooked = model.IsBooked
            };

            _context.Seats.Add(seat);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Seat added successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null) return NotFound();

            var seat = await _context.Seats.FindAsync(id.Value);
            if (seat is null) return NotFound();

            var model = new SeatCreateViewModel
            {
                SeatId = seat.SeatId,
                VehicleId = seat.VehicleId,
                SeatNumber = seat.SeatNumber,
                SeatType = seat.SeatType,
                IsBooked = seat.IsBooked
            };

            await LoadVehicles(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SeatCreateViewModel model)
        {
            if (id != model.SeatId) return NotFound();

            await ValidateSeatAsync(model, id);

            if (!ModelState.IsValid)
            {
                await LoadVehicles(model);
                return View(model);
            }

            var seat = await _context.Seats.FindAsync(id);
            if (seat is null) return NotFound();

            seat.VehicleId = model.VehicleId;
            seat.SeatNumber = model.SeatNumber.Trim();
            seat.SeatType = model.SeatType.Trim();
            seat.IsBooked = model.IsBooked;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Seat updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id is null) return NotFound();

            var seat = await _context.Seats
                .AsNoTracking()
                .Include(s => s.Vehicle)
                .FirstOrDefaultAsync(s => s.SeatId == id.Value);

            if (seat is null) return NotFound();
            return View(seat);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var seat = await _context.Seats.FindAsync(id);

            if (seat is null)
            {
                TempData["Error"] = "Seat not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Seats.Remove(seat);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Seat deleted successfully!";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This seat cannot be deleted because it is connected to another record.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateSeatAsync(SeatCreateViewModel model, int? currentSeatId = null)
        {
            if (model.VehicleId <= 0 || !await _context.Vehicles.AnyAsync(v => v.VehicleId == model.VehicleId))
            {
                ModelState.AddModelError(nameof(model.VehicleId), "Please select a valid vehicle.");
            }

            if (model.VehicleId > 0 && !string.IsNullOrWhiteSpace(model.SeatNumber))
            {
                var seatNumber = model.SeatNumber.Trim();
                var exists = await _context.Seats.AnyAsync(s =>
                    s.VehicleId == model.VehicleId &&
                    s.SeatNumber == seatNumber &&
                    (!currentSeatId.HasValue || s.SeatId != currentSeatId.Value));

                if (exists)
                {
                    ModelState.AddModelError(nameof(model.SeatNumber), "This seat number already exists for the selected vehicle.");
                }
            }
        }

        private async Task LoadVehicles(SeatCreateViewModel model)
        {
            model.Vehicles = await _context.Vehicles
                .AsNoTracking()
                .OrderBy(v => v.CompanyName)
                .ThenBy(v => v.RegNumber)
                .Select(v => new SelectListItem
                {
                    Value = v.VehicleId.ToString(),
                    Text = v.CompanyName + " - " + v.RegNumber + " (" + v.TotalSeats + " Seats)",
                    Selected = v.VehicleId == model.VehicleId
                })
                .ToListAsync();
        }
    }
}
