using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaApp.Controllers;

[Authorize(Roles = "Admin")]
public class CustomerController : Controller
{
    private readonly ICustomerService _customers;
    public CustomerController(ICustomerService customers) => _customers = customers;

    // Méthode 1 : Include
    public async Task<IActionResult> Index()
        => View(await _customers.GetAllWithMembershipAsync());

    // Méthode 2 : Select vers un ViewModel
    public async Task<IActionResult> IndexVm()
        => View("IndexVm", await _customers.GetListItemsAsync());

    public async Task<IActionResult> Create()
    {
        await LoadMemberships();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer c)
    {
        if (!ModelState.IsValid)
        {
            await LoadMemberships();
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return View(c);
        }
        await _customers.CreateAsync(c);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMemberships() =>
        ViewBag.Memberships = (await _customers.GetMembershipTypesAsync())
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
}