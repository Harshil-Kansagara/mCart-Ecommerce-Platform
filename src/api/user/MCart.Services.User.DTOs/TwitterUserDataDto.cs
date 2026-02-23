using System.Text.Json.Serialization;

namespace MCart.Services.User.DTOs
{
    public record TwitterUserDataDto(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("username")] string Username,  
        [property: JsonPropertyName("description")] string? Description
    );
}
