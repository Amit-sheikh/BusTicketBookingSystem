using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BusTicketBookingSystem.ViewModels
{
    public class SeatCreateViewModel
    {
        public int SeatId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a vehicle.")]
        [Display(Name = "Vehicle")]
        public int VehicleId { get; set; }

        [Required(ErrorMessage = "Seat number is required.")]
        [StringLength(20)]
        [Display(Name = "Seat Number")]
        public string SeatNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a seat type.")]
        [Display(Name = "Seat Type")]
        public string SeatType { get; set; } = string.Empty;

        [Display(Name = "Booked")]
        public bool IsBooked { get; set; }

        public List<SelectListItem> Vehicles { get; set; } = new();
    }
}
