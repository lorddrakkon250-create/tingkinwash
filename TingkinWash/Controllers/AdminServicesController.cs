using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TingkinWash.Data;
using TingkinWash.Models;

namespace TingkinWash.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminServicesController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // SERVICE LIST
        public async Task<IActionResult> Index(string? search)
        {
            var services = await _context.LaundryServices
                .AsNoTracking()
                .ToListAsync();

            ViewBag.TotalServices = services.Count;

            ViewBag.AvailableServices =
                services.Count(s => s.IsAvailable);

            ViewBag.UnavailableServices =
                services.Count(s => !s.IsAvailable);

            ViewBag.Search = search;

            if (!string.IsNullOrWhiteSpace(search))
            {
                services = services.Where(s =>
                    s.ServiceName.Contains(
                        search.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return View(services
                .OrderBy(s => s.ServiceName)
                .ToList());
        }

        // ADD SERVICE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ServiceName,Description,PricePerKg,IsAvailable")]
            LaundryService service)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Please enter valid service information.";

                return RedirectToAction(nameof(Index));
            }

            service.ServiceName = service.ServiceName.Trim();

            if (string.IsNullOrWhiteSpace(service.ServiceName) ||
                await _context.LaundryServices.AnyAsync(s =>
                    s.ServiceName == service.ServiceName))
            {
                TempData["Error"] =
                    "Invalid or duplicate service name.";

                return RedirectToAction(nameof(Index));
            }

            service.CreatedAt = DateTime.Now;

            _context.LaundryServices.Add(service);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Laundry service added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // EDIT SERVICE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("ServiceName,Description,PricePerKg,IsAvailable")]
            LaundryService updatedService)
        {
            var service = await _context.LaundryServices
                .FindAsync(id);

            if (service == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Please enter valid service information.";

                return RedirectToAction(nameof(Index));
            }

            var name = updatedService.ServiceName.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                await _context.LaundryServices.AnyAsync(s =>
                    s.ServiceId != id &&
                    s.ServiceName == name))
            {
                TempData["Error"] =
                    "Invalid or duplicate service name.";

                return RedirectToAction(nameof(Index));
            }

            // Preserve service names used in existing bookings.
            if (service.ServiceName != name &&
                await _context.Bookings.AnyAsync(b =>
                    b.ServiceName == service.ServiceName))
            {
                TempData["Error"] =
                    "A service with booking history cannot be renamed.";

                return RedirectToAction(nameof(Index));
            }

            service.ServiceName = name;
            service.Description = updatedService.Description;
            service.PricePerKg = updatedService.PricePerKg;
            service.IsAvailable = updatedService.IsAvailable;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Laundry service updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // CHANGE AVAILABILITY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var service = await _context.LaundryServices
                .FindAsync(id);

            if (service == null)
            {
                return NotFound();
            }

            service.IsAvailable = !service.IsAvailable;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Service availability updated.";

            return RedirectToAction(nameof(Index));
        }

        // DELETE SERVICE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var service = await _context.LaundryServices
                .FindAsync(id);

            if (service == null)
            {
                return NotFound();
            }

            var hasBookings = await _context.Bookings
                .AnyAsync(b =>
                    b.ServiceName == service.ServiceName);

            if (hasBookings)
            {
                TempData["Error"] =
                    "This service has booking records. " +
                    "Disable it instead of deleting it.";

                return RedirectToAction(nameof(Index));
            }

            _context.LaundryServices.Remove(service);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Laundry service deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}