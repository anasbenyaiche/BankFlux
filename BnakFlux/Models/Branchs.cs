using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;

namespace BnakFlux.Models
{
    public class Branch
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string Name { get; set; } = default!;
        public Address Address { get; set; } = default!;   // objet imbriqué
        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; } = default!;
    }

    public class Address
    {
        public string Street { get; set; } = default!;
        public string City { get; set; } = default!;
        public string Zip { get; set; } = default!;
    }

}
