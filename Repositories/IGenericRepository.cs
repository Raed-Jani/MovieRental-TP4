using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Repositories;

public interface IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    Task<IEnumerable<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    IQueryable<T> Query();
}