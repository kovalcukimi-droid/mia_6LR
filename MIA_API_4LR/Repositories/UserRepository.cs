using MongoDB.Driver;
using MIA_API_4LR.Data;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Repositories;

public class UserRepository : MongoRepository<User>, IUserRepository
{
    public UserRepository(MongoDbContext context) : base(context.Users)
    {
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await Collection.Find(u => u.Email == email).FirstOrDefaultAsync();
    }

    public async Task<User?> GetByRefreshTokenAsync(string refreshToken)
    {
        return await Collection.Find(u => u.RefreshToken == refreshToken).FirstOrDefaultAsync();
    }
}
