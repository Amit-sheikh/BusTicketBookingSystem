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
    public class PaymentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SSLCommerzService _sslCommerzService;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;

        public PaymentsController(
            ApplicationDbContext context,
            SSLCommerzService sslCommerzService,
            IConfiguration configuration,
            EmailService emailService)
        {
            _context = context;
            _sslCommerzService = sslCommerzService;
            _configuration = configuration;
            _emailService = emailService;
        }


        // =========================================================
        // PAYMENT PAGE
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Create(
            int? bookingId,
            string? bookingIds)
        {
            var ids = ParseBookingIds(bookingIds, bookingId);

            if (ids.Count == 0)
                return NotFound();

            var bookings = await GetOwnedBookings(ids);

            if (bookings.Count == 0 || bookings.Count != ids.Count)
                return NotFound();

            // Cancelled booking check
            if (bookings.Any(b => b.Status == "Cancelled"))
            {
                TempData["Error"] =
                    "One or more selected bookings have been cancelled.";

                return RedirectToAction(
                    "MyBookings",
                    "Bookings");
            }

            // Already confirmed
            if (bookings.All(b => b.Status == "Confirmed"))
            {
                return RedirectToAction(
                    nameof(Confirmation),
                    new
                    {
                        bookingId = bookings[0].BookingId
                    });
            }

            return View(ToViewModel(bookings));
        }


        // =========================================================
        // START SSLCommerz PAYMENT
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PaymentCheckoutViewModel model)
        {
            var ids = ParseBookingIds(
                model.BookingIds,
                model.BookingId);

            if (ids.Count == 0)
                return NotFound();

            var bookings = await GetOwnedBookings(ids);

            if (bookings.Count == 0 ||
                bookings.Count != ids.Count)
            {
                return NotFound();
            }

            // ---------------------------------------------
            // Cancelled booking check
            // ---------------------------------------------
            if (bookings.Any(b => b.Status == "Cancelled"))
            {
                TempData["Error"] =
                    "One or more selected bookings have been cancelled.";

                return RedirectToAction(
                    "MyBookings",
                    "Bookings");
            }

            // ---------------------------------------------
            // Validate payment method
            // ---------------------------------------------
            if (!ModelState.IsValid)
            {
                return View(
                    ToViewModel(
                        bookings,
                        model.Method));
            }

            var allowedMethods = new[]
            {
                "bKash",
                "Nagad",
                "Card",
                "Cash"
            };

            if (!allowedMethods.Contains(model.Method))
            {
                ModelState.AddModelError(
                    nameof(model.Method),
                    "Please choose a valid payment method.");

                return View(
                    ToViewModel(
                        bookings,
                        model.Method));
            }

            // ---------------------------------------------
            // Check amount
            // ---------------------------------------------
            var totalAmount =
                bookings.Sum(b => b.TotalAmount);

            if (totalAmount < 10)
            {
                TempData["Error"] =
                    "Minimum SSLCommerz payment amount is ৳10.";

                return RedirectToAction(
                    "MyBookings",
                    "Bookings");
            }

            // SSLCommerz sandbox maximum
            if (totalAmount > 500000)
            {
                TempData["Error"] =
                    "Payment amount exceeds the SSLCommerz limit.";

                return RedirectToAction(
                    "MyBookings",
                    "Bookings");
            }


            // =================================================
            // Generate ONE transaction ID for all tickets
            // =================================================
            var transactionId =
                $"BG{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";

            // Maximum 30 characters
            if (transactionId.Length > 30)
            {
                transactionId =
                    transactionId[..30];
            }


            // =================================================
            // Create / update pending Payment records
            // =================================================
            foreach (var booking in bookings)
            {
                var payment =
                    await _context.Payments
                        .FirstOrDefaultAsync(
                            p => p.BookingId == booking.BookingId);

                if (payment == null)
                {
                    payment = new Payment
                    {
                        BookingId = booking.BookingId
                    };

                    _context.Payments.Add(payment);
                }

                payment.Amount =
                    booking.TotalAmount;

                payment.Method =
                    model.Method;

                payment.Status =
                    "Pending";

                payment.TransactionId =
                    transactionId;

                payment.PaymentDate =
                    DateTime.Now;
            }

            await _context.SaveChangesAsync();


            // =================================================
            // Customer information
            // =================================================
            var customerName =
                User.Identity?.Name ??
                "BusGo Customer";

            var customerEmail =
                User.FindFirstValue(
                    ClaimTypes.Email)
                ?? "customer@busgo.com";

            var customerPhone =
                User.FindFirstValue(
                    ClaimTypes.MobilePhone)
                ?? "01700000000";


            // =================================================
            // Callback URLs
            // =================================================
            var baseUrl =
                _configuration[
                    "SSLCommerz:PublicBaseUrl"]
                ?.TrimEnd('/');

            // Fallback only if PublicBaseUrl is missing
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl =
                    $"{Request.Scheme}://{Request.Host}";
            }

            var successUrl =
                $"{baseUrl}/Payments/Success";

            var failUrl =
                $"{baseUrl}/Payments/Fail";

            var cancelUrl =
                $"{baseUrl}/Payments/Cancel";

            var ipnUrl =
                $"{baseUrl}/Payments/IPN";


            // =================================================
            // Create SSLCommerz Session
            // =================================================
            var gatewayUrl =
                await _sslCommerzService.CreatePaymentSession(
                    totalAmount,
                    transactionId,
                    customerName,
                    customerEmail,
                    customerPhone,
                    successUrl,
                    failUrl,
                    cancelUrl,
                    ipnUrl);


            // =================================================
            // Gateway failed
            // =================================================
            if (string.IsNullOrWhiteSpace(gatewayUrl))
            {
                foreach (var booking in bookings)
                {
                    var payment =
                        await _context.Payments
                            .FirstOrDefaultAsync(
                                p => p.BookingId ==
                                     booking.BookingId);

                    if (payment != null)
                    {
                        payment.Status =
                            "Failed";
                    }

                    // Release booking
                    booking.Status =
                        "Cancelled";
                }

                await _context.SaveChangesAsync();

                TempData["Error"] =
                    "SSLCommerz could not start the payment session. " +
                    "The pending booking has been released. Please try again.";

                return RedirectToAction(
                    "MyBookings",
                    "Bookings");
            }


            // =================================================
            // Redirect customer to SSLCommerz
            // =================================================
            return Redirect(gatewayUrl);
        }


        // =========================================================
        // SSLCommerz SUCCESS CALLBACK
        // =========================================================
        [AllowAnonymous]
        [AcceptVerbs("GET", "POST")]
        public async Task<IActionResult> Success(
            string? tran_id,
            string? val_id,
            string? status,
            string? amount,
            string? currency)
        {
            return await ProcessGatewayResponse(
                tran_id,
                val_id,
                status,
                amount,
                currency,
                "Success");
        }


        // =========================================================
        // SSLCommerz FAIL CALLBACK
        // =========================================================
        [AllowAnonymous]
        [AcceptVerbs("GET", "POST")]
        public async Task<IActionResult> Fail(
            string? tran_id,
            string? val_id,
            string? status,
            string? amount,
            string? currency)
        {
            await MarkTransactionFailed(tran_id);

            return RedirectToAction(
                nameof(PaymentFailed));
        }


        // =========================================================
        // SSLCommerz CANCEL CALLBACK
        // =========================================================
        [AllowAnonymous]
        [AcceptVerbs("GET", "POST")]
        public async Task<IActionResult> Cancel(
            string? tran_id,
            string? val_id,
            string? status,
            string? amount,
            string? currency)
        {
            await MarkTransactionCancelled(tran_id);

            return RedirectToAction(
                nameof(PaymentCancelled));
        }


        // =========================================================
        // SSLCommerz IPN
        // =========================================================
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> IPN(
            string? tran_id,
            string? val_id,
            string? status,
            string? amount,
            string? currency)
        {
            if (string.IsNullOrWhiteSpace(tran_id))
                return BadRequest();

            var result =
                await ProcessGatewayResponse(
                    tran_id,
                    val_id,
                    status,
                    amount,
                    currency,
                    "IPN");

            return result;
        }


        // =========================================================
        // PROCESS SUCCESS / IPN
        // =========================================================
        private async Task<IActionResult> ProcessGatewayResponse(
            string? tranId,
            string? validationId,
            string? gatewayStatus,
            string? gatewayAmount,
            string? gatewayCurrency,
            string source)
        {
            // ---------------------------------------------
            // Transaction ID check
            // ---------------------------------------------
            if (string.IsNullOrWhiteSpace(tranId))
            {
                return BadRequest(
                    "Transaction ID is missing.");
            }


            // ---------------------------------------------
            // Find all payments belonging to transaction
            // ---------------------------------------------
            var payments =
                await _context.Payments
                    .Include(p => p.Booking)
                    .Where(p =>
                        p.TransactionId == tranId)
                    .ToListAsync();

            if (payments.Count == 0)
            {
                return BadRequest(
                    "Transaction not found.");
            }


            // ---------------------------------------------
            // Already paid?
            // ---------------------------------------------
            if (payments.All(p => p.Status == "Paid"))
            {
                // IPN must simply acknowledge
                if (source == "IPN")
                {
                    return Ok(
                        "IPN already processed");
                }

                var firstBookingId =
                    payments
                        .Select(p => p.BookingId)
                        .First();

                var confirmationBooking =
                    await GetBookingForConfirmation(
                        firstBookingId);

                if (confirmationBooking == null)
                {
                    return NotFound(
                        "Booking not found.");
                }

                return View(
                    "Confirmation",
                    confirmationBooking);
            }


            // ---------------------------------------------
            // Validate gateway status
            // ---------------------------------------------
            if (!string.IsNullOrWhiteSpace(gatewayStatus) &&
                gatewayStatus.Equals(
                    "FAILED",
                    StringComparison.OrdinalIgnoreCase))
            {
                await MarkTransactionFailed(
                    tranId);

                if (source == "IPN")
                {
                    return Ok(
                        "IPN failed transaction processed");
                }

                return RedirectToAction(
                    nameof(PaymentFailed));
            }


            // ---------------------------------------------
            // Calculate expected amount from DB
            // ---------------------------------------------
            var expectedAmount =
                payments.Sum(
                    p => p.Amount);


            // ---------------------------------------------
            // Validate gateway amount
            // ---------------------------------------------
            if (!string.IsNullOrWhiteSpace(gatewayAmount) &&
                decimal.TryParse(
                    gatewayAmount,
                    out var receivedAmount))
            {
                if (Math.Abs(
                        receivedAmount -
                        expectedAmount) > 0.01m)
                {
                    return BadRequest(
                        "Payment amount verification failed.");
                }
            }


            // ---------------------------------------------
            // Validate currency
            // ---------------------------------------------
            if (!string.IsNullOrWhiteSpace(gatewayCurrency) &&
                !gatewayCurrency.Equals(
                    "BDT",
                    StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "Payment currency verification failed.");
            }


            // =================================================
            // Validate transaction with SSLCommerz
            // =================================================
            var validationResult =
                await ValidateTransaction(
                    validationId,
                    tranId);

            if (!validationResult)
            {
                return BadRequest(
                    "SSLCommerz transaction validation failed.");
            }


            // =================================================
            // Confirm all bookings
            // =================================================
            foreach (var payment in payments)
            {
                payment.Status =
                    "Paid";

                payment.PaymentDate =
                    DateTime.Now;

                if (payment.Booking != null)
                {
                    payment.Booking.Status =
                        "Confirmed";
                }
            }

            await _context.SaveChangesAsync();


            // =================================================
            // Generate tickets
            // =================================================
            await CreateTickets(
                payments
                    .Select(p => p.BookingId)
                    .ToList());


            // =================================================
            // SEND BOOKING CONFIRMATION EMAIL
            // =================================================
            //
            // Email is sent only from the browser SUCCESS
            // callback, not from IPN, to avoid duplicate emails.
            //
            if (source == "Success")
            {
                try
                {
                    var emailBookings =
                        await _context.Bookings
                            .Include(b => b.Schedule)
                                .ThenInclude(s => s!.Route)
                            .Include(b => b.Schedule)
                                .ThenInclude(s => s!.Vehicle)
                            .Include(b => b.Seat)
                            .Include(b => b.Ticket)
                            .Include(b => b.User)
                            .Where(b =>
                                payments
                                    .Select(p => p.BookingId)
                                    .Contains(b.BookingId))
                            .ToListAsync();

                    foreach (var booking in emailBookings)
                    {
                        var recipientEmail =
                            booking.User?.Email;

                        if (string.IsNullOrWhiteSpace(
                            recipientEmail))
                        {
                            continue;
                        }

                        await _emailService
                            .SendBookingConfirmationAsync(
                                recipientEmail,

                                booking.User?.FullName
                                    ?? "BusGo Customer",

                                booking.Schedule?
                                    .Vehicle?
                                    .CompanyName
                                    ?? "Bus",

                                $"{booking.Schedule?.Route?.OriginDistrict ?? "From"} → " +
                                $"{booking.Schedule?.Route?.DestinationDistrict ?? "To"}",

                                booking.Seat?
                                    .SeatNumber
                                    ?? "N/A",

                                booking.TotalAmount,

                                booking.Ticket?
                                    .TicketCode
                                    ?? "N/A",

                                booking.Schedule?
                                    .DepartureTime
                                    ?? booking.BookingDate
                            );
                    }
                }
                catch (Exception ex)
                {
                    // Email failure must NOT cancel
                    // a successful payment.
                    Console.WriteLine(
                        $"Booking confirmation email failed: {ex.Message}"
                    );
                }
            }


            // =================================================
            // IPN response
            // =================================================
            if (source == "IPN")
            {
                return Ok(
                    "IPN received");
            }


            // =================================================
            // Browser SUCCESS callback
            // =================================================
            var bookingId =
                payments
                    .Select(p => p.BookingId)
                    .First();

            var confirmation =
                await GetBookingForConfirmation(
                    bookingId);

            if (confirmation == null)
            {
                return NotFound(
                    "Booking not found.");
            }

            TempData["Success"] =
                $"Payment successful. " +
                $"{payments.Count} ticket(s) confirmed.";

            // IMPORTANT:
            // Do NOT RedirectToAction(Confirmation)
            // because Confirmation requires authorization.
            //
            // Directly return the confirmation view.
            return View(
                "Confirmation",
                confirmation);
        }


        // =========================================================
        // GET BOOKING FOR CONFIRMATION
        // =========================================================
        private async Task<Booking?> GetBookingForConfirmation(
            int bookingId)
        {
            return await _context.Bookings
                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Route)

                .Include(b => b.Schedule)
                    .ThenInclude(s => s!.Vehicle)

                .Include(b => b.Seat)

                .Include(b => b.Payment)

                .Include(b => b.Ticket)

                .FirstOrDefaultAsync(
                    b => b.BookingId == bookingId);
        }


        // =========================================================
        // SSLCommerz ORDER VALIDATION
        // =========================================================
        private async Task<bool> ValidateTransaction(
            string? validationId,
            string transactionId)
        {
            if (string.IsNullOrWhiteSpace(validationId))
                return false;

            var storeId =
                _configuration[
                    "SSLCommerz:StoreId"];

            var storePassword =
                _configuration[
                    "SSLCommerz:StorePassword"];

            if (string.IsNullOrWhiteSpace(storeId) ||
                string.IsNullOrWhiteSpace(storePassword))
            {
                return false;
            }


            var url =
                "https://sandbox.sslcommerz.com/" +
                "validator/api/validationserverAPI.php";


            var query =
                $"?val_id={Uri.EscapeDataString(validationId)}" +
                $"&store_id={Uri.EscapeDataString(storeId)}" +
                $"&store_passwd={Uri.EscapeDataString(storePassword)}" +
                $"&format=json";


            try
            {
                using var client =
                    new HttpClient();

                client.Timeout =
                    TimeSpan.FromSeconds(30);

                var response =
                    await client.GetAsync(
                        url + query);

                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                var responseText =
                    await response.Content
                        .ReadAsStringAsync();

                if (string.IsNullOrWhiteSpace(
                    responseText))
                {
                    return false;
                }


                using var json =
                    System.Text.Json.JsonDocument
                        .Parse(responseText);

                var root =
                    json.RootElement;


                // ---------------------------------------------
                // Check validation status
                // ---------------------------------------------
                if (!root.TryGetProperty(
                        "status",
                        out var statusElement))
                {
                    return false;
                }

                var validationStatus =
                    statusElement.GetString();

                if (!string.Equals(
                        validationStatus,
                        "VALID",
                        StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(
                        validationStatus,
                        "VALIDATED",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }


                // ---------------------------------------------
                // Verify transaction ID
                // ---------------------------------------------
                if (root.TryGetProperty(
                        "tran_id",
                        out var tranElement))
                {
                    var returnedTranId =
                        tranElement.GetString();

                    if (!string.Equals(
                            returnedTranId,
                            transactionId,
                            StringComparison.Ordinal))
                    {
                        return false;
                    }
                }
                else
                {
                    return false;
                }


                // ---------------------------------------------
                // Verify validation ID
                // ---------------------------------------------
                if (root.TryGetProperty(
                        "val_id",
                        out var returnedValIdElement))
                {
                    var returnedValId =
                        returnedValIdElement.GetString();

                    if (!string.Equals(
                            returnedValId,
                            validationId,
                            StringComparison.Ordinal))
                    {
                        return false;
                    }
                }


                // ---------------------------------------------
                // Verify currency
                // ---------------------------------------------
                if (root.TryGetProperty(
                        "currency_type",
                        out var currencyElement))
                {
                    var returnedCurrency =
                        currencyElement.GetString();

                    if (!string.IsNullOrWhiteSpace(
                            returnedCurrency) &&
                        !returnedCurrency.Equals(
                            "BDT",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }


                return true;
            }
            catch
            {
                return false;
            }
        }


        // =========================================================
        // CREATE TICKETS
        // =========================================================
        private async Task CreateTickets(
            List<int> bookingIds)
        {
            foreach (var bookingId in bookingIds)
            {
                var ticket =
                    await _context.Tickets
                        .FirstOrDefaultAsync(
                            t => t.BookingId ==
                                 bookingId);

                if (ticket == null)
                {
                    ticket = new Ticket
                    {
                        BookingId =
                            bookingId,

                        TicketCode =
                            $"BT-{DateTime.Now:yyyyMMdd}-{bookingId:D5}",

                        IssueDate =
                            DateTime.Now
                    };

                    _context.Tickets.Add(ticket);
                }
            }

            await _context.SaveChangesAsync();
        }


        // =========================================================
        // MARK FAILED
        // =========================================================
        private async Task MarkTransactionFailed(
            string? transactionId)
        {
            if (string.IsNullOrWhiteSpace(
                transactionId))
            {
                return;
            }

            var payments =
                await _context.Payments
                    .Include(p => p.Booking)
                    .Where(p =>
                        p.TransactionId ==
                        transactionId)
                    .ToListAsync();

            foreach (var payment in payments)
            {
                if (payment.Status != "Paid")
                {
                    payment.Status =
                        "Failed";

                    if (payment.Booking != null)
                    {
                        payment.Booking.Status =
                            "Cancelled";
                    }
                }
            }

            await _context.SaveChangesAsync();
        }


        // =========================================================
        // MARK CANCELLED
        // =========================================================
        private async Task MarkTransactionCancelled(
            string? transactionId)
        {
            if (string.IsNullOrWhiteSpace(
                transactionId))
            {
                return;
            }

            var payments =
                await _context.Payments
                    .Include(p => p.Booking)
                    .Where(p =>
                        p.TransactionId ==
                        transactionId)
                    .ToListAsync();

            foreach (var payment in payments)
            {
                if (payment.Status != "Paid")
                {
                    payment.Status =
                        "Cancelled";

                    if (payment.Booking != null)
                    {
                        payment.Booking.Status =
                            "Cancelled";
                    }
                }
            }

            await _context.SaveChangesAsync();
        }


        // =========================================================
        // PAYMENT FAILED PAGE
        // =========================================================
        [AllowAnonymous]
        [HttpGet]
        public IActionResult PaymentFailed()
        {
            return View();
        }


        // =========================================================
        // PAYMENT CANCELLED PAGE
        // =========================================================
        [AllowAnonymous]
        [HttpGet]
        public IActionResult PaymentCancelled()
        {
            return View();
        }


        // =========================================================
        // CONFIRMATION
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Confirmation(
            int bookingId)
        {
            var booking =
                await GetOwnedBooking(
                    bookingId);

            if (booking == null)
                return NotFound();

            return View(booking);
        }


        // =========================================================
        // GET OWNED BOOKINGS
        // =========================================================
        private async Task<List<Booking>>
            GetOwnedBookings(
                List<int> bookingIds)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return new List<Booking>();
            }

            var bookings =
                await _context.Bookings
                    .Where(b =>
                        b.UserId == userId &&
                        bookingIds.Contains(
                            b.BookingId))

                    .Include(b =>
                        b.Schedule)
                        .ThenInclude(s =>
                            s!.Route)

                    .Include(b =>
                        b.Schedule)
                        .ThenInclude(s =>
                            s!.Vehicle)

                    .Include(b =>
                        b.Seat)

                    .Include(b =>
                        b.Payment)

                    .Include(b =>
                        b.Ticket)

                    .ToListAsync();


            return bookingIds
                .Select(id =>
                    bookings.FirstOrDefault(
                        b => b.BookingId == id))

                .Where(b =>
                    b != null)

                .Cast<Booking>()

                .ToList();
        }


        // =========================================================
        // GET ONE OWNED BOOKING
        // =========================================================
        private async Task<Booking?>
            GetOwnedBooking(
                int bookingId)
        {
            var bookings =
                await GetOwnedBookings(
                    new List<int>
                    {
                        bookingId
                    });

            return bookings.FirstOrDefault();
        }


        // =========================================================
        // PARSE BOOKING IDS
        // =========================================================
        private static List<int>
            ParseBookingIds(
                string? bookingIds,
                int? bookingId)
        {
            var ids =
                new List<int>();

            if (!string.IsNullOrWhiteSpace(
                bookingIds))
            {
                ids.AddRange(
                    bookingIds
                        .Split(
                            ',',
                            StringSplitOptions
                                .RemoveEmptyEntries)

                        .Select(x =>
                            int.TryParse(
                                x,
                                out var id)
                                ? id
                                : 0)

                        .Where(id =>
                            id > 0));
            }


            if (ids.Count == 0 &&
                bookingId.HasValue &&
                bookingId.Value > 0)
            {
                ids.Add(
                    bookingId.Value);
            }


            return ids
                .Distinct()
                .ToList();
        }


        // =========================================================
        // PAYMENT VIEW MODEL
        // =========================================================
        private static PaymentCheckoutViewModel
            ToViewModel(
                List<Booking> bookings,
                string? method = null)
        {
            var first =
                bookings[0];

            var seatNumbers =
                bookings
                    .Select(b =>
                        b.Seat?.SeatNumber
                        ?? "N/A")
                    .ToList();


            return new PaymentCheckoutViewModel
            {
                BookingId =
                    first.BookingId,

                BookingIds =
                    string.Join(
                        ",",
                        bookings.Select(
                            b => b.BookingId)),

                BusName =
                    first.Schedule?
                        .Vehicle?
                        .CompanyName
                        ?? "Bus",

                RouteName =
                    $"{first.Schedule?.Route?.OriginDistrict ?? "From"} → " +
                    $"{first.Schedule?.Route?.DestinationDistrict ?? "To"}",

                SeatNumber =
                    seatNumbers
                        .FirstOrDefault()
                        ?? "N/A",

                SeatNumbers =
                    seatNumbers,

                TicketCount =
                    bookings.Count,

                DepartureTime =
                    first.Schedule?
                        .DepartureTime
                        ?? first.BookingDate,

                Amount =
                    bookings.Sum(
                        b => b.TotalAmount),

                Method =
                    string.IsNullOrWhiteSpace(
                        method)
                        ? "bKash"
                        : method
            };
        }
    }
}