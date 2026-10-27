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
    public class PaymentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PaymentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =====================================
        // GET: /Admin/Payments
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var payments = await _context.Payments
                .Include(p => p.Booking)
                    .ThenInclude(b => b!.User)
                .Include(p => p.Booking)
                    .ThenInclude(b => b!.Schedule)
                        .ThenInclude(s => s!.Route)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return View(payments);
        }

        // =====================================
        // GET: /Admin/Payments/Create
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new PaymentCreateViewModel
            {
                Status = "Pending"
            };

            await LoadBookings(model);

            return View(model);
        }

        // =====================================
        // POST: /Admin/Payments/Create
        // =====================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaymentCreateViewModel model)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

            if (booking == null)
            {
                ModelState.AddModelError(
                    "BookingId",
                    "Please select a valid booking.");
            }

            // Check duplicate payment
            if (model.BookingId > 0)
            {
                bool paymentExists = await _context.Payments
                    .AnyAsync(p => p.BookingId == model.BookingId);

                if (paymentExists)
                {
                    ModelState.AddModelError(
                        "BookingId",
                        "A payment already exists for this booking.");
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadBookings(model);
                return View(model);
            }

            try
            {
                var payment = new Payment
                {
                    BookingId = model.BookingId,
                    Amount = model.Amount,
                    Method = model.Method,
                    Status = model.Status,
                    PaymentDate = DateTime.Now
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Payment created successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Database Error: " +
                    (ex.InnerException?.Message ?? ex.Message));

                await LoadBookings(model);
                return View(model);
            }
        }

        // =====================================
        // GET: /Admin/Payments/Edit/5
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var payment = await _context.Payments
                .Include(p => p.Booking)
                    .ThenInclude(b => b!.Schedule)
                        .ThenInclude(s => s!.Route)
                .FirstOrDefaultAsync(p => p.PaymentId == id);

            if (payment == null)
            {
                TempData["Error"] = "Payment not found.";
                return RedirectToAction(nameof(Index));
            }

            var model = new PaymentEditViewModel
            {
                PaymentId = payment.PaymentId,
                BookingId = payment.BookingId,
                Amount = payment.Amount,
                Method = payment.Method,
                Status = payment.Status
            };

            await LoadBookingsForEdit(model, payment.PaymentId);

            return View(model);
        }

        // =====================================
        // POST: /Admin/Payments/Edit/5
        // =====================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            PaymentEditViewModel model)
        {
            if (id != model.PaymentId)
            {
                return NotFound();
            }

            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.PaymentId == id);

            if (payment == null)
            {
                TempData["Error"] = "Payment not found.";
                return RedirectToAction(nameof(Index));
            }

            // Validate booking
            var bookingExists = await _context.Bookings
                .AnyAsync(b => b.BookingId == model.BookingId);

            if (!bookingExists)
            {
                ModelState.AddModelError(
                    "BookingId",
                    "Please select a valid booking.");
            }

            // Check if another payment already exists
            if (model.BookingId > 0)
            {
                bool anotherPaymentExists = await _context.Payments
                    .AnyAsync(p =>
                        p.PaymentId != id &&
                        p.BookingId == model.BookingId);

                if (anotherPaymentExists)
                {
                    ModelState.AddModelError(
                        "BookingId",
                        "Another payment already exists for this booking.");
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadBookingsForEdit(model, id);
                return View(model);
            }

            try
            {
                payment.BookingId = model.BookingId;
                payment.Amount = model.Amount;
                payment.Method = model.Method;
                payment.Status = model.Status;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Payment updated successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Database Error: " +
                    (ex.InnerException?.Message ?? ex.Message));

                await LoadBookingsForEdit(model, id);

                return View(model);
            }
        }

        // =====================================
        // LOAD ALL BOOKINGS FOR CREATE
        // =====================================
        private async Task LoadBookings(PaymentCreateViewModel model)
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            model.Bookings = bookings
                .Select(b => new SelectListItem
                {
                    Value = b.BookingId.ToString(),

                    Text =
                        $"Booking #{b.BookingId} | " +
                        $"{(b.User?.FullName ?? b.User?.Email ?? "Customer")} | " +
                        $"{(b.Schedule?.Route?.OriginDistrict ?? "Unknown")} → " +
                        $"{(b.Schedule?.Route?.DestinationDistrict ?? "Unknown")} | " +
                        $"{b.TotalAmount:N2} BDT",

                    Selected = b.BookingId == model.BookingId
                })
                .ToList();
        }

        // =====================================
        // LOAD BOOKINGS FOR EDIT
        // Current payment booking is included
        // =====================================
        private async Task LoadBookingsForEdit(
            PaymentEditViewModel model,
            int currentPaymentId)
        {
            // Find bookings that have payments
            // except the current payment's booking
            var paidBookingIds = await _context.Payments
                .Where(p => p.PaymentId != currentPaymentId)
                .Select(p => p.BookingId)
                .ToListAsync();

            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)
                .Where(b => !paidBookingIds.Contains(b.BookingId))
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            model.Bookings = bookings
                .Select(b => new SelectListItem
                {
                    Value = b.BookingId.ToString(),

                    Text =
                        $"Booking #{b.BookingId} | " +
                        $"{(b.User?.FullName ?? b.User?.Email ?? "Customer")} | " +
                        $"{(b.Schedule?.Route?.OriginDistrict ?? "Unknown")} → " +
                        $"{(b.Schedule?.Route?.DestinationDistrict ?? "Unknown")} | " +
                        $"{b.TotalAmount:N2} BDT",

                    Selected = b.BookingId == model.BookingId
                })
                .ToList();
        }
        // =====================================
        // GET: /Admin/Payments/Delete/5
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var payment = await _context.Payments
                .Include(p => p.Booking)
                    .ThenInclude(b => b!.User)
                .Include(p => p.Booking)
                    .ThenInclude(b => b!.Schedule)
                        .ThenInclude(s => s!.Route)
                .FirstOrDefaultAsync(p => p.PaymentId == id);

            if (payment == null)
            {
                TempData["Error"] = "Payment not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(payment);
        }


        // =====================================
        // POST: /Admin/Payments/Delete/5
        // =====================================
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.PaymentId == id);

            if (payment == null)
            {
                TempData["Error"] = "Payment not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Payments.Remove(payment);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Payment deleted successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Payment could not be deleted: " +
                    (ex.InnerException?.Message ?? ex.Message);

                return RedirectToAction(nameof(Index));
            }
        }

    }
}
