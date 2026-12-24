using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AccApi.Repository
{
    /// <summary>
    /// Tells in which countries Vendan is applied: the country's TimeSheet database has at least one
    /// project with prjVendan = 1 (same condition as LogonRepository.GetProjects).
    /// Used by the login page, so the answers are kept for a few minutes.
    /// </summary>
    public class VendanCountries
    {
        private static readonly TimeSpan KeepFor = TimeSpan.FromMinutes(5);
        private readonly ConcurrentDictionary<int, (bool Applied, DateTime CheckedAt)> _answers = new();
        private readonly ILogger<VendanCountries> _logger;

        public VendanCountries(ILogger<VendanCountries> logger)
        {
            _logger = logger;
        }

        /// <param name="countries">DbSeq and TimeSheet connection string of each country</param>
        public HashSet<int> GetApplied(IEnumerable<(int DbSeq, string Connection)> countries)
        {
            var checks = countries.Select(async c => (c.DbSeq, Applied: await IsApplied(c.DbSeq, c.Connection))).ToList();
            return Task.WhenAll(checks).GetAwaiter().GetResult().Where(x => x.Applied).Select(x => x.DbSeq).ToHashSet();
        }

        private async Task<bool> IsApplied(int dbSeq, string connection)
        {
            if (_answers.TryGetValue(dbSeq, out var known) && DateTime.UtcNow - known.CheckedAt < KeepFor)
                return known.Applied;

            bool applied;
            try
            {
                var builder = new SqlConnectionStringBuilder(connection) { ConnectTimeout = 5 };
                using var con = new SqlConnection(builder.ConnectionString);
                await con.OpenAsync().ConfigureAwait(false);
                using var cmd = new SqlCommand(
                    "select top 1 1 from tblproject where prjCostDatabase <> '' and prjVendan = '1'", con) { CommandTimeout = 5 };
                applied = await cmd.ExecuteScalarAsync().ConfigureAwait(false) != null;
            }
            catch (SqlException ex) when (ex.Number == 207 || ex.Number == 208)
            {
                // column prjVendan (207) or the table (208) does not exist: Vendan was never installed there
                applied = false;
            }
            catch (Exception ex)
            {
                // server down, timeout...: we don't know, so keep the country and check again next time
                _logger.LogWarning(ex, "Vendan check failed for country database {DbSeq}", dbSeq);
                return true;
            }

            _answers[dbSeq] = (applied, DateTime.UtcNow);
            return applied;
        }
    }
}
