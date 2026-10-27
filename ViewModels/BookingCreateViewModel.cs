using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BusTicketBookingSystem.ViewModels
{
    public class BookingCreateViewModel
    {
        [Required(ErrorMessage = "Please select a schedule.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid schedule.")]
        [Display(Name = "Schedule")]
        public int ScheduleId { get; set; }

        [Required(ErrorMessage = "Please select a seat.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid seat.")]
        [Display(Name = "Seat")]
        public int SeatId { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Amount cannot be negative.")]
        [Display(Name = "Total Amount")]
        public decimal TotalAmount { get; set; }

        [Required(ErrorMessage = "Please select a booking status.")]
        [StringLength(30)]
        [Display(Name = "Status")]
        public string Status { get; set; } = "Pending";

        // Schedule Dropdown
        public List<SelectListItem> Schedules { get; set; } = new();

        // Seat Dropdown
        public List<SelectListItem> Seats { get; set; } = new();
    }
}
