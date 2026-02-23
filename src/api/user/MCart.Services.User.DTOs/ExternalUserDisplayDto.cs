
using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.DTOs
{
    public record ExternalUserDisplayDto
        (
            string ExternalId,      
            string Email,           
            string FirstName,       
            string LastName,
            AuthProvider Provider
        );
}
