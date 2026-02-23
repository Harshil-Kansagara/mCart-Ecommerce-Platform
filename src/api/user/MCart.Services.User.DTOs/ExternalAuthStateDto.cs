using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.User.DTOs
{
    public record ExternalAuthStateDto
        (
            string AuthProvider,
            string CodeVerifier
        );
}
