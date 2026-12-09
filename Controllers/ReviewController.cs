using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class ReviewController : Controller
{
    private readonly ReviewService _reviews;
    private readonly ApplicationDbContext _db;

    public ReviewController(ReviewService reviews, ApplicationDbContext db)
    {
        _reviews = reviews;
        _db = db;
    }

    public async Task<IActionResult> Index(int movieId)
    {
        var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null) return NotFound();

        ViewBag.Movie = movie;
        return View(await _reviews.GetByMovieAsync(movieId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, int rating, string comment, string? tags)
    {
        // MongoDB can't check that the movie exists in SQL Server, so we do it here
        if (!await _db.Movies.AnyAsync(m => m.Id == movieId)) return NotFound();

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