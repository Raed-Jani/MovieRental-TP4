using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Repositories;

public interface IUnitOfWork<TContext> where TContext : DbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}