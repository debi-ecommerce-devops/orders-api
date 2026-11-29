using eCommerce.DAL.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace eCommerce.DAL.Contexts;

/// <summary>
/// Optionally seeds sample orders into MongoDB on startup when the Orders collection is empty.
/// </summary>
public class MongoDatabaseInitializer(
    MongoDbContext dbContext,
    IConfiguration configuration,
    ILogger<MongoDatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var seedSampleData = configuration.GetValue("Database:SeedSampleData", true);
        if (!seedSampleData) return;

        const int maxAttempts = 5;
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var count = await dbContext.Orders.CountDocumentsAsync(FilterDefinition<Order>.Empty, cancellationToken: cancellationToken);
                if (count == 0)
                {
                    await dbContext.Orders.InsertManyAsync(GetInitialSampleOrders(), cancellationToken: cancellationToken);
                    logger.LogInformation("Seeded initial sample orders into MongoDB.");
                }

                logger.LogInformation("MongoDB Orders collection verified successfully.");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "MongoDB not ready yet (attempt {Attempt}/{MaxAttempts}). Retrying in 2s...", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to verify/seed MongoDB Orders collection on startup.");
                return;
            }
        }
    }

    private static Order[] GetInitialSampleOrders() =>
    [
        new()
        {
            OrderID = Guid.Parse("4d9b6010-48e6-4a0e-bd4e-461c85c32c1d"),
            UserID = Guid.Parse("c32f8b42-60e6-4c02-90a7-9143ab37189f"),
            OrderDate = new DateTime(2025, 10, 20, 8, 0, 0, DateTimeKind.Utc),
            TotalBill = 2799.98m,
            OrderItems =
            [
                new() { ProductID = Guid.Parse("1a9df78b-3f46-4c3d-9f2a-1b9f69292a77"), UnitPrice = 1299.99m, Quantity = 1, TotalPrice = 1299.99m },
                new() { ProductID = Guid.Parse("2c8e8e7c-97a3-4b11-9a1b-4dbe681cfe17"), UnitPrice = 1499.99m, Quantity = 1, TotalPrice = 1499.99m }
            ]
        },
        new()
        {
            OrderID = Guid.Parse("62c2fb9c-b36e-497e-b0b7-f07c6c3c22b2"),
            UserID = Guid.Parse("8ff22c7d-18c7-4ef0-a0ac-988ecb2ac7f5"),
            OrderDate = new DateTime(2025, 10, 21, 9, 0, 0, DateTimeKind.Utc),
            TotalBill = 969.95m,
            OrderItems =
            [
                new() { ProductID = Guid.Parse("3f3e8b3a-4a50-4cd0-8d8e-1e178ae2cfc1"), UnitPrice = 249.99m, Quantity = 1, TotalPrice = 249.99m },
                new() { ProductID = Guid.Parse("4c9b6f71-6c5d-485f-8db2-58011a236b63"), UnitPrice = 179.99m, Quantity = 4, TotalPrice = 719.96m }
            ]
        },
        new()
        {
            OrderID = Guid.Parse("e2a3ff6b-ba0e-463e-bc07-aa4421317a53"),
            UserID = Guid.Parse("c32f8b42-60e6-4c02-90a7-9143ab37189f"),
            OrderDate = new DateTime(2025, 3, 1, 17, 0, 0, DateTimeKind.Utc),
            TotalBill = 6529.89m,
            OrderItems =
            [
                new() { ProductID = Guid.Parse("5d7e36bf-65c3-4a71-bf97-740d561d8b65"), UnitPrice = 1999.99m, Quantity = 3, TotalPrice = 5999.97m },
                new() { ProductID = Guid.Parse("6a14f510-72c1-42c8-9a5a-8ef8f3f45a0d"), UnitPrice = 49.99m, Quantity = 7, TotalPrice = 349.93m },
                new() { ProductID = Guid.Parse("4c9b6f71-6c5d-485f-8db2-58011a236b63"), UnitPrice = 179.99m, Quantity = 1, TotalPrice = 179.99m }
            ]
        }
    ];
}
