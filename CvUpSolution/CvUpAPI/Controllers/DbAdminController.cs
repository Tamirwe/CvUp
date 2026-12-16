using CvUpAPI.DbAdmin;
using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CvUpAPI.Controllers
{
    // Development only, see DbAdminSetup
    [Authorize]
    [DbAdminOnly]
    [Route("[controller]")]
    [ApiController]
    public class DbAdminController : ControllerBase
    {
        private readonly IDbAdminQueries _queries;
        private readonly IDbImportService _importService;

        public DbAdminController(IDbAdminQueries queries, IDbImportService importService)
        {
            _queries = queries;
            _importService = importService;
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
            var status = await _queries.GetStatus();
            var applied = status.migrations.Select(x => x.filename).ToHashSet();

            status.migrations.AddRange(_importService.GetMigrationFiles()
                .Where(x => !applied.Contains(x))
                .Select(x => new DbMigrationModel { filename = x }));
            status.backups = _importService.GetBackupFiles();

            return status;
        }

        [HttpGet]
        [Route("GetImportStatus")]
        public DbImportStatusModel GetImportStatus()
        {
            return _importService.GetStatus();
        }

        [HttpPost]
        [Route("StartImport")]
        public async Task<IActionResult> StartImport(DbImportRequestModel request)
        {
            var error = await _importService.Start(request);

            return error == null ? Ok() : BadRequest(error);
        }

        [HttpDelete]
        [Route("DeleteOldCopy")]
        public async Task<IActionResult> DeleteOldCopy(string name)
        {
            if (_importService.GetStatus().state == "running")
            {
                return BadRequest("Wait for the import to finish");
            }

            var error = await _queries.DeleteOldCopy(name);

            return error == null ? Ok() : BadRequest(error);
        }
    }
}
