using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data.Repositories;

/// <summary>Базовый репозиторий: типовые операции над сущностью. Все запросы к БД инкапсулированы в слое данных.</summary>
public class Repository<T> where T : class
{
    protected readonly MarketplaceDbContext Db;

    public Repository(MarketplaceDbContext db)
    {
        Db = db;
    }

    protected DbSet<T> Set => Db.Set<T>();

    /// <summary>Возвращает сущность по ключу (отслеживаемую контекстом) или null.</summary>
    public virtual async Task<T> GetByIdAsync(int id) => await Set.FindAsync(id);

    public virtual Task<List<T>> ListAsync() => Set.AsNoTracking().ToListAsync();

    public virtual void Add(T entity) => Set.Add(entity);

    public virtual void AddRange(IEnumerable<T> entities) => Set.AddRange(entities);

    public virtual void Remove(T entity) => Set.Remove(entity);
}
