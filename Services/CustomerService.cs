using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public interface ICustomerService
{
    Task<List<Customer>> GetAllWithMembershipAsync();               // méthode 1 : Include
    Task<List<CustomerListItem>> GetListItemsAsync();               // méthode 2 : Select vers un ViewModel
    Task<List<MembershipType>> GetMembershipTypesAsync();
    Task CreateAsync(Customer customer);
}

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer, RentalDbContext> _customers;
    private readonly IGenericRepository<MembershipType, RentalDbContext> _memberships;
    private readonly IUnitOfWork<RentalDbContext> _uow;

    public CustomerService(
        IGenericRepository<Customer, RentalDbContext> customers,
        IGenericRepository<MembershipType, RentalDbContext> memberships,
        IUnitOfWork<RentalDbContext> uow)
    {
        _customers = customers;
        _memberships = memberships;
        _uow = uow;
    }

    public async Task<List<Customer>> GetAllWithMembershipAsync()
    {
        var query = _customers.Query().AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        Console.WriteLine(query.ToQueryString());   // demandé au TP3
        return await query.ToListAsync();
    }

    public async Task<List<CustomerListItem>> GetListItemsAsync()
    {
        var query = _customers.Query().AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItem(
                c.Name, c.Email, c.MembershipType!.Name, c.MembershipType.DiscountPercent));

        Console.WriteLine(query.ToQueryString());   // demandé au TP3
        return await query.ToListAsync();
    }

    public async Task<List<MembershipType>> GetMembershipTypesAsync() =>
        await _memberships.Query().AsNoTracking().ToListAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _uow.SaveChangesAsync();
    }
}