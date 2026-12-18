using CinemaApp.Models;
using CinemaApp.Services;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace CinemaApp.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movies;
private readonly IGenreService _genres;
private readonly IRentalService _rentalService;
private readonly ReviewService _reviews;

public MovieController(IMovieService movies, IGenreService genres,
    IRentalService rentalService, ReviewService reviews)
{
    _movies = movies;
    _genres = genres;
    _rentalService = rentalService;
    _reviews = reviews;
}

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        var result = await _movies.GetPagedAsync(sortOrder, page, pageSize);
        return View(new MovieIndexViewModel
        {
            Movies = result.Items,
            SortOrder = sortOrder,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalPages = result.TotalPages
        });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        return View();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid) { await LoadGenres(); return View(movie); }
        await _movies.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return NotFound();

        var customers = await _rentalService.GetCustomersAsync();
        var reviews = await _reviews.GetByMovieAsync(id);
        return View(new MovieDetailsViewModel
        {
            Movie = movie,
            Customers = new SelectList(customers, "Id", "Name"),
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating)
        });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return NotFound();
        await LoadGenres(movie.GenreId);
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,RowVersion")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (!ModelState.IsValid) { await LoadGenres(movie.GenreId); return View(movie); }

        var result = await _movies.UpdateAsync(id, movie.Name, movie.GenreId, movie.RowVersion);
        switch (result)
        {
            case UpdateResult.NotFound:
                return NotFound();
            case UpdateResult.Conflict:
                ModelState.AddModelError(string.Empty, "Le film a été modifié par un autre utilisateur.");
                await LoadGenres(movie.GenreId);
                return View(movie);
            default:
                return RedirectToAction(nameof(Index));
        }
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName(nameof(Delete)), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        return await _movies.DeleteAsync(id) ? RedirectToAction(nameof(Index)) : NotFound();
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var (ok, error) = await _rentalService.RentAsync(id, customerId);
        TempData[ok ? "Success" : "Error"] = ok ? "Location enregistrée." : error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id,
        [Bind("Author", "Rating", "Comment", "Tags", Prefix = "NewReview")] Review review)
    {
        if (!await _movies.ExistsAsync(id)) return NotFound();
        review.MovieId = id;
        review.Rating = Math.Clamp(review.Rating, 1, 5);
        review.Tags = review.Tags
            .SelectMany(tag => tag.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList();
        await _reviews.AddAsync(review);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task LoadGenres(Guid? selectedGenreId = null) =>
        ViewBag.Genres = new SelectList(await _genres.GetAllOrderedAsync(), "Id", "Name", selectedGenreId);
}