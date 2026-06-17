using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BnakFlux.Models
{
    public class Customer
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string FullName { get; set; } = default!;
        public string Email { get; set; } = default!;     // unique en pratique
        public string City { get; set; } = default!;
        public string? Phone { get; set; }
        public int LoyaltyPoints { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // toujours UTC
    }
}
