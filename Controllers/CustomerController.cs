using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;
    public CustomerController(RentalDbContext db) => _db = db;

    // Method 1: Include
    public async Task<IActionResult> Index()
    {
        var query = _db.Customers.AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        Console.WriteLine(query.ToQueryString());
        return View(await query.ToListAsync());
    }

    // Method 2: Select into a ViewModel
    public async Task<IActionResult> IndexVm()
    {
        var query = _db.Customers.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItem(
                c.Name, c.Email, c.MembershipType!.Name, c.MembershipType.DiscountPercent));

        Console.WriteLine(query.ToQueryString());
        return View("IndexVm", await query.ToListAsync());
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer c)
    {
        if (!ModelState.IsValid)
        {
            LoadMemberships();
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return View(c);
        }
        _db.Customers.Add(c);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships() =>
        ViewBag.Memberships = _db.MembershipTypes.AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
}