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
    Task CreateAsync(Genre genre);
}

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre, ApplicationDbContext> _genres;
    private readonly IMovieRepository _movies;
    private readonly IUnitOfWork<ApplicationDbContext> _uow;

    public GenreService(
        IGenericRepository<Genre, ApplicationDbContext> genres,
        IMovieRepository movies,
        IUnitOfWork<ApplicationDbContext> uow)
    {
        _genres = genres;
        _movies = movies;
        _uow = uow;
    }

    public async Task<List<Genre>> GetAllOrderedAsync() =>
        await _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        var counts = await _movies.Query()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count);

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

    public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
        !await _movies.Query().AnyAsync(m => m.GenreId == genreId);

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _uow.SaveChangesAsync();
    }
}