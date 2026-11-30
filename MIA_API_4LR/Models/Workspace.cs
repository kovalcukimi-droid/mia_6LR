using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MIA_API_4LR.Models;

public class Workspace : MongoDocument
{
    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("type")]
    [BsonRepresentation(BsonType.String)]
    public WorkspaceType Type { get; set; }

    [BsonElement("maxCapacity")]
    public int MaxCapacity { get; set; }

    [BsonElement("hourlyRate")]
    public decimal HourlyRate { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; }
}
