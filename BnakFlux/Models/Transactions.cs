using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BnakFlux.Models
{
    public class Transaction
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        [BsonRepresentation(BsonType.ObjectId)]
        public string AccountId { get; set; } = default!;
        public string Type { get; set; } = default!;       // deposit | withdrawal | transfer
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Amount { get; set; }
        public string Label { get; set; } = default!;
        public DateTime Date { get; set; } = DateTime.UtcNow;
    }
}
