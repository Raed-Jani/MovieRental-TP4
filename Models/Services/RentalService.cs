using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<(bool Ok, string? Error)> RentAsync(int movieId, int customerId)
    {
        // Validations
        var movie = await _catalog.Movies.FindAsync(movieId);
        if (movie is null)
            return (false, "Film introuvable.");
        if (!movie.IsAvailable)
            return (false, "Ce film est déjà loué.");
        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return (false, "Client introuvable.");

        // Step 1: reserve the film (catalog database)
        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else modified the row between our read and our write
            return (false, "Un autre utilisateur vient de louer ce film.");
        }

        // Step 2: create the rental (rental database)
        try
        {
            _rental.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.SaveChangesAsync();
        }
        catch
        {
            // Compensation: step 2 failed, so undo step 1
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
            return (false, "Échec de la location, veuillez réessayer.");
        }

        return (true, null);
    }
}