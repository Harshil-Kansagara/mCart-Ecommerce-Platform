using MongoDB.Bson.Serialization.Attributes;

namespace MCart.Services.Product.Data.Entity
{
    public class CategoryDocument
    {
        [BsonId]
        public string Id { get; set; } = null!;

        [BsonElement("name")]
        public string Name { get; set; } = null!;

        [BsonElement("slug")]
        public string Slug { get; set; } = null!;

        [BsonElement("parentId")]
        public string ParentId { get; set; } = null!;

        [BsonElement("path")]
        public string Path { get; set; } = null!;

        [BsonElement("level")]
        public int Level { get; set; }

        [BsonElement("isActive")]
        [BsonRepresentation(MongoDB.Bson.BsonType.Boolean)]
        public bool IsActive { get; set; } = true;
    }
}
