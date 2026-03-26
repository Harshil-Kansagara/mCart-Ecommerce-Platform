using System.ComponentModel.DataAnnotations;

namespace MCart.Services.Product.Shared.Mongo
{
    public sealed class MongoOptions
    {
        public const string SectionName = "MongoDB";

        [Required]
        public string ConnectionString { get; init; } = string.Empty;

        [Required]
        public string DatabaseName { get; init; } = "MCart_Product_Catalog";

        // Industrial Standard: Add a property for Transaction support toggle
        // Useful for local dev if running a single-node Mongo without Replica Sets
        public bool UseTransactions { get; init; } = true;
    }
}
