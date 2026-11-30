using MongoDB.Bson.Serialization.Attributes;

namespace MIA_API_4LR.Models;

public class Resident : MongoDocument
{
    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("phone")]
    public string Phone { get; set; } = string.Empty;

    [BsonElement("isPremium")]
    public bool IsPremium { get; set; }
}
