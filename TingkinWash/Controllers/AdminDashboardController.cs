using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TingkinWash.Data;
using TingkinWash.Models;
using TingkinWash.ViewModels;

namespace TingkinWash.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminDashboardController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public AdminDashboardController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var customers = await _userManager
                .GetUsersInRoleAsync("Customer");

            var bookings = await _context.Bookings
                .AsNoTracking()
                .ToListAsync();

            var recentBookings = await (
                from booking in _context.Bookings
                join user in _context.Users
                    on booking.UserId equals user.Id into users
                from user in users.DefaultIfEmpty()
                orderby booking.BookingDate descending
                select new RecentBookingViewModel
                {
                    BookingId = booking.BookingId,

                    CustomerName = user != null
                        ? user.FirstName + " " + user.LastName
                        : "Unknown Customer",

                    ServiceName = booking.ServiceName,

                    BookingDate = booking.BookingDate,

                    Amount = booking.TotalPrice,

                    Status = booking.Status
                }
            )
            .Take(5)
            .ToListAsync();

            var model = new AdminDashboardViewModel
            {
                TotalCustomers = customers.Count,

                TotalBookings = bookings.Count,

                PendingBookings = bookings.Count(
                    b => b.Status == "Pending"),

                CompletedBookings = bookings.Count(
                    b => b.Status == "Completed"),

                ProcessingBookings = bookings.Count(
                    b => b.Status == "Processing"),

                CancelledBookings = bookings.Count(
                    b => b.Status == "Cancelled"),

                TotalSales = bookings
                    .Where(b => b.Status == "Completed")
                    .Sum(b => b.TotalPrice ?? 0),

                RecentBookings = recentBookings
            };

            // Last seven days of completed booking values
            for (int i = 6; i >= 0; i--)
            {
                var date = DateTime.Today.AddDays(-i);

                var sales = bookings
                    .Where(b =>
                        b.Status == "Completed" &&
                        b.BookingDate.Date == date)
                    .Sum(b => b.TotalPrice ?? 0);

                model.SalesLabels.Add(
                    date.ToString("MMM dd"));

                model.SalesValues.Add(sales);
            }

            return View(model);
        }
    }
}