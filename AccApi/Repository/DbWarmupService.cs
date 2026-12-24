using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace AccApi.Repository
{
    /// <summary>
    /// Prepares the EF models and the first database connection in the background when the API starts,
    /// so the first user does not wait for it on the login page (Country / Project lists).
    /// </summary>
    public class DbWarmupService : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<DbWarmupService> _logger;
        private readonly VendanCountries _vendanCountries;

        public DbWarmupService(IConfiguration configuration, ILogger<DbWarmupService> logger, VendanCountries vendanCountries)
        {
            _configuration = configuration;
            _logger = logger;
            _vendanCountries = vendanCountries;
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            return Task.Run(() =>
            {
                Run("Master", () =>
                {
                    var options = new DbContextOptionsBuilder<MasterDbContext>()
                        .UseSqlServer(_configuration.GetConnectionString("MasterConnection")).Options;
                    using var db = new MasterDbContext(options);
                    var countries = db.TblDataBases.Where(x => x.DbActive == 1 && x.DbLocation != "")
                        .Select(x => new { x.DbSeq, x.DbConnection }).ToList();
                    _vendanCountries.GetApplied(countries.Select(x => ((int)x.DbSeq, x.DbConnection)));
                });
                // models only: these databases depend on the country / project the user selects
                Run("TimeSheet", () =>
                {
                    using var db = new PolicyDbContext(_configuration.GetConnectionString("PolicyConnection"));
                    _ = db.Model;
                });
                Run("Cost", () =>
                {
                    using var db = new AccDbContext(_configuration.GetConnectionString("DefaultConnection"));
                    _ = db.Model;
                });
            }, stoppingToken);
        }

        // a failed warm-up must never stop the API
        private void Run(string name, Action action)
        {
            try { action(); }
            catch (Exception ex) { _logger.LogWarning(ex, "Warm-up of {Name} database failed", name); }
        }
    }
}
