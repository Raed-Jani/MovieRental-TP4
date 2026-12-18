using CinemaApp.Models;

namespace CinemaApp.Services;

public interface IUserCustomerService
{
    Task<int> EnsureCustomerAsync(ApplicationUser user);
}