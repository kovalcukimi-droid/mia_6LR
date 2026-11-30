using MIA_API_4LR.Data;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Repositories;

public class WorkspaceRepository : MongoRepository<Workspace>, IWorkspaceRepository
{
    public WorkspaceRepository(MongoDbContext context) : base(context.Workspaces)
    {
    }
}
