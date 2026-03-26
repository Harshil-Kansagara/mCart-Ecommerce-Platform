namespace MCart.Services.Product.Utils.Cache
{
    public class RedisOptions
    {
        public const string SectionName = "Redis";
        public string ConnectionString { get; init; } = "localhost:6379";
        public int DbIndex { get; init; } = 0;
        public string Prefix { get; init; } = "user-svc:";
    }
}
