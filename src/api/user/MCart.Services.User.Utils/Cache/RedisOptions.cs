namespace MCart.Services.User.Utils.Cache
{
    public class RedisOptions
    {
        public const string SectionName = "Redis";
        public string ConnectionString { get; init; } = "localhost:6379";
        public string InstanceName { get; init; } = "MCart-User:";
        public int DbIndex { get; init; } = 0;

        // Industrial Standard: Use a prefix to prevent key collisions across services
        public string Prefix { get; init; } = "user-svc:";
    }
}
