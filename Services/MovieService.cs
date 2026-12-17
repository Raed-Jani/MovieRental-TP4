using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IUnitOfWork<ApplicationDbContext> _uow;

    public MovieService(IMovieRepository movies, IUnitOfWork<ApplicationDbContext> uow)
    {
        _movies = movies;
        _uow = uow;
    }

    //Requêtes LINQ de l'énoncé (I.4)

    public async Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName) =>
        await _movies.Query().AsNoTracking().Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .ToListAsync();

    public async Task<List<Movie>> GetAllOrderedAsync() =>
        await _movies.Query().AsNoTracking().Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    public async Task<List<Movie>> GetByGenreIdAsync(Guid genreId) =>
        (await _movies.GetByGenreAsync(genreId)).ToList();

    public async Task<PagedResult<Movie>> GetAvailableByGenreAsync(
        Guid? genreId, string? sortOrder, int page, int pageSize)
    {
        IQueryable<Movie> query = _movies.Query().AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable);

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        return await PageAsync(query, sortOrder, page, pageSize);
    }

    //Utilisé par le contrôleur

    public async Task<PagedResult<Movie>> GetPagedAsync(string? sortOrder, int page, int pageSize)
    {
        IQueryable<Movie> query = _movies.Query().AsNoTracking().Include(m => m.Genre);
        return await PageAsync(query, sortOrder, page, pageSize);
    }

    public async Task<Movie?> GetByIdAsync(int id) =>
        await _movies.Query().AsNoTracking().Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task<bool> ExistsAsync(int id) =>
        await _movies.Query().AnyAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;           // règle métier : jamais saisi par l'utilisateur
        await _movies.AddAsync(movie);
        await _uow.SaveChangesAsync();
    }

    public async Task<UpdateResult> UpdateAsync(int id, string name, Guid genreId, byte[]? rowVersion)
    {
        var existing = await _movies.Query().FirstOrDefaultAsync(m => m.Id == id);
        if (existing is null) return UpdateResult.NotFound;

        _movies.SetOriginalRowVersion(existing, rowVersion);
        existing.Name = name;
        existing.GenreId = genreId;
        try
        {
            await _uow.SaveChangesAsync();
            return UpdateResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return UpdateResult.Conflict;
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return false;
        _movies.Remove(movie);
        await _uow.SaveChangesAsync();
        return true;
    }

    //Helpers privés

    private static async Task<PagedResult<Movie>> PageAsync(
        IQueryable<Movie> query, string? sortOrder, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);

        query = sortOrder switch
        {
            "name_desc"  => query.OrderByDescending(m => m.Name),
            "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _            => query.OrderBy(m => m.Name)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var pageQuery = query.Skip((page - 1) * pageSize).Take(pageSize);
        Console.WriteLine("=== SQL version correcte ===");
        Console.WriteLine(pageQuery.ToQueryString());
        var items = await pageQuery.ToListAsync();
        return new PagedResult<Movie> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }
    // 5. Projection : on ne renvoie jamais l'entité Movie
public async Task<List<MovieListItemVm>> GetMovieListAsync() =>
    await _movies.Query().AsNoTracking()
        .OrderBy(m => m.Name)
        .Select(m => new MovieListItemVm
        {
            Name = m.Name,
            GenreName = m.Genre!.Name,
            IsAvailable = m.IsAvailable
        })
        .ToListAsync();

// 7. Filtres optionnels composés dynamiquement
public async Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
{
    IQueryable<Movie> query = _movies.Query().AsNoTracking().Include(m => m.Genre);

    if (!string.IsNullOrWhiteSpace(keyword))
    {
        var k = keyword.Trim().ToLower();
        query = query.Where(m => m.Name.ToLower().Contains(k));   // insensible à la casse
    }
    if (genreId.HasValue)
        query = query.Where(m => m.GenreId == genreId.Value);
    if (onlyAvailable)
        query = query.Where(m => m.IsAvailable);

    return await query.OrderBy(m => m.Name).ToListAsync();
}
public async Task<PagedResult<Movie>> GetAvailableByGenreBadAsync(
    Guid? genreId, string? sortOrder, int page, int pageSize)
{
    var source = _movies.Query().AsNoTracking().Include(m => m.Genre);
    Console.WriteLine("=== SQL version ToList() trop tôt ===");
    Console.WriteLine(source.ToQueryString());

    var all = await source.ToListAsync();        // exécution immédiate : TOUTE la table est lue

    var filtered = all                            // à partir d'ici : LINQ en mémoire C#, plus de SQL
        .Where(m => m.IsAvailable)
        .Where(m => !genreId.HasValue || m.GenreId == genreId.Value)
        .OrderBy(m => m.Name)
        .ToList();

    return new PagedResult<Movie>
    {
        Items = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
        Page = page, PageSize = pageSize, TotalCount = filtered.Count
    };
}
}