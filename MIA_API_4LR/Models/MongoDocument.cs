using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MIA_API_4LR.Models;

public abstract class MongoDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
}
