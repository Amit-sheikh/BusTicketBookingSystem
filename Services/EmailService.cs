using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace BusTicketBookingSystem.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // =========================================================
        // 1. BOOKING CONFIRMATION EMAIL
        // =========================================================
        public async Task SendBookingConfirmationAsync(
            string recipientEmail,
            string passengerName,
            string busName,
            string routeName,
            string seatNumber,
            decimal amount,
            string ticketCode,
            DateTime departureTime)
        {
            var smtpServer = _configuration["EmailSettings:SmtpServer"];

            var port = int.Parse(
                _configuration["EmailSettings:Port"] ?? "587"
            );

            var senderName =
                _configuration["EmailSettings:SenderName"] ?? "BusGo";

            var senderEmail =
                _configuration["EmailSettings:SenderEmail"];

            var password =
                _configuration["EmailSettings:Password"];

            if (string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Email settings are not configured correctly."
                );
            }

            using var message = new MailMessage();

            message.From = new MailAddress(
                senderEmail,
                senderName
            );

            message.To.Add(recipientEmail);

            message.Subject =
                $"BusGo Ticket Confirmation - {ticketCode}";

            message.IsBodyHtml = true;

            message.Body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
</head>

<body style='font-family:Arial,sans-serif;background:#f5f7fb;padding:30px;'>

    <div style='max-width:650px;margin:auto;background:white;
                border-radius:12px;padding:30px;
                box-shadow:0 4px 15px rgba(0,0,0,.08);'>

        <h1 style='color:#1266f1;margin-bottom:5px;'>
            🚌 BusGo
        </h1>

        <h2 style='color:#172b4d;'>
            Ticket Booking Confirmed!
        </h2>

        <p>
            Hello <strong>{WebUtility.HtmlEncode(passengerName)}</strong>,
        </p>

        <p>
            Your bus ticket has been successfully booked and confirmed.
        </p>

        <hr>

        <h3>Trip Details</h3>

        <table style='width:100%;border-collapse:collapse;'>

            <tr>
                <td style='padding:8px 0;'>Bus</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {WebUtility.HtmlEncode(busName)}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Route</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {WebUtility.HtmlEncode(routeName)}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Seat</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {WebUtility.HtmlEncode(seatNumber)}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Departure</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {departureTime:dd MMM yyyy, hh:mm tt}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Amount Paid</td>
                <td style='padding:8px 0;'>
                    <strong>৳ {amount:N2}</strong>
                </td>
            </tr>

        </table>

        <hr>

        <div style='background:#eef5ff;padding:15px;
                    border-radius:8px;text-align:center;'>

            <p style='margin:0;color:#666;'>
                Ticket Code
            </p>

            <h2 style='color:#1266f1;margin:5px 0;'>
                {WebUtility.HtmlEncode(ticketCode)}
            </h2>

        </div>

        <p style='margin-top:25px;'>
            Please keep this email for your journey.
        </p>

        <p style='color:#777;font-size:13px;'>
            This is an automated email from BusGo.
            Please do not reply to this email.
        </p>

    </div>

</body>
</html>
";

            using var smtp = new SmtpClient(
                smtpServer,
                port
            );

            smtp.EnableSsl = true;

            smtp.Credentials = new NetworkCredential(
                senderEmail,
                password
            );

            await smtp.SendMailAsync(message);
        }


        // =========================================================
        // 2. CANCELLATION CONFIRMATION EMAIL
        // =========================================================
        public async Task SendCancellationConfirmationAsync(
            string recipientEmail,
            string passengerName,
            string busName,
            string routeName,
            string seatNumber,
            decimal originalAmount,
            decimal cancellationFee,
            decimal refundAmount,
            string ticketCode,
            DateTime cancellationDate)
        {
            var smtpServer = _configuration["EmailSettings:SmtpServer"];

            var port = int.Parse(
                _configuration["EmailSettings:Port"] ?? "587"
            );

            var senderName =
                _configuration["EmailSettings:SenderName"] ?? "BusGo";

            var senderEmail =
                _configuration["EmailSettings:SenderEmail"];

            var password =
                _configuration["EmailSettings:Password"];

            if (string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Email settings are not configured correctly."
                );
            }

            using var message = new MailMessage();

            message.From = new MailAddress(
                senderEmail,
                senderName
            );

            message.To.Add(recipientEmail);

            message.Subject =
                $"BusGo Cancellation Confirmation - {ticketCode}";

            message.IsBodyHtml = true;

            message.Body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
</head>

<body style='font-family:Arial,sans-serif;background:#f5f7fb;padding:30px;'>

    <div style='max-width:650px;margin:auto;background:white;
                border-radius:12px;padding:30px;
                box-shadow:0 4px 15px rgba(0,0,0,.08);'>

        <h1 style='color:#1266f1;margin-bottom:5px;'>
            🚌 BusGo
        </h1>

        <h2 style='color:#d9534f;'>
            Ticket Cancellation Confirmed
        </h2>

        <p>
            Hello <strong>
                {WebUtility.HtmlEncode(passengerName)}
            </strong>,
        </p>

        <p>
            Your bus ticket has been successfully cancelled.
        </p>

        <hr>

        <h3>Trip Details</h3>

        <table style='width:100%;border-collapse:collapse;'>

            <tr>
                <td style='padding:8px 0;'>Bus</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {WebUtility.HtmlEncode(busName)}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Route</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {WebUtility.HtmlEncode(routeName)}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Seat</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {WebUtility.HtmlEncode(seatNumber)}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Ticket Code</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {WebUtility.HtmlEncode(ticketCode)}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>Cancellation Date</td>
                <td style='padding:8px 0;'>
                    <strong>
                        {cancellationDate:dd MMM yyyy, hh:mm tt}
                    </strong>
                </td>
            </tr>

        </table>

        <hr>

        <h3>Cancellation & Refund Details</h3>

        <table style='width:100%;border-collapse:collapse;'>

            <tr>
                <td style='padding:8px 0;'>
                    Original Amount
                </td>

                <td style='padding:8px 0;'>
                    <strong>
                        ৳ {originalAmount:N2}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>
                    Cancellation Fee
                </td>

                <td style='padding:8px 0;'>
                    <strong>
                        ৳ {cancellationFee:N2}
                    </strong>
                </td>
            </tr>

            <tr>
                <td style='padding:8px 0;'>
                    Refund Amount
                </td>

                <td style='padding:8px 0;'>
                    <strong>
                        ৳ {refundAmount:N2}
                    </strong>
                </td>
            </tr>

        </table>

        <div style='background:#eef5ff;
                    padding:20px;
                    border-radius:8px;
                    text-align:center;
                    margin-top:25px;'>

            <p style='margin:0;color:#666;'>
                Refund Amount
            </p>

            <h2 style='color:#1266f1;margin:8px 0;'>
                ৳ {refundAmount:N2}
            </h2>

        </div>

        <p style='margin-top:25px;'>
            Your cancellation has been recorded successfully.
        </p>

        <p>
            Thank you for using <strong>BusGo</strong>.
        </p>

        <p style='color:#777;font-size:13px;'>
            This is an automated email from BusGo.
            Please do not reply to this email.
        </p>

    </div>

</body>
</html>
";

            using var smtp = new SmtpClient(
                smtpServer,
                port
            );

            smtp.EnableSsl = true;

            smtp.Credentials = new NetworkCredential(
                senderEmail,
                password
            );

            await smtp.SendMailAsync(message);
        }
    }
}