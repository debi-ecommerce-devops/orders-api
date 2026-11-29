using eCommerce.DAL.Contexts;
using eCommerce.DAL.Repositories.Contracts;
using eCommerce.DAL.Repositories.Implementations;
using eCommerce.DAL.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace eCommerce.DAL;

/// <summary>
/// Provides an extension method for registering the Data Access Layer's
/// MongoDB context, repositories, and BSON serialization settings into the DI container.
/// </summary>
public static class IoC
{
    public static IServiceCollection AddDataAccessLayer(this IServiceCollection services, IConfiguration configuration)
    {
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

        services.Configure<MongoDbSettings>(configuration.GetSection(nameof(MongoDbSettings)));

        services.PostConfigure<MongoDbSettings>(settings =>
        {
            var host = Environment.GetEnvironmentVariable("DB_HOST") ?? "localhost";
            var port = Environment.GetEnvironmentVariable("DB_PORT") ?? "27017";
            var databaseName = Environment.GetEnvironmentVariable("DB_NAME") ?? "eCommerceOrders";
            var username = Environment.GetEnvironmentVariable("DB_USERNAME") ?? Environment.GetEnvironmentVariable("DB_USER");
            var password = Environment.GetEnvironmentVariable("DB_PASSWORD");

            if (string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                settings.ConnectionString = "mongodb://$DB_HOST:$DB_PORT";
            }

            if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password)
                && settings.ConnectionString == "mongodb://$DB_HOST:$DB_PORT")
            {
                var authSource = Environment.GetEnvironmentVariable("DB_AUTH_SOURCE") ?? "admin";
                settings.ConnectionString = $"mongodb://{Uri.EscapeDataString(username)}:{Uri.EscapeDataString(password)}@{host}:{port}/?authSource={authSource}";
            }
            else
            {
                settings.ConnectionString = settings.ConnectionString
                    .Replace("$DB_HOST", host)
                    .Replace("$DB_PORT", port);
            }

            settings.DatabaseName = string.IsNullOrWhiteSpace(settings.DatabaseName)
                ? databaseName
                : settings.DatabaseName.Replace("$DB_NAME", databaseName);

            if (string.IsNullOrWhiteSpace(settings.OrdersCollectionName))
            {
                settings.OrdersCollectionName = "Orders";
            }
        });

        services.AddSingleton<MongoDbContext>();
        services.AddSingleton<MongoDatabaseInitializer>();
        services.AddScoped<IOrderRepository, OrderRepository>();

        return services;
    }
}