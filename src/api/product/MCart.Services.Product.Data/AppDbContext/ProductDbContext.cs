using MCart.Services.Product.Data.Entity;
using MCart.Services.Product.Shared.Mongo;

using Microsoft.Extensions.Options;

using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace MCart.Services.Product.Data.AppDbContext
{
    public class ProductDbContext
    {
        private readonly IMongoDatabase _database;

        static ProductDbContext()
        {
            var conventionPack = new ConventionPack
            {
                new CamelCaseElementNameConvention(),
                new IgnoreExtraElementsConvention(true),
                new EnumRepresentationConvention(BsonType.String)
            };
            ConventionRegistry.Register("mCartConventions", conventionPack, t => true);

            // Standardizing UUIDs globally for the app
#pragma warning disable CS0618
            if (BsonSerializer.LookupSerializer<Guid>() == null)
            {
                BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
            }
#pragma warning restore CS0618
        }

        public ProductDbContext(IMongoClient client, IOptions<MongoOptions> options)
        {
            _database = client.GetDatabase(options.Value.DatabaseName);
        }

        public IMongoCollection<ProductDocument> Products => _database.GetCollection<ProductDocument>("products");
        public IMongoCollection<CategoryDocument> Categories => _database.GetCollection<CategoryDocument>("categories");
        public IMongoCollection<ProductVariantDocument> Variants => _database.GetCollection<ProductVariantDocument>("product_variants");
        public IMongoCollection<ProductOutbox> Outbox => _database.GetCollection<ProductOutbox>("product_outbox");
    }
}
