using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Repositories;

public class MovieRepository : GenericRepository<Movie, ApplicationDbContext>, IMovieRepository
{
    public MovieRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Movie>> GetByGenreAsync(Guid genreId)
        => await _dbSet
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    public async Task<IEnumerable<Movie>> GetAvailableAsync()
        => await _dbSet
            .Include(m => m.Genre)   
            .Where(m => m.IsAvailable)
            .ToListAsync();
}