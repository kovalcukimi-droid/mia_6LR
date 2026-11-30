using MIA_API_4LR.Models;

namespace MIA_API_4LR.Repositories;

public interface IRepository<T> where T : MongoDocument
{
    Task<IReadOnlyList<T>> GetAllAsync();

    Task<T?> GetByIdAsync(string id);

    Task<T> CreateAsync(T entity);

    Task<bool> UpdateAsync(T entity);

    Task<bool> DeleteAsync(string id);
}
