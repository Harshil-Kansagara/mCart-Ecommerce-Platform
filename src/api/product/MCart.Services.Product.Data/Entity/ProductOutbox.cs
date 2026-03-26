using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MCart.Services.Product.Data.Entity
{
    public class ProductOutbox
    {
        [BsonId]
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid Id { get; set; }

        public string AggregateId { get; set; } = null!;

        public string EventType { get; set; } = null!;
        
        public string Payload { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public bool Processed { get; set; } = false;
    }
}
