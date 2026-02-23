using MCart.Services.User.Web.API.Controllers.Base;

using Microsoft.AspNetCore.Mvc;

namespace MCart.Services.User.Web.API.Controllers.AdminUser
{
    [ApiController]
    [Route(_baseUrl)]
    public class AdminUsersController : BaseController
    {
        #region Private variables
        private const string _baseUrl = "users";
        #endregion

        #region Constructor
        public AdminUsersController()
        {
            
        }
        #endregion

        #region Public action methods
        [HttpGet]
        public Task<IActionResult> GetAllUsersAsync()
        {
            throw new NotImplementedException();
        }

        [HttpGet("{id}")]
        public Task<IActionResult> GetUserByIdAsync([FromRoute] Guid id)
        {
            throw new NotImplementedException();
        }

        [HttpPatch("{id}/status")]
        public Task<IActionResult> UpdateUserStatusAsync([FromRoute] Guid id)
        {
            throw new NotImplementedException();
        }
        #endregion
    }
}
