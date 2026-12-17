using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllOrderedAsync();
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();   // 6
    Task<bool> CanDeleteGenreAsync(Guid genreId);           // 8
}

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre, ApplicationDbContext> _genres;
    private readonly IMovieRepository _movies;

    public GenreService(IGenericRepository<Genre, ApplicationDbContext> genres, IMovieRepository movies)
    {
        _genres = genres;
        _movies = movies;
    }

    public async Task<List<Genre>> GetAllOrderedAsync() =>
        await _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    // 6. GroupBy + Count + OrderByDescending, genres vides inclus
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        // GROUP BY en SQL : seuls les genres qui ont au moins un film apparaissent
        var counts = await _movies.Query()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count);

        // On repart de TOUS les genres pour garder ceux à 0 film
        var genres = await _genres.Query().AsNoTracking().ToListAsync();

        return genres
            .Select(g => new GenreCountVm
            {
                GenreName = g.Name,
                MovieCount = counts.GetValueOrDefault(g.Id)
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToList();
    }

    // 8. Any : le genre est supprimable s'il n'existe aucun film de ce genre
    public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
        !await _movies.Query().AnyAsync(m => m.GenreId == genreId);
        // équivalent avec All : await _movies.Query().AllAsync(m => m.GenreId != genreId);
}