using System.ComponentModel.DataAnnotations;

namespace BusTicketBookingSystem.Models.NewFolder
{
    public class Route
    {
        [Key]
        public int RouteId { get; set; }

        [Required]
        [StringLength(100)]
        public string OriginLocation { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string OriginDistrict { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string DestinationLocation { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string DestinationDistrict { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal BaseFare { get; set; }

        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
    }
}
