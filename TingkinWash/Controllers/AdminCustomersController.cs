using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TingkinWash.Data;
using TingkinWash.Models;

namespace TingkinWash.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminCustomersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public AdminCustomersController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // CUSTOMER LIST
        public async Task<IActionResult> Index(string? search)
        {
            var customers = await _userManager
                .GetUsersInRoleAsync("Customer");

            var now = DateTimeOffset.UtcNow;

            ViewBag.TotalCustomers = customers.Count;

            ViewBag.ActiveCustomers = customers.Count(c =>
                !c.LockoutEnd.HasValue ||
                c.LockoutEnd.Value <= now);

            ViewBag.DisabledCustomers = customers.Count(c =>
                c.LockoutEnd.HasValue &&
                c.LockoutEnd.Value > now);

            var result = customers.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                result = result.Where(c =>
                    c.FullName.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||

                    (c.Email ?? "").Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||

                    (c.PhoneNumber ?? "").Contains(search));
            }

            ViewBag.Search = search;

            return View(result
                .OrderBy(c => c.FullName)
                .ToList());
        }

        // VIEW CUSTOMER
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(
                    customer, "Customer") ||
                await _userManager.IsInRoleAsync(
                    customer, "Admin"))
            {
                return NotFound();
            }

            ViewBag.Bookings = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.UserId == id)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(customer);
        }

        // EDIT CUSTOMER - GET
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(
                    customer, "Customer") ||
                await _userManager.IsInRoleAsync(
                    customer, "Admin"))
            {
                return NotFound();
            }

            return View(customer);
        }

        // EDIT CUSTOMER - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            string id,
            string firstName,
            string lastName,
            string? phoneNumber)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(
                    customer, "Customer") ||
                await _userManager.IsInRoleAsync(
                    customer, "Admin"))
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName))
            {
                ModelState.AddModelError(
                    "", "First name and last name are required.");

                return View(customer);
            }

            customer.FirstName = firstName.Trim();
            customer.LastName = lastName.Trim();
            customer.PhoneNumber = phoneNumber?.Trim();

            var result = await _userManager.UpdateAsync(customer);

            if (result.Succeeded)
            {
                TempData["Success"] =
                    "Customer information updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(customer);
        }

        // DISABLE CUSTOMER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Disable(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(
                    customer, "Customer") ||
                await _userManager.IsInRoleAsync(
                    customer, "Admin"))
            {
                return NotFound();
            }

            var enabled = await _userManager
                .SetLockoutEnabledAsync(customer, true);

            if (!enabled.Succeeded)
            {
                TempData["Error"] = "Unable to disable account.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _userManager.SetLockoutEndDateAsync(
                customer,
                DateTimeOffset.UtcNow.AddYears(100));

            if (result.Succeeded)
            {
                await _userManager.UpdateSecurityStampAsync(customer);

                TempData["Success"] =
                    "Customer account disabled successfully.";
            }
            else
            {
                TempData["Error"] = "Unable to disable account.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ENABLE CUSTOMER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enable(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null ||
                !await _userManager.IsInRoleAsync(
                    customer, "Customer") ||
                await _userManager.IsInRoleAsync(
                    customer, "Admin"))
            {
                return NotFound();
            }

            var result = await _userManager
                .SetLockoutEndDateAsync(customer, null);

            if (result.Succeeded)
            {
                TempData["Success"] =
                    "Customer account enabled successfully.";
            }
            else
            {
                TempData["Error"] = "Unable to enable account.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}