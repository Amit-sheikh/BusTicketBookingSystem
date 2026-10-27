using BusTicketBookingSystem.Models.NewFolder;
using System.ComponentModel.DataAnnotations;

namespace BusTicketBookingSystem.ViewModels
{
    public class BusSearchViewModel
    {
        [Required(ErrorMessage = "Please select origin.")]
        public string OriginDistrict { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select destination.")]
        public string DestinationDistrict { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select journey date.")]
        [DataType(DataType.Date)]
        public DateTime JourneyDate { get; set; } = DateTime.Today;

        // Search result schedules
        public List<Schedule> Schedules { get; set; } = new();

        // AI-assisted recommendation for the best matching schedule.
        public int? RecommendedScheduleId { get; set; }

        // Dropdown data
        public List<string> Origins { get; set; } = new();

        public List<string> Destinations { get; set; } = new();
    }
}
