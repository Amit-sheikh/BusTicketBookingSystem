using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace BusTicketBookingSystem.ViewModels
{
    public class PaymentEditViewModel
    {
        public int PaymentId { get; set; }

        [Required(ErrorMessage = "Please select a booking.")]
        [Display(Name = "Select Booking")]
        public int BookingId { get; set; }

        [Required(ErrorMessage = "Payment amount is required.")]
        [Range(1, double.MaxValue, ErrorMessage = "Amount must be greater than 0.")]
        [Display(Name = "Payment Amount (BDT)")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Please select a payment method.")]
        [Display(Name = "Payment Method")]
        public string Method { get; set; } = "Cash";

        [Required(ErrorMessage = "Please select a payment status.")]
        [Display(Name = "Payment Status")]
        public string Status { get; set; } = "Pending";

        public List<SelectListItem> Bookings { get; set; }
            = new List<SelectListItem>();
    }
}
