using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TingkinWash.Data;
using TingkinWash.Models;
using System.Globalization;
using System.Text;

namespace TingkinWash.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminReportsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private IQueryable<Booking> ReportQuery(
            DateTime? fromDate,
            DateTime? toDate)
        {
            var query = _context.Bookings
                .AsNoTracking()
                .Where(b => b.Status == "Completed");

            if (fromDate.HasValue)
            {
                var start = fromDate.Value.Date;

                query = query.Where(b =>
                    b.BookingDate >= start);
            }

            if (toDate.HasValue)
            {
                var end = toDate.Value.Date.AddDays(1);

                query = query.Where(b =>
                    b.BookingDate < end);
            }

            return query;
        }

        // SALES REPORT
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate)
        {
            if (fromDate.HasValue &&
                toDate.HasValue &&
                fromDate.Value.Date > toDate.Value.Date)
            {
                TempData["Error"] =
                    "Invalid date range.";

                return RedirectToAction(nameof(Index));
            }

            var bookings = await ReportQuery(fromDate, toDate)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            ViewBag.FromDate =
                fromDate?.ToString("yyyy-MM-dd");

            ViewBag.ToDate =
                toDate?.ToString("yyyy-MM-dd");

            return View(bookings);
        }

        // EXPORT CSV REPORT
        [HttpGet]
        public async Task<IActionResult> Export(
            DateTime? fromDate,
            DateTime? toDate)
        {
            if (fromDate.HasValue &&
                toDate.HasValue &&
                fromDate.Value.Date > toDate.Value.Date)
            {
                return BadRequest("Invalid date range.");
            }

            var bookings = await ReportQuery(fromDate, toDate)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            var csv = new StringBuilder();

            csv.AppendLine(
                "Booking ID,Service,Booking Date,Weight,Amount,Status");

            foreach (var booking in bookings)
            {
                csv.AppendLine(string.Join(",",
                    booking.BookingId,
                    CsvCell(booking.ServiceName),
                    booking.BookingDate.ToString("yyyy-MM-dd"),
                    booking.Weight?.ToString(
                        CultureInfo.InvariantCulture) ?? "",
                    booking.TotalPrice?.ToString(
                        CultureInfo.InvariantCulture) ?? "",
                    CsvCell(booking.Status)));
            }

            return File(
                Encoding.UTF8.GetBytes(csv.ToString()),
                "text/csv; charset=utf-8",
                $"TingkinWash-Report-{DateTime.Now:yyyyMMdd}.csv");
        }

        private static string CsvCell(string? value)
        {
            value ??= "";

            if (value.TrimStart().StartsWith("=") ||
                value.TrimStart().StartsWith("+") ||
                value.TrimStart().StartsWith("-") ||
                value.TrimStart().StartsWith("@"))
            {
                value = "'" + value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}