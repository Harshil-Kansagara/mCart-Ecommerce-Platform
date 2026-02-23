using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace MCart.Services.User.DTOs.Response
{
    public record FacebookTokenResponse
    (   
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("token_type")] string TokenType
    );
}
