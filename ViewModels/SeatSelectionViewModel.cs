using BusTicketBookingSystem.Models;
using BusTicketBookingSystem.Models.NewFolder;

namespace BusTicketBookingSystem.ViewModels
{
    public class SeatSelectionViewModel
    {
        public Schedule Schedule { get; set; } = null!;
        public List<Seat> Seats { get; set; } = new();
        public HashSet<int> BookedSeatIds { get; set; } = new();
        public decimal Fare { get; set; }
        public int ActiveTicketCount { get; set; }
        public int RemainingTicketSlots => Math.Max(0, 10 - ActiveTicketCount);
    }
}
