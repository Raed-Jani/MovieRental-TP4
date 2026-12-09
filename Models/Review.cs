using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

[BsonIgnoreExtraElements]
public class Review
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    public int MovieId { get; set; }               // logical reference to SQL Server
    public string Author { get; set; } = "";
    public int Rating { get; set; }                // 1..5
    public string? Comment { get; set; }
    public List<string> Tags { get; set; } = new();
    public bool? Spoiler { get; set; }             // optional fields: no migration needed
    public string? Language { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}