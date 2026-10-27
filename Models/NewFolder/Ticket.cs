using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusTicketBookingSystem.Models.NewFolder
{
    public class Ticket
    {
        [Key]
        public int TicketId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [ForeignKey(nameof(BookingId))]
        public Booking? Booking { get; set; }

        [Required]
        [StringLength(50)]
        public string TicketCode { get; set; } = string.Empty;

        public DateTime IssueDate { get; set; } = DateTime.Now;
    }
}
