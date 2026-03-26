using MCart.Services.Product.Shared.Enums;

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MCart.Services.Product.Data.Entity
{
    public class ProductDocument
    {
        [BsonId]
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid Id { get; set; }

        [BsonElement("sku")]
        public string Sku { get; set; } = null!;

        [BsonElement("title")]
        public string Title { get; set; } = null!;

        [BsonElement("gender")]
        [BsonRepresentation(BsonType.String)]
        public Gender Gender { get; set; }

        [BsonElement("basePrice")]
        public decimal BasePrice { get; set; }

        [BsonElement("specs")]
        public IList<ProductAttribute> Specs { get; set; } = [];

        [BsonElement("imageUrls")]
        public IList<string> ImageUrls { get; set; } = [];

        [BsonElement("categoryId")]
        public string CategoryId { get; set; } = null!;

        [BsonElement("status")]
        [BsonRepresentation(BsonType.String)]
        public ProductStatus Status { get; set; } = ProductStatus.Draft;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime? UpdatedAt { get; set; } = null;

        [BsonElement("version")]
        public int Version { get; set; } = 1;

        [BsonElement("thumbnailUrl")]
        public string? ThumbnailUrl { get; set; }

        [BsonElement("slug")]
        public string Slug { get; set; } = null!;
    }

    public record ProductAttribute(string K, string V);
}
