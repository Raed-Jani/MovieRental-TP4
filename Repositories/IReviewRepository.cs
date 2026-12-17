using CinemaApp.Models;

namespace CinemaApp.Repositories;

public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double> GetAverageAsync(int movieId);
}