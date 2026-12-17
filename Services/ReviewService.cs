using CinemaApp.Models;
using CinemaApp.Repositories;

namespace CinemaApp.Services;

public class ReviewService
{
    private readonly IReviewRepository _repo;

    public ReviewService(IReviewRepository repo) => _repo = repo;

    public Task<List<Review>> GetByMovieAsync(int movieId) => _repo.GetByMovieAsync(movieId);

    public Task AddAsync(Review review) => _repo.AddAsync(review);

    public Task<double> GetAverageAsync(int movieId) => _repo.GetAverageAsync(movieId);
}