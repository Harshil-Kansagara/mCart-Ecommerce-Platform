using System.Text.Json.Serialization;

namespace MCart.Services.User.DTOs
{
    public record FacebookProfileDto
        (
            string Id,
            string Email,
            [property: JsonPropertyName("first_name")] string FirstName,
            [property: JsonPropertyName("last_name")] string LastName
        );
}
