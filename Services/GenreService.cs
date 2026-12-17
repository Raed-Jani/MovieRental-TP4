using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllOrderedAsync();
}

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre, ApplicationDbContext> _genres;

    public GenreService(IGenericRepository<Genre, ApplicationDbContext> genres) => _genres = genres;

    public async Task<List<Genre>> GetAllOrderedAsync() =>
        await _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();
}