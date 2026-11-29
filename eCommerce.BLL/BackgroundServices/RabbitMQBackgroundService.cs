using eCommerce.BLL.Constants;
using eCommerce.BLL.DTO.ProductMessages;
using eCommerce.BLL.DTOs.RabbitMQMessages.ProductMessages;
using eCommerce.BLL.HttpClients;
using eCommerce.BLL.RabbitMQ;
using eCommerce.BLL.Services.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eCommerce.BLL.BackgroundServices;

public class RabbitMQBackgroundService(
    IRabbitMQConsumer _rabbitMQConsumer,
    ILogger<RabbitMQBackgroundService> _logger,
    IOptions<RabbitMQOptions> _rabbitMQOptions,
    IServiceScopeFactory _scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RabbitMQ Background Service is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var updateTask = ConsumeProductUpdateNameEventAsync();
                var deleteTask = ConsumeProductDeleteEventAsync();

                await Task.WhenAll(updateTask, deleteTask);

                _logger.LogInformation("Successfully connected to RabbitMQ and registered all consumers.");

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ is not ready or an error occurred. Retrying in 5 seconds...");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }

        _rabbitMQConsumer.Dispose();
        _logger.LogInformation("RabbitMQ Background Service is stopping.");
    }

    private async Task ConsumeProductUpdateNameEventAsync()
    {
        var routingKey = _rabbitMQOptions.Value.RABBITMQ_PRODUCT_UPDATE_NAME_ROUTEING_KEY;
        var queueName = _rabbitMQOptions.Value.RABBITMQ_PRODUCT_UPDATE_QUEUE;

        await _rabbitMQConsumer.ConsumeAsync<ProductNameUpdateMessage>(
            queueName: queueName,
            routingKey: routingKey,
            onMessageReceived: async message =>
            {
                _logger.LogInformation(
                    "Product name changed to '{ProductNewName}' for Product ID: {ProductId}",
                    message.ProductNewName, message.ProductId);

                using var scope = _scopeFactory.CreateScope();
                var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
                var productsClient = scope.ServiceProvider.GetRequiredService<IProductsMicroserviceHttpClient>();

                string cacheKey = CacheKeys.ProductDetails(message.ProductId);
                await cacheService.RemoveAsync(cacheKey);
                await productsClient.GetProductByProductIDAsync(message.ProductId);
            });
    }

    private async Task ConsumeProductDeleteEventAsync()
    {
        var routingKey = _rabbitMQOptions.Value.RABBITMQ_PRODUCT_DELETE_ROUTEING_KEY;
        var queueName = _rabbitMQOptions.Value.RABBITMQ_PRODUCT_DELETE_QUEUE;

        await _rabbitMQConsumer.ConsumeAsync<ProductDeleteMessage>(
            queueName: queueName,
            routingKey: routingKey,
            onMessageReceived: async message =>
            {
                _logger.LogInformation(
                    "Product deletion event received for Product ID: {ProductId}, Name: '{ProductName}'",
                    message.ProductId, message.ProductName);

                using var scope = _scopeFactory.CreateScope();
                var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();

                string cacheKey = CacheKeys.ProductDetails(message.ProductId);
                await cacheService.RemoveAsync(cacheKey);
            });
    }
}