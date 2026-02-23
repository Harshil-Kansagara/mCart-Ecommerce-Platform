
namespace MCart.Services.User.DTOs
{
    public record SessionCacheDto
    (Guid UserId, string? DeviceInfo, bool IsPersistent, DateTime OriginalCreatedAt);
}
