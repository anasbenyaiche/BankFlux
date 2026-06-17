using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BnakFlux.Models
{
    public class Account
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        [BsonRepresentation(BsonType.ObjectId)]
        public string CustomerId { get; set; } = default!;
        public string AccountNumber { get; set; } = default!;
        public string Type { get; set; } = "checking";    // checking | savings
        public string Status { get; set; } = "active";     // active | pending | closed
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Balance { get; set; }               // argent => Decimal128
        public string Currency { get; set; } = "EUR";
        public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    }
}
