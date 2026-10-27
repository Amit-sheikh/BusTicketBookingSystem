using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusTicketBookingSystem.Models.NewFolder
{
    public class Payment
    {
        [Key]
        public int PaymentId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [ForeignKey(nameof(BookingId))]
        public Booking? Booking { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(50)]
        public string Method { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        // SSLCommerz transaction ID
        [StringLength(30)]
        public string? TransactionId { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.Now;


        // =========================================================
        // CANCELLATION & REFUND INFORMATION
        // =========================================================

        // Amount deducted as cancellation fee
        [Range(0, double.MaxValue)]
        public decimal CancellationFee { get; set; } = 0m;

        // Amount to be refunded to the customer
        [Range(0, double.MaxValue)]
        public decimal RefundAmount { get; set; } = 0m;

        // Date and time when the cancellation/refund was processed
        public DateTime? RefundDate { get; set; }
    }
}