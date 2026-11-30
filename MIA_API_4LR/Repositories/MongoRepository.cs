using MongoDB.Bson;
using MongoDB.Driver;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Repositories;

public abstract class MongoRepository<T> : IRepository<T> where T : MongoDocument
{
    protected readonly IMongoCollection<T> Collection;

    protected MongoRepository(IMongoCollection<T> collection)
    {
        Collection = collection;
    }

    public async Task<IReadOnlyList<T>> GetAllAsync()
    {
        return await Collection.Find(FilterDefinition<T>.Empty).ToListAsync();
    }

    public async Task<T?> GetByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return null;
        }

        return await Collection.Find(x => x.Id == id).FirstOrDefaultAsync();
    }

    public async Task<T> CreateAsync(T entity)
    {
        await Collection.InsertOneAsync(entity);
        return entity;
    }

    public async Task<bool> UpdateAsync(T entity)
    {
        var result = await Collection.ReplaceOneAsync(x => x.Id == entity.Id, entity);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return false;
        }

        var result = await Collection.DeleteOneAsync(x => x.Id == id);
        return result.DeletedCount > 0;
    }
}
