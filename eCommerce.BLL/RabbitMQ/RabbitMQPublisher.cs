using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace eCommerce.BLL.RabbitMQ;

public class RabbitMQPublisher(
    IOptions<RabbitMQOptions> rabbitMQOptions,
    ILogger<RabbitMQPublisher> logger) : IRabbitMQPublisher, IDisposable
{
    private readonly RabbitMQOptions _options = rabbitMQOptions.Value;
    private readonly ILogger<RabbitMQPublisher> _logger = logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private IConnection? _connection;
    private IChannel? _channel;

    private async Task<IChannel> EnsureChannelAsync()
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        await _connectionLock.WaitAsync();
        try
        {
            if (_channel is { IsOpen: true })
            {
                return _channel;
            }

            _channel?.Dispose();
            _connection?.Dispose();

            var connectionFactory = new ConnectionFactory
            {
                HostName = _options.RABBITMQ_HOST,
                Port = int.TryParse(_options.RABBITMQ_PORT, out var port) ? port : 5672,
                UserName = _options.RABBITMQ_USERNAME,
                Password = _options.RABBITMQ_PASSWORD
            };

            _connection = await connectionFactory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();
            return _channel;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async Task PublishAsync<T>(T message, string routingKey) where T : class
    {
        var channel = await EnsureChannelAsync();
        var messageBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var exchangeName = _options.RABBITMQ_PRODUCT_EXCHANGE;

        await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Direct, durable: true);
        await channel.BasicPublishAsync(exchange: exchangeName, routingKey: routingKey, body: messageBytes);

        _logger.LogInformation("Published {MessageType} to exchange '{ExchangeName}' with routing key '{RoutingKey}'.", typeof(T).Name, exchangeName, routingKey);
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        _connectionLock.Dispose();
        GC.SuppressFinalize(this);
    }
}