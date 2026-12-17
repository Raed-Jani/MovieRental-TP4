using CinemaApp.Data;
using CinemaApp.Models;

namespace CinemaApp.Repositories;

public interface IMovieRepository : IGenericRepository<Movie, ApplicationDbContext>
{
    Task<IEnumerable<Movie>> GetByGenreAsync(Guid genreId);
    Task<IEnumerable<Movie>> GetAvailableAsync();
    void SetOriginalRowVersion(Movie movie, byte[]? rowVersion);
}