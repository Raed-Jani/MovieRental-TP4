using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CinemaApp.Repositories;

namespace CinemaApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviews;
    private readonly IGenericRepository<Movie, ApplicationDbContext> _repo;

   public MovieController(ApplicationDbContext db, RentalDbContext rentalDb, RentalService rentalService,
    ReviewService reviews, IGenericRepository<Movie, ApplicationDbContext> repo)
    {
        _db = db;
        _rentalDb = rentalDb;
        _rentalService = rentalService;
        _reviews = reviews;
        _repo = repo;
    }

    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Movies.AsNoTracking().Include(m => m.Genre).AsQueryable();
        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name)
        };

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Min(page, totalPages);

        return View(new MovieIndexViewModel
        {
            Movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            SortOrder = sortOrder,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages
        });
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid) { await LoadGenres(); return View(movie); }
        movie.IsAvailable = true;                 // set server-side, never from the form
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre)
                             .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        var customers = await _rentalDb.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var reviews = await _reviews.GetByMovieAsync(id);
        return View(new MovieDetailsViewModel
        {
            Movie = movie,
            Customers = new SelectList(customers, "Id", "Name"),
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating)
        });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();
        await LoadGenres(movie.GenreId);
        return View(movie);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,RowVersion")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (!ModelState.IsValid) { await LoadGenres(movie.GenreId); return View(movie); }

        var existingMovie = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id);
        if (existingMovie is null) return NotFound();

        _db.Entry(existingMovie).Property(m => m.RowVersion).OriginalValue = movie.RowVersion;
        existingMovie.Name = movie.Name;
        existingMovie.GenreId = movie.GenreId;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty, "Le film a été modifié par un autre utilisateur.");
            await LoadGenres(movie.GenreId);
            return View(movie);
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName(nameof(Delete)), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();
        _db.Movies.Remove(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var (ok, error) = await _rentalService.RentAsync(id, customerId);
        TempData[ok ? "Success" : "Error"] = ok ? "Location enregistrée." : error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind("Author", "Rating", "Comment", "Tags", Prefix = "NewReview")] Review review)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == id)) return NotFound();
        review.MovieId = id;
        review.Rating = Math.Clamp(review.Rating, 1, 5);
        review.Tags = review.Tags
            .SelectMany(tag => tag.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList();
        await _reviews.AddAsync(review);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task LoadGenres(Guid? selectedGenreId = null) =>
        ViewBag.Genres = new SelectList(
            await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync(), "Id", "Name", selectedGenreId);


}
