using BusTicketBookingSystem.Models;
using BusTicketBookingSystem.Models.NewFolder;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BusTicketBookingSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }


        // =========================================
        // DATABASE TABLES
        // =========================================

        public DbSet<Vehicle> Vehicles { get; set; }

        public DbSet<Seat> Seats { get; set; }

        public DbSet<Models.NewFolder.Route> Routes { get; set; }

        public DbSet<Schedule> Schedules { get; set; }

        public DbSet<Booking> Bookings { get; set; }

        public DbSet<Payment> Payments { get; set; }

        public DbSet<Ticket> Tickets { get; set; }

        // Operator Assignment
        public DbSet<OperatorAssignment> OperatorAssignments { get; set; }


        // =========================================
        // MODEL CONFIGURATION
        // =========================================

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            // Important: Identity configuration
            base.OnModelCreating(modelBuilder);


            // =========================================
            // DECIMAL PRECISION
            // =========================================

            // Booking amount
            modelBuilder.Entity<Booking>()
                .Property(b => b.TotalAmount)
                .HasPrecision(18, 2);


            // Payment amount
            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);


            // Cancellation fee
            modelBuilder.Entity<Payment>()
                .Property(p => p.CancellationFee)
                .HasPrecision(18, 2);


            // Refund amount
            modelBuilder.Entity<Payment>()
                .Property(p => p.RefundAmount)
                .HasPrecision(18, 2);


            // Route base fare
            modelBuilder.Entity<Models.NewFolder.Route>()
                .Property(r => r.BaseFare)
                .HasPrecision(18, 2);


            // =========================================
            // BOOKING → USER
            // Prevent cascade delete
            // =========================================

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.User)
                .WithMany()
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================================
            // BOOKING → SCHEDULE
            // =========================================

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Schedule)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================================
            // BOOKING → SEAT
            // =========================================

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Seat)
                .WithMany()
                .HasForeignKey(b => b.SeatId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================================
            // PAYMENT → BOOKING
            // One Booking → One Payment
            // =========================================

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Booking)
                .WithOne(b => b.Payment)
                .HasForeignKey<Payment>(p => p.BookingId)
                .OnDelete(DeleteBehavior.Cascade);


            // =========================================
            // TICKET → BOOKING
            // One Booking → One Ticket
            // =========================================

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Booking)
                .WithOne(b => b.Ticket)
                .HasForeignKey<Ticket>(t => t.BookingId)
                .OnDelete(DeleteBehavior.Cascade);


            // =========================================
            // OPERATOR ASSIGNMENT → OPERATOR USER
            // =========================================

            modelBuilder.Entity<OperatorAssignment>()
                .HasOne(a => a.OperatorUser)
                .WithMany()
                .HasForeignKey(a => a.OperatorUserId)
                .OnDelete(DeleteBehavior.Restrict);


            // =========================================
            // OPERATOR ASSIGNMENT → SCHEDULE
            // =========================================

            modelBuilder.Entity<OperatorAssignment>()
                .HasOne(a => a.Schedule)
                .WithMany()
                .HasForeignKey(a => a.ScheduleId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}