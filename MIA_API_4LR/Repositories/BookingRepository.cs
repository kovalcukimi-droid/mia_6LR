using MongoDB.Driver;
using MIA_API_4LR.Data;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Repositories;

public class BookingRepository : MongoRepository<Booking>, IBookingRepository
{
    public BookingRepository(MongoDbContext context) : base(context.Bookings)
    {
    }

    public async Task<bool> HasOverlappingBookingAsync(
        string workspaceId,
        DateTime start,
        DateTime end,
        string? excludeBookingId = null)
    {
        var now = DateTime.UtcNow;

        var filter = Builders<Booking>.Filter.And(
            Builders<Booking>.Filter.Eq(b => b.WorkspaceId, workspaceId),
            Builders<Booking>.Filter.Ne(b => b.Status, BookingStatus.Cancelled),
            Builders<Booking>.Filter.Lt(b => b.StartTime, end));

        var candidates = await Collection.Find(filter).ToListAsync();

        return candidates.Any(b =>
            b.Id != excludeBookingId &&
            b.StartTime.AddMinutes(b.DurationMinutes) > start &&
            (b.Status == BookingStatus.Confirmed ||
             (b.Status == BookingStatus.Pending &&
              b.PaymentDeadline.HasValue &&
              b.PaymentDeadline.Value > now)));
    }
}
