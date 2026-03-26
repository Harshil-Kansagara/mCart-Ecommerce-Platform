using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MCart.Services.Product.Data.Entity
{
    public class ProductVariantDocument
    {
        [BsonId]
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid Id { get; set; }

        [BsonElement("groupTitle")]
        public string GroupTitle { get; set; } = null!;

        [BsonElement("variantAxes")]
        public IList<string> VariantAxes { get; set; } = [];

        [BsonElement("productIds")]
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public IList<Guid> ProductIds { get; set; } = [];

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }
    }
}
