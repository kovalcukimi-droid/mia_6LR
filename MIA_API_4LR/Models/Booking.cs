using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MIA_API_4LR.Models;

public class Booking : MongoDocument
{
    [BsonElement("residentId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string ResidentId { get; set; } = string.Empty;

    [BsonElement("workspaceId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string WorkspaceId { get; set; } = string.Empty;

    [BsonElement("startTime")]
    public DateTime StartTime { get; set; }

    [BsonElement("durationMinutes")]
    public int DurationMinutes { get; set; }

    [BsonElement("numberOfGuests")]
    public int NumberOfGuests { get; set; }

    [BsonElement("status")]
    [BsonRepresentation(BsonType.String)]
    public BookingStatus Status { get; set; }

    [BsonElement("finalPrice")]
    public decimal FinalPrice { get; set; }

    [BsonElement("refundAmount")]
    public decimal RefundAmount { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("paymentDeadline")]
    public DateTime? PaymentDeadline { get; set; }

    [BsonElement("confirmedAt")]
    public DateTime? ConfirmedAt { get; set; }

    [BsonElement("cancelledAt")]
    public DateTime? CancelledAt { get; set; }
}
