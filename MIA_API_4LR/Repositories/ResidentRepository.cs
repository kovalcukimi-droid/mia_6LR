using MIA_API_4LR.Data;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Repositories;

public class ResidentRepository : MongoRepository<Resident>, IResidentRepository
{
    public ResidentRepository(MongoDbContext context) : base(context.Residents)
    {
    }
}
