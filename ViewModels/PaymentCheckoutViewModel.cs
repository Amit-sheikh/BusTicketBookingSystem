using System.ComponentModel.DataAnnotations;

namespace BusTicketBookingSystem.ViewModels
{
    public class PaymentCheckoutViewModel
    {
        public int BookingId { get; set; }
        public string BookingIds { get; set; } = string.Empty;
        public string BusName { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public string SeatNumber { get; set; } = string.Empty;
        public List<string> SeatNumbers { get; set; } = new();
        public int TicketCount { get; set; } = 1;
        public DateTime DepartureTime { get; set; }
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Please choose a payment method.")]
        public string Method { get; set; } = "bKash";
    }
}
