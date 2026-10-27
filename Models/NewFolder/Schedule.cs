using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BusTicketBookingSystem.Models;

namespace BusTicketBookingSystem.Models.NewFolder
{
    public class Schedule
    {
        [Key]
        public int ScheduleId { get; set; }


        // =========================
        // Journey Date & Time
        // =========================

        [Required]
        [Display(Name = "Departure Time")]
        public DateTime DepartureTime { get; set; }


        [Required]
        [Display(Name = "Arrival Time")]
        public DateTime ArrivalTime { get; set; }


        // =========================
        // Vehicle Relationship
        // =========================

        [Required(ErrorMessage = "Please select a vehicle.")]
        [Display(Name = "Vehicle")]
        public int VehicleId { get; set; }

        [ForeignKey(nameof(VehicleId))]
        public Vehicle? Vehicle { get; set; }


        // =========================
        // Route Relationship
        // =========================

        [Required(ErrorMessage = "Please select a route.")]
        [Display(Name = "Route")]
        public int RouteId { get; set; }

        [ForeignKey(nameof(RouteId))]
        public Route? Route { get; set; }


        // =========================
        // Booking Relationship
        // =========================

        public ICollection<Booking> Bookings { get; set; }
            = new List<Booking>();
    }
}
