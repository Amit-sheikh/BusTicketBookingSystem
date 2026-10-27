using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusTicketBookingSystem.Models.NewFolder
{
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }


        // =========================
        // USER
        // =========================

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser? User { get; set; }


        // =========================
        // SCHEDULE
        // =========================

        [Required]
        public int ScheduleId { get; set; }

        [ForeignKey(nameof(ScheduleId))]
        public Schedule? Schedule { get; set; }


        // =========================
        // SEAT
        // =========================

        [Required]
        public int SeatId { get; set; }

        [ForeignKey(nameof(SeatId))]
        public Seat? Seat { get; set; }


        // =========================
        // BOOKING INFORMATION
        // =========================

        [Range(0, double.MaxValue, ErrorMessage = "Amount cannot be negative.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }


        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";


        public DateTime BookingDate { get; set; } = DateTime.Now;


        // =========================
        // PAYMENT & TICKET
        // =========================

        public Payment? Payment { get; set; }

        public Ticket? Ticket { get; set; }
    }
}
