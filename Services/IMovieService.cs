using CinemaApp.Models;
using CinemaApp.ViewModels;

namespace CinemaApp.Services;

public enum UpdateResult { Success, NotFound, Conflict }

public interface IMovieService
{
    Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName);
    Task<List<Movie>> GetAllOrderedAsync();
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);
    Task<PagedResult<Movie>> GetAvailableByGenreAsync(Guid? genreId, string? sortOrder, int page, int pageSize);

    Task<PagedResult<Movie>> GetPagedAsync(string? sortOrder, int page, int pageSize);
    Task<Movie?> GetByIdAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task CreateAsync(Movie movie);
    Task<UpdateResult> UpdateAsync(int id, string name, Guid genreId, byte[]? rowVersion);
    Task<bool> DeleteAsync(int id);
    Task<List<MovieListItemVm>> GetMovieListAsync();                                      // 5
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);    // 7
    Task<PagedResult<Movie>> GetAvailableByGenreBadAsync(Guid? genreId, string? sortOrder, int page, int pageSize);
}