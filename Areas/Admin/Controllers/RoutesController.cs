using BusTicketBookingSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using BusRoute = BusTicketBookingSystem.Models.NewFolder.Route;

namespace BusTicketBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class RoutesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RoutesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Routes
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var routes = await _context.Routes
                .OrderByDescending(r => r.RouteId)
                .ToListAsync();

            return View(routes);
        }

        // GET: /Admin/Routes/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new BusRoute());
        }

        // POST: /Admin/Routes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("OriginLocation,OriginDistrict,DestinationLocation,DestinationDistrict,BaseFare")]
            BusRoute route)
        {
            if (!ModelState.IsValid)
            {
                return View(route);
            }

            route.OriginLocation = route.OriginLocation.Trim();
            route.OriginDistrict = route.OriginDistrict.Trim();
            route.DestinationLocation = route.DestinationLocation.Trim();
            route.DestinationDistrict = route.DestinationDistrict.Trim();

            try
            {
                bool duplicateRoute = await _context.Routes.AnyAsync(r =>
                    r.OriginLocation == route.OriginLocation &&
                    r.OriginDistrict == route.OriginDistrict &&
                    r.DestinationLocation == route.DestinationLocation &&
                    r.DestinationDistrict == route.DestinationDistrict);

                if (duplicateRoute)
                {
                    ModelState.AddModelError("", "This route already exists.");
                    return View(route);
                }

                _context.Routes.Add(route);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Route added successfully!";

                return RedirectToAction(
                    nameof(Index),
                    "Routes",
                    new { area = "Admin" });
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError(
                    "",
                    "Database Error: " +
                    (ex.InnerException?.Message ?? ex.Message));

                return View(route);
            }
        }

        // GET: /Admin/Routes/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var route = await _context.Routes.FindAsync(id);

            if (route == null)
            {
                return NotFound();
            }

            return View(route);
        }

        // POST: /Admin/Routes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("RouteId,OriginLocation,OriginDistrict,DestinationLocation,DestinationDistrict,BaseFare")]
            BusRoute route)
        {
            if (id != route.RouteId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(route);
            }

            route.OriginLocation = route.OriginLocation.Trim();
            route.OriginDistrict = route.OriginDistrict.Trim();
            route.DestinationLocation = route.DestinationLocation.Trim();
            route.DestinationDistrict = route.DestinationDistrict.Trim();

            try
            {
                bool duplicateRoute = await _context.Routes.AnyAsync(r =>
                    r.OriginLocation == route.OriginLocation &&
                    r.OriginDistrict == route.OriginDistrict &&
                    r.DestinationLocation == route.DestinationLocation &&
                    r.DestinationDistrict == route.DestinationDistrict &&
                    r.RouteId != route.RouteId);

                if (duplicateRoute)
                {
                    ModelState.AddModelError("", "This route already exists.");
                    return View(route);
                }

                _context.Routes.Update(route);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Route updated successfully!";

                return RedirectToAction(
                    nameof(Index),
                    "Routes",
                    new { area = "Admin" });
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError(
                    "",
                    "Database Error: " +
                    (ex.InnerException?.Message ?? ex.Message));

                return View(route);
            }
        }

        // GET: /Admin/Routes/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var route = await _context.Routes.FindAsync(id);

            if (route == null)
            {
                return NotFound();
            }

            return View(route);
        }

        // POST: /Admin/Routes/Delete/5
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var route = await _context.Routes.FindAsync(id);

            if (route == null)
            {
                TempData["Error"] = "Route not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Routes.Remove(route);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Route deleted successfully!";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Cannot delete this route because it is connected to schedules or other records.";
            }

            return RedirectToAction(
                nameof(Index),
                "Routes",
                new { area = "Admin" });
        }
    }
}
