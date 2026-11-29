using eCommerce.BLL.BackgroundServices;
using eCommerce.BLL.HttpClients;
using eCommerce.BLL.Policies.Implementations;
using eCommerce.BLL.Policies.Interfaces;
using eCommerce.BLL.RabbitMQ;
using eCommerce.BLL.Services.Contracts;
using eCommerce.BLL.Services.Implementations;
using eCommerce.BLL.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace eCommerce.BLL;

/// <summary>
/// Provides an extension method for registering the Business Logic Layer's
/// services, validators, resilience policies, and AutoMapper profiles into the DI container.
/// </summary>
public static class IoC
{
    public static IServiceCollection AddBusinessLogicLayer(this IServiceCollection services)
    {
        services.AddSingleton<ICacheService, DistributedCacheService>();
        services.AddSingleton<IRabbitMQConsumer, RabbitMQConsumer>();
        services.AddSingleton<IRabbitMQPublisher, RabbitMQPublisher>();

        services.AddHostedService<RabbitMQBackgroundService>();

        services.Configure<RabbitMQOptions>(options =>
        {
            options.RABBITMQ_HOST = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
            options.RABBITMQ_PORT = Environment.GetEnvironmentVariable("RABBITMQ_PORT") ?? "5672";
            options.RABBITMQ_USERNAME = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME") ?? "guest";
            options.RABBITMQ_PASSWORD = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest";
            options.RABBITMQ_PRODUCT_EXCHANGE = Environment.GetEnvironmentVariable("RABBITMQ_PRODUCT_EXCHANGE") ?? "product.exchange";
            options.RABBITMQ_PRODUCT_UPDATE_NAME_ROUTEING_KEY =
                Environment.GetEnvironmentVariable("RABBITMQ_PRODUCT_UPDATE_NAME_ROUTING_KEY")
                ?? Environment.GetEnvironmentVariable("RABBITMQ_PRODUCT_UPDATE_NAME_ROUTEING_KEY")
                ?? "product.update.name";
            options.RABBITMQ_PRODUCT_DELETE_ROUTEING_KEY =
                Environment.GetEnvironmentVariable("RABBITMQ_PRODUCT_DELETE_ROUTING_KEY")
                ?? Environment.GetEnvironmentVariable("RABBITMQ_PRODUCT_DELETE_ROUTEING_KEY")
                ?? "product.delete";
            options.RABBITMQ_PRODUCT_DELETE_QUEUE = Environment.GetEnvironmentVariable("RABBITMQ_PRODUCT_DELETE_QUEUE") ?? "product.delete.queue";
            options.RABBITMQ_PRODUCT_UPDATE_QUEUE = Environment.GetEnvironmentVariable("RABBITMQ_PRODUCT_UPDATE_QUEUE") ?? "product.update.queue";
        });

        services.AddAutoMapper(cfg =>
        {
            cfg.AddMaps(Assembly.GetExecutingAssembly());
        });

        services.AddValidatorsFromAssemblyContaining<OrderAddRequestValidator>();

        services.AddScoped<IOrdersService, OrderService>();

        services.AddTransient<IPolicyService, PolicyService>();
        services.AddTransient<IUsersMicroservicePolicies, UsersMicroservicePolicies>();
        services.AddTransient<IProductsMicroservicePolicies, ProductsMicroservicePolicies>();

        services.AddHttpClient<IUsersMicroserviceHttpClient, UsersMicroserviceHttpClient>(client =>
        {
            var host = Environment.GetEnvironmentVariable("USERS_MICROSERVICE_NAME") ?? "localhost";
            var port = Environment.GetEnvironmentVariable("USERS_MICROSERVICE_PORT") ?? "8000";
            client.BaseAddress = new Uri($"http://{host}:{port}");
        })
        .AddPolicyHandler((serviceProvider, _) =>
        {
            var usersPolicies = serviceProvider.GetRequiredService<IUsersMicroservicePolicies>();
            return usersPolicies.GetUsersPolicies();
        });

        services.AddHttpClient<IProductsMicroserviceHttpClient, ProductsMicroserviceHttpClient>(client =>
        {
            var host = Environment.GetEnvironmentVariable("PRODUCTS_MICROSERVICE_NAME") ?? "localhost";
            var port = Environment.GetEnvironmentVariable("PRODUCTS_MICROSERVICE_PORT") ?? "9000";
            client.BaseAddress = new Uri($"http://{host}:{port}");
        })
        .AddPolicyHandler((serviceProvider, _) =>
        {
            var productsPolicies = serviceProvider.GetRequiredService<IProductsMicroservicePolicies>();
            return productsPolicies.GetProductsPolicies();
        });

        services.AddStackExchangeRedisCache(options =>
        {
            var redisHost = Environment.GetEnvironmentVariable("REDIS_HOST") ?? "localhost";
            var redisPort = Environment.GetEnvironmentVariable("REDIS_PORT") ?? "6379";
            var redisPassword = Environment.GetEnvironmentVariable("REDIS_PASSWORD");

            var redisConfig = $"{redisHost}:{redisPort},abortConnect=false,connectTimeout=2000";
            if (!string.IsNullOrWhiteSpace(redisPassword))
            {
                redisConfig += $",password={redisPassword}";
            }

            options.Configuration = redisConfig;
            options.InstanceName = "OrdersService_Cache_";
        });

        return services;
    }
}