using BusTicketBookingSystem.Models.NewFolder;
using System.ComponentModel.DataAnnotations;

namespace BusTicketBookingSystem.Models
{
    public class Vehicle
    {
        [Key]
        public int VehicleId { get; set; }

        [Required]
        [StringLength(100)]
        public string CompanyName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string RegNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Type { get; set; } = string.Empty;

        [Range(1, 100)]
        public int TotalSeats { get; set; }

        [Phone]
        [StringLength(20)]
        public string? CompanyPhone { get; set; }

        // Navigation Properties
        public ICollection<Seat> Seats { get; set; } = new List<Seat>();

        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
    }
}
