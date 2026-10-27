using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace BusTicketBookingSystem.ViewModels
{
    public class PaymentCreateViewModel
    {
        [Required(ErrorMessage = "Please select a booking.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid booking.")]
        public int BookingId { get; set; }

        [Required(ErrorMessage = "Amount is required.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0.")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Please select a payment method.")]
        [StringLength(50)]
        public string Method { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select payment status.")]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public List<SelectListItem> Bookings { get; set; }
            = new List<SelectListItem>();
    }
}
