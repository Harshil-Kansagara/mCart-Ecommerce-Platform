using System;
using System.Collections.Generic;
using System.Text;

using MCart.Services.Product.DTOs;
using MCart.Services.Product.DTOs.Response;

namespace MCart.Services.Product.Services.Interfaces
{
    public interface ICategoryService
    {
        Task<ServiceResult<List<CategoryResponseDto>>> GetFullTreeAsync();
    }
}
