using CvUpAPI.Controllers;
using DataModelsLibrary.Queries;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Reflection;

namespace CvUpAPI.DbAdmin
{
    // DbStatusController only reads, and exists everywhere. DbAdminController can replace the whole
    // database, so outside Development it is removed and its services are not registered: the
    // addresses do not exist (404).
    public static class DbAdminSetup
    {
        public static void AddDbAdmin(this WebApplicationBuilder builder, IMvcBuilder mvc)
        {
            builder.Services.AddTransient<IDbAdminQueries, DbAdminQueries>();
            builder.Services.AddTransient<IDbStatusService, DbStatusService>();

            if (!builder.Environment.IsDevelopment())
            {
                mvc.ConfigureApplicationPartManager(m => m.FeatureProviders.Add(new RemoveDbAdminController()));
                return;
            }

            builder.Services.AddSingleton<DbSwapGate>();
            // One for the whole process: it holds the state of the running import
            builder.Services.AddSingleton<IDbJobService, DbJobService>();
        }

        public static void UseDbAdmin(this WebApplication app)
        {
            if (app.Environment.IsDevelopment())
            {
                app.UseMiddleware<DbSwapGateMiddleware>();
            }
        }

        private class RemoveDbAdminController : IApplicationFeatureProvider<ControllerFeature>
        {
            public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
            {
                feature.Controllers.Remove(typeof(DbAdminController).GetTypeInfo());
            }
        }
    }
}
