using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BusTicketBookingSystem.ViewModels
{
    public class ScheduleCreateViewModel
    {
        [Required(ErrorMessage = "Please select a vehicle.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid vehicle.")]
        [Display(Name = "Vehicle")]
        public int VehicleId { get; set; }

        [Required(ErrorMessage = "Please select a route.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid route.")]
        [Display(Name = "Route")]
        public int RouteId { get; set; }

        [Required(ErrorMessage = "Departure time is required.")]
        [Display(Name = "Departure Time")]
        public DateTime DepartureTime { get; set; }

        [Required(ErrorMessage = "Arrival time is required.")]
        [Display(Name = "Arrival Time")]
        public DateTime ArrivalTime { get; set; }

        // Dropdown: Vehicles
        public List<SelectListItem> Vehicles { get; set; } = new();

        // Dropdown: Routes
        public List<SelectListItem> Routes { get; set; } = new();
    }
}
