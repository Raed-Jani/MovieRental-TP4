using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CinemaApp.Controllers;

public class ReviewController : Controller
{
    private readonly ReviewService _reviews;
    private readonly IMovieService _movies;

    public ReviewController(ReviewService reviews, IMovieService movies)
    {
        _reviews = reviews;
        _movies = movies;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(int movieId)
    {
        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null) return NotFound();

        ViewBag.Movie = movie;
        return View(await _reviews.GetByMovieAsync(movieId));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, int rating, string comment, string? tags)
    {
        // MongoDB ne peut pas vérifier que le film existe dans SQL Server : on le fait ici via le service
        if (!await _movies.ExistsAsync(movieId)) return NotFound();

        var review = new Review
        {
            MovieId = movieId,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment ?? string.Empty,
            Tags = (tags ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList()
        };
        await _reviews.AddAsync(review);
        return RedirectToAction(nameof(Index), new { movieId });
    }
}