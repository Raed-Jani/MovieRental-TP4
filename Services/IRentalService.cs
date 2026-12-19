using CinemaApp.Models;
using CinemaApp.ViewModels;

namespace CinemaApp.Services;

public interface IRentalService
{
    Task<(bool Ok, string? Error)> RentAsync(int movieId, int customerId);
    Task<List<Customer>> GetCustomersAsync();

    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);   // I.6 (Q4)
    Task<List<Rental>> GetLastRentalsAsync(int customerId, int n);           // 9
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);         // 10
    Task<List<Movie>> GetNeverRentedMoviesAsync();                           // 11
    Task<double> GetAverageRentalsPerCustomerAsync();                        // 12
    Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int customerId);
}