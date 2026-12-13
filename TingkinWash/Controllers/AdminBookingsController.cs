using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TingkinWash.Data;
using TingkinWash.Models;

namespace TingkinWash.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminBookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private static readonly string[] AllowedStatuses =
        {
            "Pending",
            "Confirmed",
            "Processing",
            "Ready for Pickup",
            "Completed",
            "Cancelled"
        };

        public AdminBookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // BOOKING MANAGEMENT
        public async Task<IActionResult> Index(
            string? search, string status = "All")
        {
            ViewBag.TotalBookings =
                await _context.Bookings.CountAsync();

            ViewBag.PendingBookings =
                await _context.Bookings.CountAsync(
                    b => b.Status == "Pending");

            ViewBag.ProcessingBookings =
                await _context.Bookings.CountAsync(
                    b => b.Status == "Processing");

            ViewBag.CompletedBookings =
                await _context.Bookings.CountAsync(
                    b => b.Status == "Completed");

            var users = await _context.Users
                .AsNoTracking()
                .ToListAsync();

            var customerNames = users.ToDictionary(
                u => u.Id,
                u => u.FullName);

            ViewBag.CustomerNames = customerNames;

            var bookings = await _context.Bookings
                .AsNoTracking()
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                bookings = bookings.Where(b =>
                    b.BookingId.ToString() == search.TrimStart('#') ||

                    b.ServiceName.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||

                    (customerNames.TryGetValue(
                        b.UserId, out var name) &&
                        name.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }

            if (status != "All")
            {
                bookings = bookings
                    .Where(b => b.Status == status)
                    .ToList();
            }

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Statuses = AllowedStatuses;

            return View(bookings);
        }

        // MANAGE BOOKING - GET
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var booking = await _context.Bookings
                .FindAsync(id);

            if (booking == null)
            {
                return NotFound();
            }

            var customer = await _context.Users
                .FindAsync(booking.UserId);

            ViewBag.CustomerName =
                customer?.FullName ?? "Unknown Customer";

            ViewBag.Statuses = AllowedStatuses;

            return View(booking);
        }

        // UPDATE BOOKING - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            decimal? weight,
            decimal? totalPrice,
            string status)
        {
            var booking = await _context.Bookings
                .FindAsync(id);

            if (booking == null)
            {
                return NotFound();
            }

            if (!AllowedStatuses.Contains(status))
            {
                ModelState.AddModelError(
                    "", "Invalid booking status.");
            }

            if (weight.HasValue &&
                (weight.Value <= 0 || weight.Value > 1000))
            {
                ModelState.AddModelError(
                    "", "Enter a valid laundry weight.");
            }

            if (totalPrice.HasValue && totalPrice.Value < 0)
            {
                ModelState.AddModelError(
                    "", "Price cannot be negative.");
            }

            if (status == "Completed" &&
                (!weight.HasValue || !totalPrice.HasValue))
            {
                ModelState.AddModelError(
                    "", "Set the weight and price before completing.");
            }

            if (booking.Status == "Cancelled" ||
                booking.Status == "Completed")
            {
                ModelState.AddModelError(
                    "", "This booking is already closed.");
            }

            if (!ModelState.IsValid)
            {
                var customer = await _context.Users
                    .FindAsync(booking.UserId);

                ViewBag.CustomerName =
                    customer?.FullName ?? "Unknown Customer";

                ViewBag.Statuses = AllowedStatuses;

                return View(booking);
            }

            booking.Weight = weight;
            booking.TotalPrice = totalPrice;
            booking.Status = status;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Booking updated successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}