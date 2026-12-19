using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movies;                                   // catalogue
    private readonly IGenericRepository<Rental, RentalDbContext> _rentals;       // locations
    private readonly IGenericRepository<Customer, RentalDbContext> _customers;   // locations
    private readonly IUnitOfWork<ApplicationDbContext> _catalogUow;
    private readonly IUnitOfWork<RentalDbContext> _rentalUow;

    public RentalService(
        IMovieRepository movies,
        IGenericRepository<Rental, RentalDbContext> rentals,
        IGenericRepository<Customer, RentalDbContext> customers,
        IUnitOfWork<ApplicationDbContext> catalogUow,
        IUnitOfWork<RentalDbContext> rentalUow)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
        _catalogUow = catalogUow;
        _rentalUow = rentalUow;
    }

    //Location (logique du TP3 inchangée)

    public async Task<(bool Ok, string? Error)> RentAsync(int movieId, int customerId)
    {
        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null)
            return (false, "Film introuvable.");
        if (!movie.IsAvailable)
            return (false, "Ce film est déjà loué.");
        if (!await _customers.Query().AnyAsync(c => c.Id == customerId))
            return (false, "Client introuvable.");

        // Étape 1 : réserver le film (base catalogue)
        movie.IsAvailable = false;
        try
        {
            await _catalogUow.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Un autre utilisateur vient de louer ce film.");
        }

        // Étape 2 : créer la location (base location)
        try
        {
            await _rentals.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rentalUow.SaveChangesAsync();
        }
        catch
        {
            // Compensation : l'étape 2 a échoué, on annule l'étape 1
            movie.IsAvailable = true;
            await _catalogUow.SaveChangesAsync();
            return (false, "Échec de la location, veuillez réessayer.");
        }

        return (true, null);
    }

    public async Task<List<Customer>> GetCustomersAsync() =>
        await _customers.Query().AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    //I.6 / Q4 : deux contextes, DEUX requêtes

    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        // Requête 1 : les locations du client (base CinemaRentalDb)
        var rentals = await _rentals.Query().AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        // Requête 2 : les titres de TOUS ces films d'un coup (base CinemaDb), un seul Contains
        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movies.Query().AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        // Assemblage en mémoire
        return rentals
            .Select(r => new RentalHistoryItemVm
            {
                RentalId = r.Id,
                MovieTitle = titles.GetValueOrDefault(r.MovieId, "(film supprimé)"),
                RentedAt = r.RentedAt
            })
            .ToList();
    }

    //9 : OrderByDescending, Take

    public async Task<List<Rental>> GetLastRentalsAsync(int customerId, int n) =>
        await _rentals.Query().AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(Math.Clamp(n, 1, 100))
            .ToListAsync();

    //10 : GroupBy, agrégation, Take (puis les titres via le catalogue)

    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var grouped = await _rentals.Query().AsNoTracking()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(Math.Clamp(top, 1, 100))
            .ToListAsync();

        var ids = grouped.Select(x => x.MovieId).ToList();
        var names = await _movies.Query().AsNoTracking()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return grouped
            .Select(x => new MostRentedMovieVm
            {
                MovieName = names.GetValueOrDefault(x.MovieId, "(film supprimé)"),
                RentalCount = x.Count
            })
            .ToList();
    }

    //11 : films jamais loués (deux contextes)

    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        // Requête 1 : les MovieId loués (base location)
        var rentedIds = await _rentals.Query().AsNoTracking()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        // Requête 2 : les films du catalogue qui n'y figurent pas
        return await _movies.Query().AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    //12 : Average, Count 
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        // SQL calcule le nombre de locations de CHAQUE client (les clients à 0 sont inclus),
        // puis la moyenne se fait sur cette liste.
        var counts = await _customers.Query().AsNoTracking()
            .Select(c => c.Rentals.Count)
            .ToListAsync();

        return counts.Count == 0 ? 0 : counts.Average();
    }
    // VERSION VULNÉRABLE (Q11) : aucune vérification de propriété
public async Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int customerId)
{
    // Contrôle de propriété : la location doit appartenir au client demandeur
    var rental = await _rentals.Query().AsNoTracking()
        .Include(r => r.Customer)
        .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);
    if (rental is null) return null;

    var title = await _movies.Query().AsNoTracking()
        .Where(m => m.Id == rental.MovieId)
        .Select(m => m.Name)
        .FirstOrDefaultAsync();

    return new RentalDetailsVm
    {
        RentalId = rental.Id,
        MovieTitle = title ?? "(film supprimé)",
        RentedAt = rental.RentedAt,
        CustomerName = rental.Customer?.Name ?? "",
        CustomerEmail = rental.Customer?.Email
    };
}
}