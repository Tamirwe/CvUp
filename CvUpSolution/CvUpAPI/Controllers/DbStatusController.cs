using CvUpAPI.DbAdmin;
using DataModelsLibrary.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CvUpAPI.Controllers
{
    // Also on production, so it must stay read-only. Actions belong in DbAdminController.
    [Authorize]
    [DbAdminOnly]
    [Route("[controller]")]
    [ApiController]
    public class DbStatusController : ControllerBase
    {
        private readonly IDbStatusService _statusService;

        public DbStatusController(IDbStatusService statusService)
        {
            _statusService = statusService;
        }

        // The UI shows the link only when this succeeds
        [HttpGet]
        [Route("GetAccess")]
        public IActionResult GetAccess()
        {
            return Ok();
        }

        [HttpGet]
        [Route("GetStatus")]
        public async Task<DbStatusModel> GetStatus()
        {
            return await _statusService.GetStatus();
        }
    }
}
