using CinemaApp.Models;
using MongoDB.Driver;

namespace CinemaApp.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _col;

    public ReviewRepository(IConfiguration cfg)
    {
        var client = new MongoClient(cfg["Mongo:ConnectionString"]);
        _col = client.GetDatabase(cfg["Mongo:DatabaseName"]).GetCollection<Review>("reviews");
    }

    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _col.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

    public Task AddAsync(Review r) => _col.InsertOneAsync(r);

    public async Task<double> GetAverageAsync(int movieId)
    {
        var res = await _col.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(x => x.Rating) })
            .FirstOrDefaultAsync();
        return res?.Avg ?? 0;
    }
}