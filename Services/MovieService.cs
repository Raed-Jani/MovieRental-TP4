using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;

    public MovieService(IMovieRepository movies) => _movies = movies;

    // 1. Films d'un genre choisi par l'utilisateur (par nom)
    public async Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName) =>
        await _movies.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .ToListAsync();

    // 2. Tous les films : nom croissant, puis genre (ThenBy)
    public async Task<List<Movie>> GetAllOrderedAsync() =>
        await _movies.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    // 3. Films par GenreId (le repository s'en charge)
    public async Task<List<Movie>> GetByGenreIdAsync(Guid genreId) =>
        (await _movies.GetByGenreAsync(genreId)).ToList();

    // 4. Disponibles d'un genre, avec tri et pagination
    public async Task<PagedResult<Movie>> GetAvailableByGenreAsync(
        Guid? genreId, string? sortOrder, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _movies.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable);

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        query = sortOrder switch
        {
            "name_desc"  => query.OrderByDescending(m => m.Name),
            "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _            => query.OrderBy(m => m.Name)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Movie>
        {
            Items = items, Page = page, PageSize = pageSize, TotalCount = total
        };
    }
}