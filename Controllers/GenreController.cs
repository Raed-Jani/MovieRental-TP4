using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CinemaApp.Controllers;

[Authorize(Roles = "Admin")]
public class GenreController : Controller
{
    private readonly IGenreService _genres;
    public GenreController(IGenreService genres) => _genres = genres;

    [AllowAnonymous]
    public async Task<IActionResult> Index()
        => View(await _genres.GetAllOrderedAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        await _genres.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }
}