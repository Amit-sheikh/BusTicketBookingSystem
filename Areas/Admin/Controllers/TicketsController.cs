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
    public class TicketsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TicketsController(ApplicationDbContext context)
        {
            _context = context;
        }


        // =====================================
        // GET: /Admin/Tickets
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var tickets = await _context.Tickets
                .Include(t => t.Booking)
                    .ThenInclude(b => b!.User)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Schedule)
                        .ThenInclude(s => s!.Route)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Seat)

                // Ticket ID ascending
                .OrderBy(t => t.TicketId)

                .ToListAsync();

            return View(tickets);
        }


        // =====================================
        // GET: /Admin/Tickets/Create
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new TicketCreateViewModel
            {
                IssueDate = DateTime.Now
            };

            await LoadBookings(model);

            return View(model);
        }


        // =====================================
        // POST: /Admin/Tickets/Create
        // AUTO GENERATE TICKET
        // =====================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            TicketCreateViewModel model)
        {
            // =====================================
            // Validate Booking ID
            // =====================================

            if (model.BookingId <= 0)
            {
                ModelState.AddModelError(
                    "BookingId",
                    "Please select a booking.");
            }


            // =====================================
            // Find Booking
            // =====================================

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(
                    b => b.BookingId == model.BookingId);


            if (booking == null)
            {
                ModelState.AddModelError(
                    "BookingId",
                    "Please select a valid booking.");
            }


            // =====================================
            // Booking must be Confirmed
            // =====================================

            if (booking != null &&
                booking.Status != "Confirmed")
            {
                ModelState.AddModelError(
                    "BookingId",
                    "Only confirmed bookings can generate a ticket.");
            }


            // =====================================
            // One Booking = One Ticket
            // =====================================

            if (model.BookingId > 0)
            {
                bool ticketExists =
                    await _context.Tickets
                        .AnyAsync(
                            t => t.BookingId ==
                                 model.BookingId);


                if (ticketExists)
                {
                    ModelState.AddModelError(
                        "BookingId",
                        "A ticket already exists for this booking.");
                }
            }


            // =====================================
            // Validate Issue Date
            // =====================================

            if (model.IssueDate == default)
            {
                model.IssueDate = DateTime.Now;
            }


            // =====================================
            // Validation Failed
            // =====================================

            if (!ModelState.IsValid)
            {
                await LoadBookings(model);

                return View(model);
            }


            try
            {
                // =====================================
                // Generate Unique Ticket Code
                // Example:
                // TKT-20260924-5832
                // =====================================

                string ticketCode;
                bool codeExists;

                do
                {
                    ticketCode =
                        $"TKT-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 10000)}";

                    codeExists =
                        await _context.Tickets
                            .AnyAsync(
                                t => t.TicketCode ==
                                     ticketCode);

                }
                while (codeExists);


                // =====================================
                // Create Ticket
                // =====================================

                var ticket = new Ticket
                {
                    BookingId = model.BookingId,

                    TicketCode = ticketCode,

                    IssueDate = model.IssueDate
                };


                _context.Tickets.Add(ticket);

                await _context.SaveChangesAsync();


                TempData["Success"] =
                    $"Ticket generated successfully! Ticket Code: {ticketCode}";


                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Database Error: " +
                    (ex.InnerException?.Message ??
                     ex.Message));


                await LoadBookings(model);

                return View(model);
            }
        }


        // =====================================
        // GET: /Admin/Tickets/Details/5
        // VIEW + PRINT TICKET
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Booking)
                    .ThenInclude(b => b!.User)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Schedule)
                        .ThenInclude(s => s!.Route)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Schedule)
                        .ThenInclude(s => s!.Vehicle)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Seat)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Payment)

                .FirstOrDefaultAsync(
                    t => t.TicketId == id);


            if (ticket == null)
            {
                TempData["Error"] =
                    "Ticket not found.";

                return RedirectToAction(nameof(Index));
            }


            return View(ticket);
        }


        // =====================================
        // GET: /Admin/Tickets/Delete/5
        // =====================================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Booking)
                    .ThenInclude(b => b!.User)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Schedule)
                        .ThenInclude(s => s!.Route)

                .Include(t => t.Booking)
                    .ThenInclude(b => b!.Seat)

                .FirstOrDefaultAsync(
                    t => t.TicketId == id);


            if (ticket == null)
            {
                TempData["Error"] =
                    "Ticket not found.";

                return RedirectToAction(nameof(Index));
            }


            return View(ticket);
        }


        // =====================================
        // POST: /Admin/Tickets/Delete/5
        // =====================================
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var ticket = await _context.Tickets
                .FirstOrDefaultAsync(
                    t => t.TicketId == id);


            if (ticket == null)
            {
                TempData["Error"] =
                    "Ticket not found.";

                return RedirectToAction(nameof(Index));
            }


            try
            {
                _context.Tickets.Remove(ticket);

                await _context.SaveChangesAsync();


                TempData["Success"] =
                    "Ticket deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Database Error: " +
                    (ex.InnerException?.Message ??
                     ex.Message);
            }


            return RedirectToAction(nameof(Index));
        }


        // =====================================
        // LOAD BOOKINGS WITHOUT TICKETS
        // ONLY CONFIRMED BOOKINGS
        // =====================================
        private async Task LoadBookings(
            TicketCreateViewModel model)
        {
            // =====================================
            // Get Booking IDs that already
            // have tickets
            // =====================================

            var ticketedBookingIds =
                await _context.Tickets
                    .Select(t => t.BookingId)
                    .ToListAsync();


            // =====================================
            // Load only:
            //
            // 1. Confirmed bookings
            // 2. No existing ticket
            // =====================================

            var bookings =
                await _context.Bookings

                    .Include(b => b.User)

                    .Include(b => b.Schedule)
                        .ThenInclude(s => s!.Route)

                    .Include(b => b.Seat)

                    .Where(b =>
                        b.Status == "Confirmed" &&
                        !ticketedBookingIds
                            .Contains(b.BookingId))

                    .OrderByDescending(
                        b => b.BookingDate)

                    .ToListAsync();


            // =====================================
            // Create dropdown list
            // =====================================

            model.Bookings =
                bookings
                    .Select(b => new SelectListItem
                    {
                        Value =
                            b.BookingId.ToString(),

                        Text =
                            $"Booking #{b.BookingId} | " +
                            $"{(
                                b.User?.FullName ??
                                b.User?.Email ??
                                "Customer"
                            )} | " +
                            $"{(
                                b.Schedule?.Route
                                    ?.OriginDistrict ??
                                "Unknown"
                            )} → " +
                            $"{(
                                b.Schedule?.Route
                                    ?.DestinationDistrict ??
                                "Unknown"
                            )} | " +
                            $"Seat: {(
                                b.Seat?.SeatNumber ??
                                "N/A"
                            )} | " +
                            $"{b.TotalAmount:N2} BDT",

                        Selected =
                            b.BookingId ==
                            model.BookingId
                    })
                    .ToList();
        }
    }
}