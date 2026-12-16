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
        private readonly IDbJobService _jobService;

        public DbAdminController(IDbAdminQueries queries, IDbJobService jobService)
        {
            _queries = queries;
            _jobService = jobService;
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

            status.migrations.AddRange(_jobService.GetMigrationFiles()
                .Where(x => !applied.Contains(x))
                .Select(x => new DbMigrationModel { filename = x }));
            status.backups = _jobService.GetBackupFiles();

            return status;
        }

        [HttpGet]
        [Route("GetJobStatus")]
        public DbJobStatusModel GetJobStatus()
        {
            return _jobService.GetStatus();
        }

        [HttpPost]
        [Route("StartImport")]
        public async Task<IActionResult> StartImport(DbImportRequestModel request)
        {
            var error = await _jobService.StartImport(request);

            return error == null ? Ok() : BadRequest(error);
        }

        [HttpPost]
        [Route("RunMigrations")]
        public IActionResult RunMigrations()
        {
            var error = _jobService.StartMigrations();

            return error == null ? Ok() : BadRequest(error);
        }

        [HttpDelete]
        [Route("DeleteOldCopy")]
        public async Task<IActionResult> DeleteOldCopy(string name)
        {
            if (_jobService.GetStatus().state == "running")
            {
                return BadRequest("Wait for the running job to finish");
            }

            var error = await _queries.DeleteOldCopy(name);

            return error == null ? Ok() : BadRequest(error);
        }
    }
}
