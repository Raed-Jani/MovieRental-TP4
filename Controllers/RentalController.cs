using CinemaApp.Models;
using CinemaApp.Services;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CinemaApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly IUserCustomerService _userCustomers;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, IUserCustomerService userCustomers,
        UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _userCustomers = userCustomers;
        _userManager = userManager;
    }

    // POST /Rental/Louer/{movieId}
    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        // 1. L'utilisateur courant : jamais un identifiant venant du formulaire
        var userId = _userManager.GetUserId(User);
        var user = userId is null ? null : await _userManager.FindByIdAsync(userId);
        if (user is null) return Challenge();

        // Création paresseuse du client si besoin (Q8)
        int customerId;
        try
        {
            customerId = await _userCustomers.EnsureCustomerAsync(user);
        }
        catch
        {
            TempData["Error"] = "Impossible de préparer votre compte client, veuillez réessayer.";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        // 2 et 3. Le service vérifie que le film existe et est disponible, puis crée la location
        var (ok, error) = await _rentals.RentAsync(movieId, customerId);
        if (!ok)
        {
            TempData["Error"] = error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        // 4. Redirection vers Mes locations
        TempData["Success"] = "Location enregistrée.";
        return RedirectToAction(nameof(MesLocations));
    }

    // Uniquement les locations de l'utilisateur courant
    public async Task<IActionResult> MesLocations()
    {
        var userId = _userManager.GetUserId(User);
        var user = userId is null ? null : await _userManager.FindByIdAsync(userId);

        // Pas encore de client : aucune location (on ne crée rien juste pour consulter)
        if (user?.CustomerId is null)
            return View(new List<RentalHistoryItemVm>());

        return View(await _rentals.GetRentalHistoryAsync(user.CustomerId.Value));
    }
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        var user = userId is null ? null : await _userManager.FindByIdAsync(userId);
        if (user?.CustomerId is null) return NotFound();

        // L'identité du demandeur vient de la session, jamais de l'URL
        var vm = await _rentals.GetRentalDetailsAsync(id, user.CustomerId.Value);
        return vm is null ? NotFound() : View(vm);
    }
}