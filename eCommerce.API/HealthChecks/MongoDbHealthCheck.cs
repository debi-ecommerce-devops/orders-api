using eCommerce.DAL.Contexts;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;

namespace eCommerce.API.HealthChecks;

/// <summary>
/// Verifies MongoDB database connectivity via a lightweight ping command.
/// </summary>
public class MongoDbHealthCheck(MongoDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.Database.RunCommandAsync<BsonDocument>(
                new BsonDocument("ping", 1),
                cancellationToken: cancellationToken);
            return HealthCheckResult.Healthy("MongoDB connection is healthy.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("MongoDB health check failed.", ex);
        }
    }
}
