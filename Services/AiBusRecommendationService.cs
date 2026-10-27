using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models.NewFolder;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Services
{
    /// <summary>
    /// Lightweight intelligent recommendation engine for BusGo.
    /// It ranks already available schedules using fare, seat availability
    /// and departure-time convenience. No external AI API is required.
    /// </summary>
    public class AiBusRecommendationService
    {
        private readonly ApplicationDbContext _context;

        public AiBusRecommendationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int?> GetRecommendedScheduleIdAsync(
            List<Schedule> schedules,
            DateTime journeyDate)
        {
            if (schedules == null || schedules.Count == 0)
                return null;

            var scheduleIds = schedules.Select(s => s.ScheduleId).ToList();
            var vehicleIds = schedules.Select(s => s.VehicleId).Distinct().ToList();

            var seatCounts = await _context.Seats
                .AsNoTracking()
                .Where(s => vehicleIds.Contains(s.VehicleId))
                .GroupBy(s => s.VehicleId)
                .Select(g => new { VehicleId = g.Key, Total = g.Count() })
                .ToDictionaryAsync(x => x.VehicleId, x => x.Total);

            var bookedCounts = await _context.Bookings
                .AsNoTracking()
                .Where(b => scheduleIds.Contains(b.ScheduleId) && b.Status != "Cancelled")
                .GroupBy(b => b.ScheduleId)
                .Select(g => new { ScheduleId = g.Key, Booked = g.Count() })
                .ToDictionaryAsync(x => x.ScheduleId, x => x.Booked);

            var fares = schedules
                .Select(s => s.Route?.BaseFare ?? 0m)
                .ToList();

            var minFare = fares.Min();
            var maxFare = fares.Max();

            var scored = schedules.Select(schedule =>
            {
                var totalSeats = seatCounts.TryGetValue(schedule.VehicleId, out var total)
                    ? total : 0;
                var booked = bookedCounts.TryGetValue(schedule.ScheduleId, out var count)
                    ? count : 0;
                var available = Math.Max(0, totalSeats - booked);

                // 40%: lower fare is better.
                double fareScore = maxFare == minFare
                    ? 100
                    : (double)((maxFare - (schedule.Route?.BaseFare ?? 0m)) / (maxFare - minFare) * 100m);

                // 35%: more available seats is better.
                double seatScore = totalSeats > 0
                    ? (double)available / totalSeats * 100
                    : 0;

                // 25%: earlier departure gets a modest preference.
                var minutes = schedule.DepartureTime.TimeOfDay.TotalMinutes;
                var minMinutes = schedules.Min(s => s.DepartureTime.TimeOfDay.TotalMinutes);
                var maxMinutes = schedules.Max(s => s.DepartureTime.TimeOfDay.TotalMinutes);
                double timeScore = maxMinutes == minMinutes
                    ? 100
                    : (1 - ((minutes - minMinutes) / (maxMinutes - minMinutes))) * 100;

                var finalScore = (fareScore * 0.40) + (seatScore * 0.35) + (timeScore * 0.25);

                return new
                {
                    schedule.ScheduleId,
                    AvailableSeats = available,
                    Score = finalScore
                };
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.AvailableSeats)
            .First();

            return scored.ScheduleId;
        }
    }
}
