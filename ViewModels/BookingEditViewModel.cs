using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace BusTicketBookingSystem.ViewModels
{
    public class BookingEditViewModel
    {
        public int BookingId { get; set; }

        [Required(ErrorMessage = "Please select a schedule.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid schedule.")]
        public int ScheduleId { get; set; }

        [Required(ErrorMessage = "Please select a seat.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid seat.")]
        public int SeatId { get; set; }

        [Required(ErrorMessage = "Please enter the total amount.")]
        [Range(0.01, double.MaxValue,
            ErrorMessage = "Total amount must be greater than 0.")]
        public decimal TotalAmount { get; set; }

        [Required(ErrorMessage = "Please select booking status.")]
        public string Status { get; set; } = "Pending";

        public List<SelectListItem> Schedules { get; set; }
            = new List<SelectListItem>();

        public List<SelectListItem> Seats { get; set; }
            = new List<SelectListItem>();
    }
}
