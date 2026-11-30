using MIA_API_4LR.Models;

namespace MIA_API_4LR.Repositories;

public interface IBookingRepository : IRepository<Booking>
{

    Task<bool> HasOverlappingBookingAsync(
        string workspaceId,
        DateTime start,
        DateTime end,
        string? excludeBookingId = null);
}
