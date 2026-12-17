using CinemaApp.Models;
using CinemaApp.ViewModels;

namespace CinemaApp.Services;

public interface IMovieService
{
    Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName);     // 1
    Task<List<Movie>> GetAllOrderedAsync();                            // 2
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);                 // 3
    Task<PagedResult<Movie>> GetAvailableByGenreAsync(                 // 4
        Guid? genreId, string? sortOrder, int page, int pageSize);
}