using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class UserCustomerService : IUserCustomerService
{
    private const int DefaultMembershipTypeId = 1;   // "Standard" (seed du TP3)

    private readonly UserManager<ApplicationUser> _users;
    private readonly IGenericRepository<Customer, RentalDbContext> _customers;
    private readonly IUnitOfWork<RentalDbContext> _uow;

    public UserCustomerService(
        UserManager<ApplicationUser> users,
        IGenericRepository<Customer, RentalDbContext> customers,
        IUnitOfWork<RentalDbContext> uow)
    {
        _users = users;
        _customers = customers;
        _uow = uow;
    }

    public async Task<int> EnsureCustomerAsync(ApplicationUser user)
    {
        // Idempotent : le lien existe déjà et le client existe réellement
        if (user.CustomerId.HasValue &&
            await _customers.Query().AnyAsync(c => c.Id == user.CustomerId.Value))
            return user.CustomerId.Value;

        // Écriture 1 : le client (base des locations)
        var customer = new Customer
        {
            Name = user.Email ?? user.UserName ?? "Client",
            Email = user.Email,
            MembershipTypeId = DefaultMembershipTypeId
        };
        await _customers.AddAsync(customer);
        await _uow.SaveChangesAsync();            // l'Id est généré ici

        // Écriture 2 : le lien (base Identity)
        user.CustomerId = customer.Id;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            // Compensation au mieux : on retire le client orphelin
            _customers.Remove(customer);
            await _uow.SaveChangesAsync();
            throw new InvalidOperationException("Impossible de lier le client à l'utilisateur.");
        }

        return customer.Id;
    }
}