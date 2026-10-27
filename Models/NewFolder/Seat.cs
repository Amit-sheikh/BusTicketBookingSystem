using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BusTicketBookingSystem.Models
{
    public class Seat
    {
        [Key]
        public int SeatId { get; set; }

        [Required]
        [Display(Name = "Vehicle")]
        public int VehicleId { get; set; }

        [Required(ErrorMessage = "Seat number is required.")]
        [StringLength(20)]
        [Display(Name = "Seat Number")]
        public string SeatNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seat type is required.")]
        [StringLength(50)]
        [Display(Name = "Seat Type")]
        public string SeatType { get; set; } = "Regular";

        [Display(Name = "Booked")]
        public bool IsBooked { get; set; } = false;

        [ForeignKey(nameof(VehicleId))]
        public Vehicle? Vehicle { get; set; }
    }
}
