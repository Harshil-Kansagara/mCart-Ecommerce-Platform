using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.User.Shared.Enums
{
    public enum ServiceResultType
    {
        // Success Types
        Ok = 200,
        Created = 201,
        Accepted = 202,

        // Failure Types
        BadRequest = 400,
        Unauthorized = 401,
        Forbidden = 403,
        NotFound = 404,
        Conflict = 409,
        InternalError = 500
    }
}
