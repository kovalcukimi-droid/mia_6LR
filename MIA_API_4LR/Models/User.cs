using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MIA_API_4LR.Models;

public class User : MongoDocument
{
    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("role")]
    [BsonRepresentation(BsonType.String)]
    public UserRole Role { get; set; } = UserRole.User;

    [BsonElement("refreshToken")]
    public string? RefreshToken { get; set; }

    [BsonElement("refreshTokenExpiresAt")]
    public DateTime? RefreshTokenExpiresAt { get; set; }
}
