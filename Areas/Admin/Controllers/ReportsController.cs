using BusTicketBookingSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace BusTicketBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // REPORT INDEX
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? bookingId,
            string? ticketCode,
            string? customer,
            string? bus,
            string? route,
            DateTime? fromDate,
            DateTime? toDate,
            string? paymentStatus)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Vehicle)
                .Include(b => b.Seat)
                .Include(b => b.Payment)
                .Include(b => b.Ticket)
                .AsQueryable();


            // =====================================================
            // BOOKING ID
            // =====================================================

            if (!string.IsNullOrWhiteSpace(bookingId))
            {
                if (int.TryParse(bookingId, out int id))
                {
                    query = query.Where(b =>
                        b.BookingId == id);
                }
                else
                {
                    query = query.Where(b => false);
                }
            }


            // =====================================================
            // TICKET CODE
            // =====================================================

            if (!string.IsNullOrWhiteSpace(ticketCode))
            {
                ticketCode = ticketCode.Trim();

                query = query.Where(b =>
                    b.Ticket != null &&
                    b.Ticket.TicketCode != null &&
                    b.Ticket.TicketCode.Contains(ticketCode));
            }


            // =====================================================
            // CUSTOMER NAME / EMAIL
            // =====================================================

            if (!string.IsNullOrWhiteSpace(customer))
            {
                customer = customer.Trim();

                query = query.Where(b =>
                    b.User != null &&
                    (
                        (b.User.UserName != null &&
                         b.User.UserName.Contains(customer))

                        ||

                        (b.User.Email != null &&
                         b.User.Email.Contains(customer))
                    ));
            }


            // =====================================================
            // BUS / REGISTRATION
            // =====================================================

            if (!string.IsNullOrWhiteSpace(bus))
            {
                bus = bus.Trim();

                query = query.Where(b =>
                    b.Schedule != null &&
                    b.Schedule.Vehicle != null &&
                    (
                        (b.Schedule.Vehicle.CompanyName != null &&
                         b.Schedule.Vehicle.CompanyName.Contains(bus))

                        ||

                        (b.Schedule.Vehicle.RegNumber != null &&
                         b.Schedule.Vehicle.RegNumber.Contains(bus))
                    ));
            }


            // =====================================================
            // ROUTE
            // =====================================================

            if (!string.IsNullOrWhiteSpace(route))
            {
                route = route.Trim();

                query = query.Where(b =>
                    b.Schedule != null &&
                    b.Schedule.Route != null &&
                    (
                        (b.Schedule.Route.OriginLocation != null &&
                         b.Schedule.Route.OriginLocation.Contains(route))

                        ||

                        (b.Schedule.Route.DestinationLocation != null &&
                         b.Schedule.Route.DestinationLocation.Contains(route))
                    ));
            }


            // =====================================================
            // FROM DATE
            // =====================================================

            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;

                query = query.Where(b =>
                    b.BookingDate >= startDate);
            }


            // =====================================================
            // TO DATE
            // =====================================================

            if (toDate.HasValue)
            {
                var endDate =
                    toDate.Value.Date.AddDays(1);

                query = query.Where(b =>
                    b.BookingDate < endDate);
            }


            // =====================================================
            // PAYMENT STATUS
            // =====================================================

            if (!string.IsNullOrWhiteSpace(paymentStatus) &&
                paymentStatus != "All")
            {
                paymentStatus = paymentStatus.Trim();

                query = query.Where(b =>
                    b.Payment != null &&
                    b.Payment.Status == paymentStatus);
            }


            // =====================================================
            // GET BOOKINGS
            // =====================================================

            var bookings = await query
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();


            // =====================================================
            // SUMMARY
            // =====================================================

            ViewBag.TotalBookings =
                bookings.Count;

            ViewBag.ConfirmedBookings =
                bookings.Count(b =>
                    b.Status == "Confirmed");

            ViewBag.CancelledBookings =
                bookings.Count(b =>
                    b.Status == "Cancelled");

            ViewBag.PendingBookings =
                bookings.Count(b =>
                    b.Status == "Pending");

            ViewBag.TotalRevenue =
                bookings
                    .Where(b =>
                        b.Status == "Confirmed")
                    .Sum(b => b.TotalAmount);

            ViewBag.TotalRefund =
                bookings
                    .Where(b =>
                        b.Payment != null)
                    .Sum(b =>
                        b.Payment!.RefundAmount);


            // =====================================================
            // KEEP FILTER VALUES
            // =====================================================

            ViewBag.BookingId = bookingId;
            ViewBag.TicketCode = ticketCode;
            ViewBag.Customer = customer;
            ViewBag.Bus = bus;
            ViewBag.Route = route;

            ViewBag.FromDate =
                fromDate?.ToString("yyyy-MM-dd");

            ViewBag.ToDate =
                toDate?.ToString("yyyy-MM-dd");

            ViewBag.PaymentStatus =
                paymentStatus ?? "All";


            return View(bookings);
        }


        // =========================================================
        // PRINT REPORT
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Print(
            string? bookingId,
            string? ticketCode,
            string? customer,
            string? bus,
            string? route,
            DateTime? fromDate,
            DateTime? toDate,
            string? paymentStatus)
        {
            var bookings = await GetFilteredBookings(
                bookingId,
                ticketCode,
                customer,
                bus,
                route,
                fromDate,
                toDate,
                paymentStatus);

            return View(bookings);
        }


        // =========================================================
        // EXPORT CSV
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> ExportCsv(
            string? bookingId,
            string? ticketCode,
            string? customer,
            string? bus,
            string? route,
            DateTime? fromDate,
            DateTime? toDate,
            string? paymentStatus)
        {
            var bookings = await GetFilteredBookings(
                bookingId,
                ticketCode,
                customer,
                bus,
                route,
                fromDate,
                toDate,
                paymentStatus);


            var csv = new StringBuilder();


            // -----------------------------------------------------
            // CSV HEADER
            // -----------------------------------------------------

            csv.AppendLine(
                "Booking ID,Ticket Code,Customer Email,Bus," +
                "Registration,Route,Seat,Booking Date," +
                "Amount,Booking Status,Payment Status," +
                "Cancellation Fee,Refund Amount");


            // -----------------------------------------------------
            // CSV DATA
            // -----------------------------------------------------

            foreach (var booking in bookings)
            {
                var ticketCodeValue =
                    booking.Ticket?.TicketCode ?? "";

                var customerEmail =
                    booking.User?.Email ?? "";

                var companyName =
                    booking.Schedule?.Vehicle?.CompanyName ?? "";

                var regNumber =
                    booking.Schedule?.Vehicle?.RegNumber ?? "";

                var routeName =
                    booking.Schedule?.Route != null
                        ? $"{booking.Schedule.Route.OriginLocation} -> " +
                          $"{booking.Schedule.Route.DestinationLocation}"
                        : "";

                var seatNumber =
                    booking.Seat?.SeatNumber ?? "";

                var bookingDate =
                    booking.BookingDate
                        .ToString("yyyy-MM-dd HH:mm");

                var amount =
                    booking.TotalAmount
                        .ToString("0.00");

                var bookingStatus =
                    booking.Status ?? "";

                var paymentStatusValue =
                    booking.Payment?.Status ?? "";

                var cancellationFee =
                    booking.Payment?.CancellationFee
                        .ToString("0.00") ?? "0.00";

                var refundAmount =
                    booking.Payment?.RefundAmount
                        .ToString("0.00") ?? "0.00";


                csv.AppendLine(
                    $"{Csv(ticketCodeValue)},"
                    + $"{Csv(ticketCodeValue)},"
                    + $"{Csv(customerEmail)},"
                    + $"{Csv(companyName)},"
                    + $"{Csv(regNumber)},"
                    + $"{Csv(routeName)},"
                    + $"{Csv(seatNumber)},"
                    + $"{Csv(bookingDate)},"
                    + $"{amount},"
                    + $"{Csv(bookingStatus)},"
                    + $"{Csv(paymentStatusValue)},"
                    + $"{cancellationFee},"
                    + $"{refundAmount}"
                );
            }


            var bytes =
                Encoding.UTF8.GetPreamble()
                .Concat(
                    Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();


            var fileName =
                $"BusGo_Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";


            return File(
                bytes,
                "text/csv",
                fileName);
        }


        // =========================================================
        // FILTERED BOOKINGS
        // =========================================================

        private async Task<List<Models.NewFolder.Booking>>
            GetFilteredBookings(
                string? bookingId,
                string? ticketCode,
                string? customer,
                string? bus,
                string? route,
                DateTime? fromDate,
                DateTime? toDate,
                string? paymentStatus)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)
                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Vehicle)
                .Include(b => b.Seat)
                .Include(b => b.Payment)
                .Include(b => b.Ticket)
                .AsQueryable();


            if (!string.IsNullOrWhiteSpace(bookingId))
            {
                if (int.TryParse(bookingId, out int id))
                {
                    query = query.Where(b =>
                        b.BookingId == id);
                }
            }


            if (!string.IsNullOrWhiteSpace(ticketCode))
            {
                ticketCode = ticketCode.Trim();

                query = query.Where(b =>
                    b.Ticket != null &&
                    b.Ticket.TicketCode != null &&
                    b.Ticket.TicketCode.Contains(ticketCode));
            }


            if (!string.IsNullOrWhiteSpace(customer))
            {
                customer = customer.Trim();

                query = query.Where(b =>
                    b.User != null &&
                    (
                        (b.User.UserName != null &&
                         b.User.UserName.Contains(customer))

                        ||

                        (b.User.Email != null &&
                         b.User.Email.Contains(customer))
                    ));
            }


            if (!string.IsNullOrWhiteSpace(bus))
            {
                bus = bus.Trim();

                query = query.Where(b =>
                    b.Schedule != null &&
                    b.Schedule.Vehicle != null &&
                    (
                        (b.Schedule.Vehicle.CompanyName != null &&
                         b.Schedule.Vehicle.CompanyName.Contains(bus))

                        ||

                        (b.Schedule.Vehicle.RegNumber != null &&
                         b.Schedule.Vehicle.RegNumber.Contains(bus))
                    ));
            }


            if (!string.IsNullOrWhiteSpace(route))
            {
                route = route.Trim();

                query = query.Where(b =>
                    b.Schedule != null &&
                    b.Schedule.Route != null &&
                    (
                        (b.Schedule.Route.OriginLocation != null &&
                         b.Schedule.Route.OriginLocation.Contains(route))

                        ||

                        (b.Schedule.Route.DestinationLocation != null &&
                         b.Schedule.Route.DestinationLocation.Contains(route))
                    ));
            }


            if (fromDate.HasValue)
            {
                var startDate =
                    fromDate.Value.Date;

                query = query.Where(b =>
                    b.BookingDate >= startDate);
            }


            if (toDate.HasValue)
            {
                var endDate =
                    toDate.Value.Date.AddDays(1);

                query = query.Where(b =>
                    b.BookingDate < endDate);
            }


            if (!string.IsNullOrWhiteSpace(paymentStatus) &&
                paymentStatus != "All")
            {
                paymentStatus = paymentStatus.Trim();

                query = query.Where(b =>
                    b.Payment != null &&
                    b.Payment.Status == paymentStatus);
            }


            return await query
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }


        // =========================================================
        // CSV ESCAPE
        // =========================================================

        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            value = value.Replace(
                "\"",
                "\"\"");

            return $"\"{value}\"";
        }
    }
}