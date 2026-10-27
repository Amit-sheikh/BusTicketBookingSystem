using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BusTicketBookingSystem.Models;

namespace BusTicketBookingSystem.Models.NewFolder
{
    public class OperatorAssignment
    {
        [Key]
        public int OperatorAssignmentId { get; set; }


        // ==============================
        // OPERATOR
        // ==============================

        [Required]
        public string OperatorUserId { get; set; } = string.Empty;

        [ForeignKey(nameof(OperatorUserId))]
        public ApplicationUser? OperatorUser { get; set; }


        // ==============================
        // SCHEDULE
        // ==============================

        [Required]
        public int ScheduleId { get; set; }

        [ForeignKey(nameof(ScheduleId))]
        public Schedule? Schedule { get; set; }


        // ==============================
        // ASSIGNMENT DATE
        // ==============================

        public DateTime AssignedDate { get; set; } = DateTime.Now;


        // ==============================
        // TRIP STATUS
        // ==============================

        [Required]
        [StringLength(30)]
        public string TripStatus { get; set; } = "Assigned";
    }
}
