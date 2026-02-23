
using System.Text.Json.Serialization;

namespace MCart.Services.User.DTOs.Response
{
    public record TwitterProfileResponseDto
    (
        [property: JsonPropertyName("data")] TwitterUserDataDto Data
    );
}
